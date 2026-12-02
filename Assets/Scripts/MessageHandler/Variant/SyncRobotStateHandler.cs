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
        // RobotAgent yaw is radians from +X toward +Y. Map (X, Y) to Unity (x, z),
        // where forward (+z) has a Y rotation of zero.
        if (!double.IsNaN(robotDto.Rotation) && !double.IsInfinity(robotDto.Rotation))
        {
            float yawDegrees = 90f - (float)(robotDto.Rotation * Mathf.Rad2Deg);
            robot.transform.rotation = Quaternion.Euler(0f, yawDegrees, 0f);
        }
        DisplayMetricsLog.Write(message.RobotId, heartbeat, robotDto.X, robotDto.Y, robotDto.Floor, robotDto.Rotation, robot.transform.position);
    }
}