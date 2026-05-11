using FeederVisionPlacer.Common;

namespace FeederVisionPlacer.Services.Interfaces;

/// <summary>
/// 相机控制服务接口
/// </summary>
public interface ICameraService
{
    /// <summary>连接状态变化事件</summary>
    event Action<bool>? ConnectionChanged;
    /// <summary>图像捕获事件</summary>
    event Action<byte[]>? ImageCaptured;
    /// <summary>相机状态变化事件</summary>
    event Action<CameraState>? StateChanged;

    /// <summary>是否已打开</summary>
    bool IsOpened { get; }
    /// <summary>是否正在采集</summary>
    bool IsGrabbing { get; }
    /// <summary>当前相机状态</summary>
    CameraState State { get; }

    /// <summary>打开相机</summary>
    Task<bool> OpenAsync();
    /// <summary>关闭相机</summary>
    Task CloseAsync();
    /// <summary>开始采集</summary>
    Task<bool> StartGrabbingAsync();
    /// <summary>停止采集</summary>
    Task StopGrabbingAsync();
    /// <summary>采集单张图像</summary>
    Task<byte[]?> CaptureImageAsync();
    /// <summary>设置曝光时间 (us)</summary>
    Task<bool> SetExposureTimeAsync(double timeUs);
    /// <summary>设置增益 (dB)</summary>
    Task<bool> SetGainAsync(double gainDb);
    /// <summary>获取相机列表</summary>
    Task<List<string>> GetCameraListAsync();
}
