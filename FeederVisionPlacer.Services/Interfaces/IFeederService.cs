using FeederVisionPlacer.Common;

namespace FeederVisionPlacer.Services.Interfaces;

/// <summary>
/// 柔性振动盘控制服务接口
/// </summary>
public interface IFeederService
{
    /// <summary>振动盘状态变化事件</summary>
    event Action<FeederState>? StateChanged;
    /// <summary>振动频率更新事件 (Hz)</summary>
    event Action<double>? FrequencyUpdated;
    /// <summary>振幅更新事件 (mm)</summary>
    event Action<double>? AmplitudeUpdated;

    /// <summary>当前状态</summary>
    FeederState State { get; }
    /// <summary>当前频率 (Hz)</summary>
    double CurrentFrequency { get; }
    /// <summary>当前振幅 (mm)</summary>
    double CurrentAmplitude { get; }
    /// <summary>是否支持频率调节</summary>
    bool CanAdjustFrequency { get; }
    /// <summary>是否支持振幅调节</summary>
    bool CanAdjustAmplitude { get; }

    /// <summary>启动振动</summary>
    Task<bool> StartAsync(double frequency = 100, double amplitude = 1.0);
    /// <summary>停止振动</summary>
    Task<bool> StopAsync();
    /// <summary>脉冲振动 (指定时长后自动停止)</summary>
    Task<bool> PulseAsync(double durationMs, double frequency = 100, double amplitude = 1.0);

    /// <summary>设置振动频率 (Hz)</summary>
    Task<bool> SetFrequencyAsync(double frequencyHz);
    /// <summary>设置振幅 (mm)</summary>
    Task<bool> SetAmplitudeAsync(double amplitudeMm);

    /// <summary>获取当前频率 (Hz)</summary>
    Task<double> GetFrequencyAsync();
    /// <summary>获取当前振幅 (mm)</summary>
    Task<double> GetAmplitudeAsync();

    /// <summary>复位振动盘</summary>
    Task<bool> ResetAsync();
}
