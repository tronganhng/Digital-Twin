using UnityEngine;
using Newtonsoft.Json.Linq;

public class SyncRobotStateHandler : BaseMessageHandler
{
    public override void Handle(SocketMessage<JToken> message)
    {
        var robotDto = message.Payload?.ToObject<RobotStateDto>();
        if (robotDto == null) return;

        var robot = SimulationManager.Instance.RobotManager.GetRobotBy(message.RobotId);
        var heartbeat = robotDto.LastHeartbeat; // read before SyncData can touch the dto
        robot.StatModule.SyncData(robotDto);
        float posY = (robotDto.Floor - 1) * 6;
        robot.MoveModule.SetPosition(new Vector3((float)robotDto.X, posY, (float)robotDto.Y));
        DisplayMetricsLog.Write(message.RobotId, heartbeat, robotDto.X, robotDto.Y, robotDto.Floor, robotDto.Rotation, robot.transform.position);
    }
}