namespace FeederVisionPlacer.Common;

/// <summary>
/// 系统常量定义
/// </summary>
public static class Constants
{
    /// <summary>应用程序名称</summary>
    public const string AppName = "柔性振动盘上料摆盘系统";

    /// <summary>应用程序版本</summary>
    public const string AppVersion = "1.0.0";

    /// <summary>默认机器人端口</summary>
    public const int DefaultRobotPort = 7003;

    /// <summary>默认Modbus端口</summary>
    public const int DefaultModbusPort = 502;

    /// <summary>机器人关节数量</summary>
    public const int RobotJointCount = 6;

    /// <summary>料盘默认行数</summary>
    public const int DefaultTrayRows = 4;

    /// <summary>料盘默认列数</summary>
    public const int DefaultTrayCols = 6;

    /// <summary>仿真更新间隔 (ms)</summary>
    public const int SimulationIntervalMs = 50;

    /// <summary>最大重试次数</summary>
    public const int MaxRetryCount = 3;

    /// <summary>重试间隔 (ms)</summary>
    public const int RetryIntervalMs = 1000;
}

/// <summary>
/// 系统运行状态
/// </summary>
public enum SystemRunState
{
    Idle,
    Running,
    Paused,
    Stopped,
    Error,
    Completed
}

/// <summary>
/// 机器人运动状态
/// </summary>
public enum RobotMotionState
{
    Idle,
    Moving,
    Waiting,
    Error
}

/// <summary>
/// 夹爪状态
/// </summary>
public enum GripperState
{
    Unknown,
    Opened,
    Closed,
    Moving,
    Error
}

/// <summary>
/// 振动盘状态
/// </summary>
public enum FeederState
{
    Stopped,
    Vibrating,
    Error
}

/// <summary>
/// 相机状态
/// </summary>
public enum CameraState
{
    Disconnected,
    Connected,
    Grabbing,
    Error
}

/// <summary>
/// 日志级别
/// </summary>
public enum LogLevel
{
    Debug,
    Info,
    Warning,
    Error
}
