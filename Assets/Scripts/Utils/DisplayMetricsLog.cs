using System;
using System.Globalization;
using System.IO;
using UnityEngine;

/// Ghi mỗi RobotState đã áp lên scene thành một dòng CSV để đo độ trễ hiển thị (Chương 4).
/// Chỉ bật trong Editor/dev build. File: <persistentDataPath>/metrics/display-<UTC>.csv
public static class DisplayMetricsLog
{
    private static StreamWriter _writer;
    private static bool _initTried;

    public static void Write(string robotId, DateTime heartbeat, double x, double y, int floor, double rotation, Vector3 shown)
    {
        if (!Application.isEditor && !Debug.isDebugBuild) return;
        if (_writer == null)
        {
            if (_initTried) return;
            _initTried = true;
            try
            {
                var dir = Path.Combine(Application.persistentDataPath, "metrics");
                Directory.CreateDirectory(dir);
                var path = Path.Combine(dir, $"display-{DateTime.UtcNow:yyyyMMddTHHmmssZ}.csv");
                _writer = new StreamWriter(path, false) { AutoFlush = true };
                _writer.WriteLine("t_display_utc,frame,robot_id,heartbeat_utc,x,y,floor,rotation,unity_x,unity_y,unity_z");
                Debug.Log($"[DisplayMetricsLog] {path}");
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[DisplayMetricsLog] disabled: {ex.Message}");
                return;
            }
        }

        var c = CultureInfo.InvariantCulture;
        // Newtonsoft may parse the agent's "+00:00" timestamp as Local kind; normalise to UTC.
        var hb = heartbeat == default ? "" : heartbeat.ToUniversalTime().ToString("o", c);
        _writer.WriteLine(string.Join(",",
            DateTime.UtcNow.ToString("o", c), Time.frameCount.ToString(c), robotId, hb,
            x.ToString("R", c), y.ToString("R", c), floor.ToString(c), rotation.ToString("R", c),
            shown.x.ToString("R", c), shown.y.ToString("R", c), shown.z.ToString("R", c)));
    }
}
