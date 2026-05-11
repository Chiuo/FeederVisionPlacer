using FeederVisionPlacer.Common;
using FeederVisionPlacer.Models;

namespace FeederVisionPlacer.Services.Interfaces;

/// <summary>
/// 摆盘逻辑控制服务接口 (协调各设备完成自动摆盘)
/// </summary>
public interface IPlaceLogicService
{
    /// <summary>系统运行状态变化事件</summary>
    event Action<SystemRunState>? RunStateChanged;
    /// <summary>当前循环计数更新事件</summary>
    event Action<int>? CycleCountUpdated;
    /// <summary>总物料数更新事件</summary>
    event Action<int>? TotalPlacedUpdated;
    /// <summary>运行日志事件</summary>
    event Action<string>? LogMessage;
    /// <summary>异常事件</summary>
    event Action<Exception>? ErrorOccurred;

    /// <summary>当前运行状态</summary>
    SystemRunState CurrentState { get; }
    /// <summary>当前循环计数</summary>
    int CycleCount { get; }
    /// <summary>已放置物料总数</summary>
    int TotalPlaced { get; }
    /// <summary>料盘信息</summary>
    TrayInfo Tray { get; }
    /// <summary>是否启用仿真模式</summary>
    bool UseSimulation { get; set; }

    /// <summary>初始化摆盘系统 (加载配置)</summary>
    Task<bool> InitializeAsync(SystemConfig config);

    /// <summary>启动自动摆盘流程</summary>
    Task<bool> StartAsync();
    /// <summary>暂停摆盘</summary>
    Task<bool> PauseAsync();
    /// <summary>恢复摆盘</summary>
    Task<bool> ResumeAsync();
    /// <summary>停止摆盘</summary>
    Task<bool> StopAsync();
    /// <summary>复位系统</summary>
    Task<bool> ResetAsync();

    /// <summary>单步执行: 振动盘振动 -> 相机拍照 -> 视觉识别 -> 机器人抓取 -> 放置料盘</summary>
    Task<bool> ExecuteSingleCycleAsync();

    /// <summary>获取当前系统状态摘要</summary>
    Task<string> GetStatusSummaryAsync();

    /// <summary>设置料盘配置</summary>
    Task SetTrayConfigAsync(int rows, int cols, double cellWidth, double cellHeight);

    /// <summary>设置安全高度</summary>
    Task SetSafeHeightsAsync(double pickSafeZ, double placeSafeZ);
}
