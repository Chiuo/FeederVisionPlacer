using FeederVisionPlacer.Common;
using FeederVisionPlacer.Services.Interfaces;

namespace FeederVisionPlacer.Simulation;

/// <summary>
/// 相机仿真器 - 模拟海康相机图像采集
/// </summary>
public class CameraSimulator : ICameraService
{
    private readonly Random _random = new();
    private bool _isOpened;
    private bool _isGrabbing;
    private CameraState _state = CameraState.Disconnected;
    private double _exposureTime = 10000;
    private double _gain = 1.0;
    private CancellationTokenSource? _grabCts;

    public event Action<bool>? ConnectionChanged;
    public event Action<byte[]>? ImageCaptured;
    public event Action<CameraState>? StateChanged;

    public bool IsOpened => _isOpened;
    public bool IsGrabbing => _isGrabbing;
    public CameraState State => _state;

    public Task<bool> OpenAsync()
    {
        _isOpened = true;
        _state = CameraState.Connected;
        ConnectionChanged?.Invoke(true);
        StateChanged?.Invoke(_state);
        return Task.FromResult(true);
    }

    public Task CloseAsync()
    {
        _isOpened = false;
        _isGrabbing = false;
        _state = CameraState.Disconnected;
        _grabCts?.Cancel();
        ConnectionChanged?.Invoke(false);
        StateChanged?.Invoke(_state);
        return Task.CompletedTask;
    }

    public Task<bool> StartGrabbingAsync()
    {
        if (!_isOpened) return Task.FromResult(false);

        _isGrabbing = true;
        _state = CameraState.Grabbing;
        StateChanged?.Invoke(_state);

        _grabCts = new CancellationTokenSource();
        _ = SimulateGrabbingAsync(_grabCts.Token);

        return Task.FromResult(true);
    }

    public Task StopGrabbingAsync()
    {
        _isGrabbing = false;
        _state = CameraState.Connected;
        _grabCts?.Cancel();
        StateChanged?.Invoke(_state);
        return Task.CompletedTask;
    }

    public Task<byte[]?> CaptureImageAsync()
    {
        if (!_isOpened) return Task.FromResult<byte[]?>(null);

        // 生成仿真图像数据 (640x480 灰度图)
        var imageData = GenerateSimulatedImage();
        ImageCaptured?.Invoke(imageData);
        return Task.FromResult<byte[]?>(imageData);
    }

    public Task<bool> SetExposureTimeAsync(double timeUs)
    {
        _exposureTime = Math.Clamp(timeUs, 10, 1000000);
        return Task.FromResult(true);
    }

    public Task<bool> SetGainAsync(double gainDb)
    {
        _gain = Math.Clamp(gainDb, 0, 30);
        return Task.FromResult(true);
    }

    public Task<List<string>> GetCameraListAsync()
    {
        return Task.FromResult(new List<string>
        {
            "Hikvision MV-CA013-20GC (Simulated)",
            "Hikvision MV-CA050-10GC (Simulated)"
        });
    }

    private async Task SimulateGrabbingAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            await Task.Delay(100, ct);
            if (ct.IsCancellationRequested) break;

            var imageData = GenerateSimulatedImage();
            ImageCaptured?.Invoke(imageData);
        }
    }

    private byte[] GenerateSimulatedImage()
    {
        // 生成640x480的仿真灰度图像
        const int width = 640;
        const int height = 480;
        var data = new byte[width * height];

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                // 背景渐变
                int bg = (x * y * 7) % 200 + 30;

                // 模拟几个圆形物料
                int cx1 = 200, cy1 = 200, r1 = 30;
                int cx2 = 400, cy2 = 150, r2 = 25;
                int cx3 = 300, cy3 = 350, r3 = 35;

                if (Math.Pow(x - cx1, 2) + Math.Pow(y - cy1, 2) < r1 * r1)
                    bg = 200 + _random.Next(30);
                else if (Math.Pow(x - cx2, 2) + Math.Pow(y - cy2, 2) < r2 * r2)
                    bg = 180 + _random.Next(30);
                else if (Math.Pow(x - cx3, 2) + Math.Pow(y - cy3, 2) < r3 * r3)
                    bg = 220 + _random.Next(30);

                data[y * width + x] = (byte)Math.Clamp(bg, 0, 255);
            }
        }

        return data;
    }
}
