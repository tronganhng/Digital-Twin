using UnityEngine;
using Sirenix.OdinInspector;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

public class TaskManager : SimulationBaseService
{
    [SerializeField, ReadOnly] private List<DeliveryTask> tasks;

    // Logger: one line per event. Creation is logged together with its robot, or after a short wait if none is free.
    private const float WaitingLogDelay = 1f;
    private readonly HashSet<string> _announced = new();

    public void UpdateTaskInfo(DeliveryTask newTaskInfo)
    {
        int index = tasks.FindIndex(t => t.TaskId == newTaskInfo.TaskId);

        if (index == -1)
        {
            LogTaskEvent(null, newTaskInfo);
            manager.GUI.Dashboard.AddTask(newTaskInfo);
            tasks.Add(newTaskInfo);
        }
        else
        {
            LogTaskEvent(tasks[index], newTaskInfo);
            manager.GUI.Dashboard.ReplaceTask(newTaskInfo);
            tasks[index] = newTaskInfo;
        }
        newTaskInfo.OnDataChanged.Dispatch();
    }

    public async void CancelTask(DeliveryTask task)
    {
        if (task == null || !tasks.Contains(task)) return;

        await manager.WebSocket.SendMessageAsync(SocketMessageType.CancelTask, task);
    }

    public async void CreateTask(string pickPoint, string destination, int priority)
    {
        var task = new DeliveryTask
        {
            PickupLocation = pickPoint,
            Destination = destination,
            Priority = priority,
        };

        await manager.WebSocket.SendMessageAsync(SocketMessageType.CreateTask, task);
    }

    private static string ShortId(string id) => string.IsNullOrEmpty(id) || id.Length <= 8 ? id : id[..8];

    private static bool IsFinished(TaskStatus s) => s is TaskStatus.Completed or TaskStatus.Failed or TaskStatus.Cancelled;

    private void LogTaskEvent(DeliveryTask old, DeliveryTask task)
    {
        string id = ShortId(task.TaskId);
        string route = $"{task.PickupLocation} -> {task.Destination}";

        if (IsFinished(task.Status))
        {
            if (old != null && old.Status == task.Status) return;
            _announced.Add(task.TaskId);
            switch (task.Status)
            {
                case TaskStatus.Completed: ExtraLog.LogWithColor($"Task {id} completed by {task.AssignedRobotId}", Color.green); break;
                case TaskStatus.Failed: ExtraLog.LogWithColor($"Task {id} failed ({task.AssignedRobotId})", Color.red); break;
                default: ExtraLog.LogWithColor($"Task {id} cancelled", Color.gray); break;
            }
            return;
        }

        bool newlyAssigned = !string.IsNullOrEmpty(task.AssignedRobotId) && task.AssignedRobotId != old?.AssignedRobotId;
        if (newlyAssigned)
        {
            ExtraLog.LogWithColor(_announced.Add(task.TaskId)
                ? $"Task {id} created for {task.AssignedRobotId}: {route}"
                : $"Task {id} assigned to {task.AssignedRobotId}", Color.cyan);
        }
        else if (old == null)
        {
            StartCoroutine(LogIfStillWaiting(task.TaskId));
        }
    }

    private IEnumerator LogIfStillWaiting(string taskId)
    {
        yield return new WaitForSeconds(WaitingLogDelay);
        var task = tasks.Find(t => t.TaskId == taskId);
        if (task == null || !_announced.Add(taskId)) yield break;
        ExtraLog.LogWithColor($"Task {ShortId(taskId)} created: {task.PickupLocation} -> {task.Destination}, waiting for robot", Color.cyan);
    }

    public void ClearAllTask()
    {
        if (tasks.Count > 0) ExtraLog.LogWithColor("All tasks cleared", Color.gray);
        StopAllCoroutines();
        _announced.Clear();
        tasks.Clear();
        manager.GUI.Dashboard.ClearAllTask();
    }
}