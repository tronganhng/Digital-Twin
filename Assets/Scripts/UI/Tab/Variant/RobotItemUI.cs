using System;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class RobotItemUI : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI idTmp, statusTmp, batteryTmp;
    [SerializeField] private Button goChargeBtn;

    private Robot _robot;

    public void Init(Robot robot)
    {
        _robot = robot;

        _robot.StatModule.OnStatChanged.AddListener(UpdateUI);

        UpdateUI();
    }

    private void UpdateUI()
    {
        var state = _robot.StatModule.StateDto;
        idTmp.text = state.RobotId;
        statusTmp.text = state.Status.ToString();
        batteryTmp.text = $"{Math.Round(state.Battery, 0)}%";
        // visual only: status / low-battery colors
        statusTmp.color = state.Status switch
        {
            RobotStatus.Idle => new Color32(0x58, 0xA6, 0xFF, 0xFF),
            RobotStatus.DoingTask => new Color32(0x3F, 0xB9, 0x50, 0xFF),
            RobotStatus.Charging => new Color32(0xD2, 0x99, 0x22, 0xFF),
            RobotStatus.Error => new Color32(0xF8, 0x51, 0x49, 0xFF),
            _ => new Color32(0x8B, 0x94, 0x9E, 0xFF),
        };
        batteryTmp.color = state.Battery <= 20 ? new Color32(0xF8, 0x51, 0x49, 0xFF) : new Color32(0x3F, 0xB9, 0x50, 0xFF);
        goChargeBtn.gameObject.SetActive(state.Battery <= 0);
    }

    public void MoveRobotToChargingPole()
    {
        // var des = pole.ChargePoint.position;
        // _robot.MoveModule.SetPosition(des);
        // _robot.SensorModule.ReleaseResource();
        // DOVirtual.DelayedCall(0.1f, () => _robot.StateMachine.ChangeState(new ChargingState(_robot.StateMachine)));
    }
}