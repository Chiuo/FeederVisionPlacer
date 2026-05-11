using FeederVisionPlacer.Models;

namespace FeederVisionPlacer.Services.Interfaces;

/// <summary>
/// 视觉处理服务接口 (图像识别与定位)
/// </summary>
public interface IVisionService
{
    /// <summary>物料检测完成事件</summary>
    event Action<List<MaterialInfo>>? MaterialsDetected;
    /// <summary>视觉处理状态事件</summary>
    event Action<string>? ProcessingStatusChanged;

    /// <summary>是否正在处理</summary>
    bool IsProcessing { get; }

    /// <summary>处理图像并检测物料</summary>
    Task<List<MaterialInfo>> DetectMaterialsAsync(byte[] imageData);

    /// <summary>计算物料抓取位姿 (将像素坐标转为机器人基坐标系)</summary>
    Task<RobotPose> CalculatePickPoseAsync(MaterialInfo material);

    /// <summary>设置相机标定参数</summary>
    Task SetCalibrationAsync(CameraCalibration calibration);

    /// <summary>获取当前标定参数</summary>
    Task<CameraCalibration> GetCalibrationAsync();

    /// <summary>标定: 像素坐标到机器人坐标转换</summary>
    Task<bool> CalibrateAsync(List<(double pixelX, double pixelY, double robotX, double robotY)> points);

    /// <summary>设置检测参数 (如阈值、最小面积等)</summary>
    Task SetDetectionParametersAsync(double minArea, double maxArea, double confidenceThreshold);

    /// <summary>创建模板 (用于匹配)</summary>
    Task<bool> CreateTemplateAsync(byte[] templateImage);

    /// <summary>加载模板</summary>
    Task<bool> LoadTemplateAsync(string templatePath);
}
