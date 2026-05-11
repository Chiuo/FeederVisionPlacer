using FeederVisionPlacer.Models;
using FeederVisionPlacer.Services.Interfaces;

namespace FeederVisionPlacer.Simulation;

/// <summary>
/// 视觉处理仿真器 - 模拟物料检测和位姿计算
/// </summary>
public class VisionSimulator : IVisionService
{
    private readonly Random _random = new();
    private CameraCalibration _calibration = new();
    private bool _isProcessing;
    private int _materialIdCounter;

    public event Action<List<MaterialInfo>>? MaterialsDetected;
    public event Action<string>? ProcessingStatusChanged;

    public bool IsProcessing => _isProcessing;

    public async Task<List<MaterialInfo>> DetectMaterialsAsync(byte[] imageData)
    {
        _isProcessing = true;
        ProcessingStatusChanged?.Invoke("正在检测物料...");

        // 仿真处理延迟
        await Task.Delay(200);

        // 随机生成2-5个物料
        var count = _random.Next(2, 6);
        var materials = new List<MaterialInfo>();

        for (int i = 0; i < count; i++)
        {
            materials.Add(new MaterialInfo
            {
                Id = Interlocked.Increment(ref _materialIdCounter),
                X = 100 + _random.NextDouble() * 400,    // 像素坐标X
                Y = 100 + _random.NextDouble() * 300,    // 像素坐标Y
                Angle = _random.NextDouble() * 360,       // 随机角度
                Width = 20 + _random.NextDouble() * 30,   // 20-50mm
                Height = 20 + _random.NextDouble() * 30,  // 20-50mm
                IsGrabbed = false,
                Confidence = 0.7 + _random.NextDouble() * 0.3 // 0.7-1.0
            });
        }

        _isProcessing = false;
        ProcessingStatusChanged?.Invoke($"检测完成，发现 {count} 个物料");
        MaterialsDetected?.Invoke(materials);

        return materials;
    }

    public Task<RobotPose> CalculatePickPoseAsync(MaterialInfo material)
    {
        // 将像素坐标转换为机器人基坐标系下的坐标 (返回值为 mm)
        var (rxMm, ryMm) = _calibration.PixelToRobot(material.X, material.Y);

        // 转换为米
        var rx = rxMm / 1000.0;
        var ry = ryMm / 1000.0;

        // 物料在振动盘上，振动盘位于机器人左侧
        // 振动盘区域: X: -0.55~-0.35m, Y: -0.05~0.15m
        // 将像素坐标映射到振动盘物理区域
        var feederCenterX = -0.45; // 振动盘中心在机器人左侧450mm
        var feederCenterY = 0.05;  // 振动盘中心在机器人前方50mm
        var pickX = feederCenterX + rx * 0.3;
        var pickY = feederCenterY + ry * 0.3;

        // 限制抓取位姿在合理范围内，防止手臂穿出屏幕
        pickX = Math.Clamp(pickX, -0.55, -0.30);
        pickY = Math.Clamp(pickY, -0.10, 0.20);

        // 设置抓取姿态 (朝下抓取)
        // Z=0.05m=50mm 是振动盘表面高度，映射到画布: canvasY=260-0.05*400=240
        // 振动盘在画布上 top=40, 高260, 底部在300
        // 所以 Z=0.05 映射到 240，在振动盘区域内
        var pose = new RobotPose
        {
            X = pickX,
            Y = pickY,
            Z = 0.05, // 抓取高度 50mm (振动盘表面)
            RX = 3.14159, // 180度 (朝下)
            RY = 0,
            RZ = material.Angle * Math.PI / 180.0 // 物料角度
        };

        return Task.FromResult(pose);
    }

    public Task SetCalibrationAsync(CameraCalibration calibration)
    {
        _calibration = calibration;
        return Task.CompletedTask;
    }

    public Task<CameraCalibration> GetCalibrationAsync()
    {
        return Task.FromResult(_calibration);
    }

    public Task<bool> CalibrateAsync(List<(double pixelX, double pixelY, double robotX, double robotY)> points)
    {
        // 仿真标定: 计算仿射变换矩阵
        if (points.Count < 3)
            return Task.FromResult(false);

        // 简化仿真: 假设像素到毫米的转换
        _calibration.ScaleX = 0.5;  // 1像素 = 0.5mm
        _calibration.ScaleY = 0.5;
        _calibration.CameraCenterX = 320;
        _calibration.CameraCenterY = 240;

        return Task.FromResult(true);
    }

    public Task SetDetectionParametersAsync(double minArea, double maxArea, double confidenceThreshold)
    {
        return Task.CompletedTask;
    }

    public Task<bool> CreateTemplateAsync(byte[] templateImage)
    {
        return Task.FromResult(true);
    }

    public Task<bool> LoadTemplateAsync(string templatePath)
    {
        return Task.FromResult(true);
    }
}
