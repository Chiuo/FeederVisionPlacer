using Microsoft.Extensions.Logging;
using FeederVisionPlacer.Common;
using FeederVisionPlacer.Models;
using FeederVisionPlacer.Services.Interfaces;

namespace FeederVisionPlacer.Simulation;

/// <summary>
/// 摆盘逻辑仿真器 - 协调各仿真设备完成自动摆盘流程
/// </summary>
public class PlaceLogicSimulator : IPlaceLogicService
{
    private readonly IRobotService _robotService;
    private readonly ICameraService _cameraService;
    private readonly IGripperService _gripperService;
    private readonly IFeederService _feederService;
    private readonly IVisionService _visionService;
    private readonly ILogger<PlaceLogicSimulator> _logger;

    private SystemRunState _currentState = SystemRunState.Idle;
    private int _cycleCount;
    private int _totalPlaced;
    private TrayInfo _tray = new();
    private SystemConfig _config = new();
    private CancellationTokenSource? _autoRunCts;
    private bool _useSimulation = true;

    public event Action<SystemRunState>? RunStateChanged;
    public event Action<int>? CycleCountUpdated;
    public event Action<int>? TotalPlacedUpdated;
    public event Action<string>? LogMessage;
    public event Action<Exception>? ErrorOccurred;

    public SystemRunState CurrentState => _currentState;
    public int CycleCount => _cycleCount;
    public int TotalPlaced => _totalPlaced;
    public TrayInfo Tray => _tray;
    public bool UseSimulation
    {
        get => _useSimulation;
        set => _useSimulation = value;
    }

    public PlaceLogicSimulator(
        IRobotService robotService,
        ICameraService cameraService,
        IGripperService gripperService,
        IFeederService feederService,
        IVisionService visionService,
        ILogger<PlaceLogicSimulator> logger)
    {
        _robotService = robotService;
        _cameraService = cameraService;
        _gripperService = gripperService;
        _feederService = feederService;
        _visionService = visionService;
        _logger = logger;
    }

    public async Task<bool> InitializeAsync(SystemConfig config)
    {
        _config = config;
        _tray = config.Tray ?? new TrayInfo();
        _tray.InitializeCells();

        _cycleCount = 0;
        _totalPlaced = 0;
        _currentState = SystemRunState.Idle;

        LogMessage?.Invoke("摆盘系统初始化完成");
        return true;
    }

    public async Task<bool> StartAsync()
    {
        if (_currentState == SystemRunState.Running) return false;

        _currentState = SystemRunState.Running;
        RunStateChanged?.Invoke(_currentState);
        LogMessage?.Invoke("自动摆盘流程启动");

        _autoRunCts = new CancellationTokenSource();
        _ = AutoRunLoopAsync(_autoRunCts.Token);

        return true;
    }

    public Task<bool> PauseAsync()
    {
        if (_currentState != SystemRunState.Running) return Task.FromResult(false);

        _currentState = SystemRunState.Paused;
        RunStateChanged?.Invoke(_currentState);
        LogMessage?.Invoke("摆盘流程已暂停");
        return Task.FromResult(true);
    }

    public Task<bool> ResumeAsync()
    {
        if (_currentState != SystemRunState.Paused) return Task.FromResult(false);

        _currentState = SystemRunState.Running;
        RunStateChanged?.Invoke(_currentState);
        LogMessage?.Invoke("摆盘流程已恢复");
        return Task.FromResult(true);
    }

    public async Task<bool> StopAsync()
    {
        _autoRunCts?.Cancel();
        _currentState = SystemRunState.Stopped;
        RunStateChanged?.Invoke(_currentState);
        LogMessage?.Invoke("摆盘流程已停止");
        return true;
    }

    public async Task<bool> ResetAsync()
    {
        _autoRunCts?.Cancel();
        _cycleCount = 0;
        _totalPlaced = 0;
        _tray.InitializeCells();
        _currentState = SystemRunState.Idle;

        CycleCountUpdated?.Invoke(_cycleCount);
        TotalPlacedUpdated?.Invoke(_totalPlaced);
        RunStateChanged?.Invoke(_currentState);
        LogMessage?.Invoke("摆盘系统已复位");
        return true;
    }

