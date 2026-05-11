using FeederVisionPlacer.Common;

namespace FeederVisionPlacer.Services.Interfaces;

/// <summary>
/// 电动夹爪控制服务接口 (DH-Robotics, Modbus TCP)
/// </summary>
public interface IGripperService
{
    /// <summary>连接状态变化事件</summary>
    event Action<bool>? ConnectionChanged;
    /// <summary>夹爪状态变化事件</summary>
    event Action<GripperState>? StateChanged;
    /// <summary>夹持力更新事件 (N)</summary>
    event Action<double>? ForceUpdated;
    /// <summary>开度更新事件 (mm)</summary>
    event Action<double>? OpeningUpdated;

    /// <summary>是否已连接</summary>
    bool IsConnected { get; }
    /// <summary>当前夹爪状态</summary>
    GripperState State { get; }
    /// <summary>当前夹持力 (N)</summary>
    double CurrentForce { get; }
    /// <summary>当前开度 (mm)</summary>
    double CurrentOpening { get; }
    /// <summary>最大开度 (mm)</summary>
    double MaxOpening { get; }
    /// <summary>最小开度 (mm)</summary>
    double MinOpening { get; }

    /// <summary>连接夹爪 (Modbus TCP)</summary>
    Task<bool> ConnectAsync(string ip, int port = 502);
    /// <summary>断开连接</summary>
    Task DisconnectAsync();

    /// <summary>初始化夹爪 (参数配置)</summary>
    Task<bool> InitializeAsync();

    /// <summary>张开到指定开度 (mm)</summary>
    Task<bool> OpenAsync(double openingMm);
    /// <summary>完全张开</summary>
    Task<bool> OpenFullyAsync();
    /// <summary>闭合到指定开度 (mm)</summary>
    Task<bool> CloseAsync(double openingMm);
    /// <summary>完全闭合</summary>
    Task<bool> CloseFullyAsync();
    /// <summary>停止夹爪运动</summary>
    Task<bool> StopAsync();

    /// <summary>设置目标夹持力 (N)</summary>
    Task<bool> SetForceAsync(double forceN);
    /// <summary>设置目标位置/开度 (mm)</summary>
    Task<bool> SetPositionAsync(double positionMm);
    /// <summary>设置速度 (mm/s)</summary>
    Task<bool> SetSpeedAsync(double speedMmPerSec);

    /// <summary>读取当前夹持力 (N)</summary>
    Task<double> ReadForceAsync();
    /// <summary>读取当前开度 (mm)</summary>
    Task<double> ReadPositionAsync();
    /// <summary>读取夹爪温度 (°C)</summary>
    Task<double> ReadTemperatureAsync();

    /// <summary>夹取动作 (闭合到指定开度并施加力控)</summary>
    Task<bool> GraspAsync(double openingMm, double forceN);
    /// <summary>释放动作 (张开到指定开度)</summary>
    Task<bool> ReleaseAsync(double openingMm);
}
