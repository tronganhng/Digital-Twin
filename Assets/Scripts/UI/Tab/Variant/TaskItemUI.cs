using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class TaskItemUI : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI statusTmp, priorityTmp, assignedRobot, locationTmp;
    [SerializeField] private Button cancelBtn;

    private DeliveryTask _task;

    public string TaskId => _task.TaskId;

    public void Init(DeliveryTask task)
    {
        if (_task != null) _task.OnDataChanged.RemoveListener(UpdateUI);
        _task = task;
        _task.OnDataChanged.AddListener(UpdateUI);
        UpdateUI();
    }

    private void UpdateUI()
    {
        cancelBtn.interactable = _task.Status != TaskStatus.Cancelled && _task.Status != TaskStatus.Completed;
        statusTmp.text = _task.Status.ToString();
        // visual only: status color
        statusTmp.color = _task.Status switch
        {
            TaskStatus.Pending => new Color32(0xD2, 0x99, 0x22, 0xFF),
            TaskStatus.Assigned => new Color32(0x58, 0xA6, 0xFF, 0xFF),
            TaskStatus.Running => new Color32(0x39, 0xC5, 0xCF, 0xFF),
            TaskStatus.Completed => new Color32(0x3F, 0xB9, 0x50, 0xFF),
            TaskStatus.Failed => new Color32(0xF8, 0x51, 0x49, 0xFF),
            _ => new Color32(0x8B, 0x94, 0x9E, 0xFF),
        };
        priorityTmp.text = $"Priority: {_task.Priority}";
        assignedRobot.text = _task.AssignedRobotId;
        locationTmp.text = $"{_task.PickupLocation} to {_task.Destination}";
    }

    public void CancelTask()
    {
        SimulationManager.Instance.TaskManager.CancelTask(_task);
    }
}