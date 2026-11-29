using System;
using System.Collections;
using System.Threading.Tasks;
using Sigtrap.Relays;
using Sirenix.OdinInspector;
using TMPro;
using UnityEngine;

public class RobotStatModule : RobotBaseModule
{
    [SerializeField] private TextMeshPro idTmp, statusTmp;
    [SerializeField] private float sendDataInterval = 0.5f;

    [SerializeField, ReadOnly] private RobotStateDto _robotState;

    private bool _disable;
    private Coroutine _sendDataCrt;

    public RobotStateDto StateDto => _robotState;
    public double Battery { get { return _robotState.Battery; } set { _robotState.Battery = value; OnStatChanged.Dispatch(); } }
    public bool IsRegistered { get; private set; }
    public MapPoint CurrentMapPoint { get; set; }

    public Relay OnStatChanged = new();
    public Relay OnRobotOffline = new();

    public async Task InitStat(Robot robot)
    {
        base.Init(robot);

        _robotState = new RobotStateDto
        {
            Battery = 100,
            Status = RobotStatus.Idle
        };

        await TryRegister();
        _sendDataCrt = StartCoroutine(SendDataCrt());
    }

    private void UpdateState()
    {
        _robotState.X = robot.transform.position.x;
        _robotState.Y = robot.transform.position.z;
        _robotState.Rotation = robot.transform.eulerAngles.y;
        _robotState.LastHeartbeat = DateTime.Now;
    }

    private async Task TryRegister()
    {
        UpdateState();

        var res = await SimulationManager.Instance.WebSocket.SendRequestAsync<RobotStateDto, RobotStateDto>(SocketMessageType.RegisterRobot, _robotState);
        _robotState.RobotId = res.RobotId;
        idTmp.text = res.RobotId;
        IsRegistered = true;

    }

    private async Task SendStateAsync()
    {
        if (!IsRegistered || _disable)
            return;

        UpdateState();

        await SimulationManager.Instance.WebSocket.SendMessageAsync(SocketMessageType.RobotState, _robotState);
    }

    private static void LogStatusChange(string robotId, RobotStatus from, RobotStatus to)
    {
        // Idle/DoingTask follow task events, which TaskManager already logs.
        if (from == to) return;
        switch (to)
        {
            case RobotStatus.Charging: ExtraLog.LogWithColor($"{robotId} going to charge", Color.yellow); break;
            case RobotStatus.Error: ExtraLog.LogWithColor($"{robotId} error", Color.red); break;
            case RobotStatus.Offline: ExtraLog.LogWithColor($"{robotId} offline", Color.red); break;
            default:
                if (from is RobotStatus.Error or RobotStatus.Offline)
                    ExtraLog.LogWithColor($"{robotId} back online", Color.green);
                break;
        }
    }

    public void SetStatus(RobotStatus status)
    {
        LogStatusChange(_robotState.RobotId, _robotState.Status, status);
        statusTmp.text = status.ToString();
        _robotState.Status = status;

        OnStatChanged.Dispatch();
    }

    public void SetTaskId(string id)
    {
        _robotState.CurrentTaskId = id;
    }

    private IEnumerator SendDataCrt()
    {
        while (true)
        {
            UpdateState();
            _ = SendStateAsync();
            yield return new WaitForSeconds(sendDataInterval);
        }
    }

    public void Disable()
    {
        _disable = true;
        StopCoroutine(_sendDataCrt);
    }

    public void Enable()
    {
        _disable = false;
        _sendDataCrt = StartCoroutine(SendDataCrt());
    }

    public void SyncData(RobotStateDto newDto)
    {
        if (_robotState != null) LogStatusChange(newDto.RobotId, _robotState.Status, newDto.Status);
        _robotState = newDto;
        idTmp.text = newDto.RobotId;
        statusTmp.text = newDto.Status.ToString();
        OnStatChanged.Dispatch();
    }
}