    public async Task<bool> ExecuteSingleCycleAsync()
    {
        try
        {
            LogMessage?.Invoke($"--- 开始第 {_cycleCount + 1} 次循环 ---");

            // Step 1: 振动盘脉冲振动
            LogMessage?.Invoke("振动盘启动...");
            await _feederService.PulseAsync(1000, _config.FeederFrequency, _config.FeederAmplitude);
            await Task.Delay(500);

            // Step 2: 相机拍照
            LogMessage?.Invoke("相机拍照...");
            var image = await _cameraService.CaptureImageAsync();
            if (image == null)
            {
                LogMessage?.Invoke("拍照失败");
                return false;
            }

            // Step 3: 视觉检测
            LogMessage?.Invoke("视觉检测物料...");
            var materials = await _visionService.DetectMaterialsAsync(image);
            var availableMaterials = materials.Where(m => !m.IsGrabbed).ToList();

            if (availableMaterials.Count == 0)
            {
                LogMessage?.Invoke("未检测到物料，重新振动...");
                return false;
            }

            // Step 4: 选取置信度最高的物料
            var targetMaterial = availableMaterials.OrderByDescending(m => m.Confidence).First();
            LogMessage?.Invoke($"选中物料 ID={targetMaterial.Id}, 置信度={targetMaterial.Confidence:F2}");

            // Step 5: 计算机器人抓取位姿
            var pickPose = await _visionService.CalculatePickPoseAsync(targetMaterial);

            // Step 6: 移动到安全高度
            var safeApproachPose = pickPose.Clone();
            safeApproachPose.Z = _config.PickSafeHeight;
            LogMessage?.Invoke("机器人移动到抓取上方安全位置...");
            await _robotService.MoveLAsync(safeApproachPose, _config.RobotSpeed);

            // Step 7: 下降到抓取位置
            LogMessage?.Invoke("机器人下降到抓取位置...");
            await _robotService.MoveLAsync(pickPose, _config.RobotSpeed * 0.5);

            // Step 8: 夹爪闭合抓取
            LogMessage?.Invoke("夹爪抓取物料...");
            await _gripperService.GraspAsync(_config.GripperClosePercent, _config.GripperForce);
            targetMaterial.IsGrabbed = true;
            await Task.Delay(300);

            // Step 9: 上升到安全高度
            LogMessage?.Invoke("机器人上升...");
            await _robotService.MoveLAsync(safeApproachPose, _config.RobotSpeed);

            // Step 10: 移动到料盘放置位
            var emptyCell = _tray.GetNextEmptyCell();
            if (emptyCell == null)
            {
                LogMessage?.Invoke("料盘已满！");
                _currentState = SystemRunState.Completed;
                RunStateChanged?.Invoke(_currentState);
                return true;
            }

            var placeApproachPose = emptyCell.PlacePose.Clone();
            placeApproachPose.Z = _config.PlaceSafeHeight;
            LogMessage?.Invoke($"机器人移动到料盘 [{emptyCell.Row},{emptyCell.Col}]...");
            await _robotService.MoveLAsync(placeApproachPose, _config.RobotSpeed);

            // Step 11: 下降到放置位置
            await _robotService.MoveLAsync(emptyCell.PlacePose, _config.RobotSpeed * 0.5);

            // Step 12: 夹爪释放
            LogMessage?.Invoke("夹爪释放物料...");
            await _gripperService.ReleaseAsync(_config.GripperOpenPercent);
            emptyCell.IsOccupied = true;
            emptyCell.Material = targetMaterial;
            await Task.Delay(300);

            // Step 13: 回到安全高度
            await _robotService.MoveLAsync(placeApproachPose, _config.RobotSpeed);

            // 更新计数
            _cycleCount++;
            _totalPlaced++;
            CycleCountUpdated?.Invoke(_cycleCount);
            TotalPlacedUpdated?.Invoke(_totalPlaced);

            LogMessage?.Invoke($"--- 第 {_cycleCount} 次循环完成，已放置 {_totalPlaced} 个物料 ---");

            // 检查料盘是否已满
            if (_tray.IsFull)
            {
                _currentState = SystemRunState.Completed;
                RunStateChanged?.Invoke(_currentState);
                LogMessage?.Invoke("料盘已满，摆盘完成！");
            }

            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "摆盘循环执行失败");
            ErrorOccurred?.Invoke(ex);
            _currentState = SystemRunState.Error;
            RunStateChanged?.Invoke(_currentState);
            LogMessage?.Invoke($"错误: {ex.Message}");
            return false;
        }
    }

    public Task<string> GetStatusSummaryAsync()
    {
        var summary = $"状态: {_currentState}\n" +
                      $"循环次数: {_cycleCount}\n" +
                      $"已放置: {_totalPlaced}/{_tray.TotalCount}\n" +
                      $"料盘占用: {_tray.OccupiedCount}/{_tray.TotalCount}\n" +
                      $"机器人连接: {_robotService.IsConnected}\n" +
                      $"夹爪状态: {_gripperService.State}";
        return Task.FromResult(summary);
    }

    public Task SetTrayConfigAsync(int rows, int cols, double cellWidth, double cellHeight)
    {
        _tray.Rows = rows;
        _tray.Cols = cols;
        _tray.CellWidth = cellWidth;
        _tray.CellHeight = cellHeight;
        _tray.InitializeCells();
        return Task.CompletedTask;
    }

    public Task SetSafeHeightsAsync(double pickSafeZ, double placeSafeZ)
    {
        _config.PickSafeHeight = pickSafeZ;
        _config.PlaceSafeHeight = placeSafeZ;
        return Task.CompletedTask;
    }

    private async Task AutoRunLoopAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            if (_currentState == SystemRunState.Paused)
            {
                await Task.Delay(200, ct);
                continue;
            }

            if (_currentState == SystemRunState.Completed || _currentState == SystemRunState.Stopped)
                break;

            var success = await ExecuteSingleCycleAsync();
            if (!success)
            {
                // 检测失败，等待后重新振动
                LogMessage?.Invoke("本次循环未成功，等待后重试...");
                await Task.Delay(1000, ct);
                continue;
            }

            // 循环间隔
            await Task.Delay(500, ct);
        }

        LogMessage?.Invoke("自动运行循环结束");
    }
}