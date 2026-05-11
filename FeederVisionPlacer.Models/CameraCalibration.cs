namespace FeederVisionPlacer.Models;

/// <summary>
/// 相机标定参数（像素坐标到机器人基坐标的转换）
/// </summary>
public class CameraCalibration
{
    /// <summary>标定名称</summary>
    public string Name { get; set; } = "Default";
    /// <summary>像素坐标系到机器人坐标系的仿射变换矩阵 (2x3)</summary>
    public double[,] AffineMatrix { get; set; } = new double[2, 3];
    /// <summary>X方向像素当量 (mm/pixel)</summary>
    public double ScaleX { get; set; } = 0.1;
    /// <summary>Y方向像素当量 (mm/pixel)</summary>
    public double ScaleY { get; set; } = 0.1;
    /// <summary>相机安装高度 (mm)</summary>
    public double MountHeight { get; set; } = 500;
    /// <summary>图像宽度 (pixel)</summary>
    public int ImageWidth { get; set; } = 1920;
    /// <summary>图像高度 (pixel)</summary>
    public int ImageHeight { get; set; } = 1080;
    /// <summary>相机中心在机器人基坐标系下的X (mm)</summary>
    public double CameraCenterX { get; set; } = 0;
    /// <summary>相机中心在机器人基坐标系下的Y (mm)</summary>
    public double CameraCenterY { get; set; } = 0;

    /// <summary>
    /// 将像素坐标转换为机器人基坐标系下的坐标 (mm)
    /// </summary>
    public (double x, double y) PixelToRobot(double pixelX, double pixelY)
    {
        double imgCenterX = ImageWidth / 2.0;
        double imgCenterY = ImageHeight / 2.0;

        double offsetX = (pixelX - imgCenterX) * ScaleX;
        double offsetY = (pixelY - imgCenterY) * ScaleY;

        double robotX = CameraCenterX + offsetX;
        double robotY = CameraCenterY + offsetY;

        return (robotX, robotY);
    }
}

/// <summary>
/// 系统配置
/// </summary>
public class SystemConfig
{
    /// <summary>机器人IP地址</summary>
    public string RobotIP { get; set; } = "192.168.1.100";
    /// <summary>机器人端口</summary>
    public int RobotPort { get; set; } = 7003;
    /// <summary>机器人速度百分比</summary>
    public int RobotSpeed { get; set; } = 50;

    /// <summary>夹爪Modbus TCP IP</summary>
    public string GripperIP { get; set; } = "192.168.1.200";
    /// <summary>夹爪Modbus TCP端口</summary>
    public int GripperPort { get; set; } = 502;
    /// <summary>夹爪夹持力 (N)</summary>
    public double GripperForce { get; set; } = 20;
    /// <summary>夹爪开度百分比</summary>
    public double GripperOpenPercent { get; set; } = 100;
    /// <summary>夹爪闭合开度百分比</summary>
    public double GripperClosePercent { get; set; } = 0;

    /// <summary>振动盘控制方式 (Simulated/Modbus/IO)</summary>
    public string FeederControlType { get; set; } = "Simulated";
    /// <summary>振动盘频率 (Hz)</summary>
    public double FeederFrequency { get; set; } = 50;
    /// <summary>振动盘振幅</summary>
    public double FeederAmplitude { get; set; } = 0.5;
    /// <summary>振动持续时间 (ms)</summary>
    public int FeederDuration { get; set; } = 2000;

    /// <summary>是否使用仿真模式</summary>
    public bool UseSimulation { get; set; } = true;
    /// <summary>抓取上方安全高度 (m)</summary>
    public double PickSafeHeight { get; set; } = 0.15;
    /// <summary>放置上方安全高度 (m)</summary>
    public double PlaceSafeHeight { get; set; } = 0.15;
    /// <summary>抓取偏移Z (m)</summary>
    public double PickOffsetZ { get; set; } = -0.05;

    /// <summary>料盘配置</summary>
    public TrayInfo Tray { get; set; } = new();

    /// <summary>相机标定参数</summary>
    public CameraCalibration CameraCalibration { get; set; } = new();
}
