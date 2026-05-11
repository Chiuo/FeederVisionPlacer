namespace FeederVisionPlacer.Models;

/// <summary>
/// 机器人位姿数据（位置+姿态）
/// </summary>
public class RobotPose
{
    /// <summary>X坐标 (m)</summary>
    public double X { get; set; }
    /// <summary>Y坐标 (m)</summary>
    public double Y { get; set; }
    /// <summary>Z坐标 (m)</summary>
    public double Z { get; set; }
    /// <summary>RX旋转 (rad)</summary>
    public double RX { get; set; }
    /// <summary>RY旋转 (rad)</summary>
    public double RY { get; set; }
    /// <summary>RZ旋转 (rad)</summary>
    public double RZ { get; set; }

    public double[] ToArray() => [X, Y, Z, RX, RY, RZ];

    public static RobotPose FromArray(double[] arr) => new()
    {
        X = arr[0], Y = arr[1], Z = arr[2],
        RX = arr[3], RY = arr[4], RZ = arr[5]
    };

    public RobotPose Clone() => new()
    {
        X = X, Y = Y, Z = Z,
        RX = RX, RY = RY, RZ = RZ
    };

    public override string ToString() =>
        $"X={X:F4}, Y={Y:F4}, Z={Z:F4}, RX={RX:F4}, RY={RY:F4}, RZ={RZ:F4}";
}

/// <summary>
/// 机器人关节角度
/// </summary>
public class JointAngles
{
    public double J1 { get; set; }
    public double J2 { get; set; }
    public double J3 { get; set; }
    public double J4 { get; set; }
    public double J5 { get; set; }
    public double J6 { get; set; }

    public double[] ToArray() => [J1, J2, J3, J4, J5, J6];

    public static JointAngles FromArray(double[] arr) => new()
    {
        J1 = arr[0], J2 = arr[1], J3 = arr[2],
        J4 = arr[3], J5 = arr[4], J6 = arr[5]
    };

    public JointAngles Clone() => new()
    {
        J1 = J1, J2 = J2, J3 = J3,
        J4 = J4, J5 = J5, J6 = J6
    };
}
