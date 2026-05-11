using System.Collections.ObjectModel;
using System.Timers;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FeederVisionPlacer.Common;
using FeederVisionPlacer.Models;
using FeederVisionPlacer.Services.Interfaces;
using Microsoft.Extensions.Logging;
using Timer = System.Timers.Timer;

namespace FeederVisionPlacer.ViewModels;

/// <summary>
/// 主界面 ViewModel - 协调所有子模块
/// </summary>
public partial class MainViewModel : ObservableObject
{
    private readonly IRobotService _robotService;
    private readonly ICameraService _cameraService;
    private readonly IGripperService _gripperService;
    private readonly IFeederService _feederService;
    private readonly IVisionService _visionService;
    private readonly IPlaceLogicService _placeLogicService;
    private readonly ILogger<MainViewModel> _logger;
    private readonly SynchronizationContext _syncContext;

    // 动画定时器
    private Timer? _animationTimer;
    private Timer? _vibrationTimer;
    private readonly Random _random = new();

    // 物料震动偏移
    private readonly Dictionary<int, (double offsetX, double offsetY, double offsetAngle)> _materialVibrationOffsets = new();

    #region 可观察属性

    [ObservableProperty]
    private string _statusBarText = "就绪";

    [ObservableProperty]
    private SystemRunState _systemState = SystemRunState.Idle;

    [ObservableProperty]
    private bool _isRobotConnected;

    [ObservableProperty]
    private bool _isCameraOpened;

    [ObservableProperty]
    private bool _isGripperConnected;

    [ObservableProperty]
    private string _robotPoseText = "";

    [ObservableProperty]
    private string _gripperStatusText = "";

    [ObservableProperty]
    private string _feederStatusText = "";

    [ObservableProperty]
    private int _cycleCount;

    [ObservableProperty]
    private int _totalPlaced;

    [ObservableProperty]
    private int _trayOccupied;

    [ObservableProperty]
    private int _trayTotal = 24;

    [ObservableProperty]
    private bool _isRunning;

    [ObservableProperty]
    private string _robotIp = "192.168.1.200";

    [ObservableProperty]
    private int _robotPort = 7003;

    [ObservableProperty]
    private string _gripperIp = "192.168.1.100";

    [ObservableProperty]
    private int _gripperPort = 502;

    [ObservableProperty]
    private double _feederFrequency = 100;

    [ObservableProperty]
    private double _feederAmplitude = 1.0;

    [ObservableProperty]
    private double _gripperForce = 20;

    [ObservableProperty]
    private double _gripperOpening = 40;

    [ObservableProperty]
    private double _robotSpeed = 0.5;

    [ObservableProperty]
    private bool _useSimulation = true;

    // ===== 机器人手臂动画属性 =====
    [ObservableProperty]
    private double _robotArmBaseX = 410;

    [ObservableProperty]
    private double _robotArmBaseY = 260;

    [ObservableProperty]
    private double _robotArmEndX = 410;

    [ObservableProperty]
    private double _robotArmEndY = 160;

    [ObservableProperty]
    private double _robotArmAngle1 = 0;

    [ObservableProperty]
    private double _robotArmAngle2 = -45;

    [ObservableProperty]
    private double _robotArmAngle3 = 45;

    [ObservableProperty]
    private double _gripperOpenPercent = 60;

    [ObservableProperty]
    private bool _isFeederVibrating;

    #endregion

    /// <summary>系统日志集合</summary>
    public ObservableCollection<string> SystemLogs { get; } = [];

    /// <summary>料盘格子状态集合</summary>
    public ObservableCollection<TrayCellViewModel> TrayCells { get; } = [];

    /// <summary>检测到的物料集合</summary>
    public ObservableCollection<MaterialInfo> DetectedMaterials { get; } = [];

    /// <summary>物料动画位置集合 (用于Canvas定位)</summary>
    public ObservableCollection<MaterialAnimInfo> MaterialAnimations { get; } = [];

    public MainViewModel(
        IRobotService robotService,
        ICameraService cameraService,
        IGripperService gripperService,
        IFeederService feederService,
        IVisionService visionService,
        IPlaceLogicService placeLogicService,
        ILogger<MainViewModel> logger)
    {
        _robotService = robotService;
        _cameraService = cameraService;
        _gripperService = gripperService;
        _feederService = feederService;
        _visionService = visionService;
        _placeLogicService = placeLogicService;
        _logger = logger;
        _syncContext = SynchronizationContext.Current ?? new SynchronizationContext();

        SubscribeEvents();
        InitializeTrayCells();
        StartAnimationTimers();

        // 启动时自动生成初始物料，显示在振动盘上
        GenerateInitialMaterials();
    }

    /// <summary>
    /// 生成初始随机物料，显示在振动盘上
    /// </summary>
    private void GenerateInitialMaterials()
    {
        DetectedMaterials.Clear();
        MaterialAnimations.Clear();
        _materialVibrationOffsets.Clear();

        var count = _random.Next(5, 10);
        for (int i = 0; i < count; i++)
        {
            var material = new MaterialInfo
            {
                Id = i + 1,
                X = 100 + _random.NextDouble() * 400,
                Y = 100 + _random.NextDouble() * 300,
                Angle = _random.NextDouble() * 360,
                Width = 20 + _random.NextDouble() * 30,
                Height = 20 + _random.NextDouble() * 30,
                IsGrabbed = false,
                Confidence = 0.7 + _random.NextDouble() * 0.3
            };
            DetectedMaterials.Add(material);

            var w = 15 + _random.NextDouble() * 15;
            var h = 8 + _random.NextDouble() * 10;
            var angle = _random.NextDouble() * 360;

            var margin = 25;
            var areaSize = 260 - margin * 2;
            var cx = margin + _random.NextDouble() * areaSize;
            var cy = margin + _random.NextDouble() * areaSize;

            MaterialAnimations.Add(new MaterialAnimInfo
            {
                MaterialId = material.Id,
                CanvasX = cx,
                CanvasY = cy,
                Angle = angle,
                Width = w,
                Height = h,
                Confidence = material.Confidence,
                IsGrabbed = material.IsGrabbed
            });
        }

        AddLog($"已生成 {count} 个初始物料，散落在振动盘上");
    }

    private void StartAnimationTimers()
    {
        // 机器人手臂动画定时器 (30fps) - 仅用于空闲时的微小抖动
        _animationTimer = new Timer(33);
        _animationTimer.Elapsed += (s, e) => _syncContext.Post(_ => OnAnimationTick(), null);
        _animationTimer.AutoReset = true;
        _animationTimer.Start();

        // 物料震动动画定时器 (20fps)
        _vibrationTimer = new Timer(50);
        _vibrationTimer.Elapsed += (s, e) => _syncContext.Post(_ => OnVibrationTick(), null);
        _vibrationTimer.AutoReset = true;
        _vibrationTimer.Start();
    }

    /// <summary>
    /// 将机器人3D坐标映射到2D画布位置
    /// 坐标系: X向右(正方向朝向料盘), Z向上, Y向前
    /// 底座在画布 (410, 260)
    /// 振动盘: X≈-0.45m → canvas≈230 (振动盘Border Left=30, 宽260, 中心在160)
    /// 料盘: X≈0.45m → canvas≈590 (料盘Border Left=540, 宽180, 中心在630)
    /// 映射后末端应落在对应区域内
    ///
    /// 料盘放置位姿:
    ///   X = (450 + c*55)/1000, c=0时 X=0.45m → canvasX = 410+0.45*400 = 590
    ///   Y = (-50 + r*55)/1000, r=0时 Y=-0.05m
    ///   Z = 50/1000 = 0.05m → canvasY = 260-0.05*400 = 240
    ///   料盘Border: Left=540, Top=50, Width=180, Height=220 → 底部在Y=270
    ///   所以 canvasY=240 在料盘内部 (50~270)
    /// </summary>
    private void UpdateRobotArmPosition(double x, double y, double z)
    {
        // 比例: 1m = 400px
        var scale = 400.0;
        var baseX = 410.0;
        var baseY = 260.0;

        // X: 向右为正 → canvas向右
        // Z: 向上为正 → canvas向上(减)
        // Y: 向前为正 → canvas轻微向下偏移(透视)，Y的绝对值越大偏移越大
        var canvasX = baseX + x * scale;
        // Y透视偏移: Y为正(向前)时向下偏移，Y为负(向后)时向上偏移
        var perspectiveY = y * scale * 0.15;
        var canvasY = baseY - z * scale + perspectiveY;

        // 限制末端不超出画布合理范围
        canvasX = Math.Clamp(canvasX, 30, 750);
        canvasY = Math.Clamp(canvasY, 30, 400);

        RobotArmEndX = canvasX;
        RobotArmEndY = canvasY;

        // 计算关节角度 (根据末端位置反推)
        var dx = canvasX - RobotArmBaseX;
        var dy = canvasY - RobotArmBaseY;
        var dist = Math.Sqrt(dx * dx + dy * dy);

        if (dist > 10)
        {
            RobotArmAngle1 = Math.Atan2(dy, dx) * 180 / Math.PI;

            var upperArm = 140;
            var foreArm = 120;
            var cosAngle3 = (dist * dist - upperArm * upperArm - foreArm * foreArm) / (2 * upperArm * foreArm);
            cosAngle3 = Math.Clamp(cosAngle3, -1, 1);
            var angle3 = Math.Acos(cosAngle3);
            var angle2 = Math.Atan2(dy, dx) - Math.Atan2(foreArm * Math.Sin(angle3), upperArm + foreArm * Math.Cos(angle3));

            RobotArmAngle2 = angle2 * 180 / Math.PI;
            RobotArmAngle3 = angle3 * 180 / Math.PI;
        }
    }

    /// <summary>
    /// 物料震动动画 - 每帧更新物料位置偏移
    /// 震动时物料随机抖动；震动停止后，物料的基础位置随机漂移（模拟物料被振散到新位置）
    /// </summary>
    private void OnVibrationTick()
    {
        if (IsFeederVibrating)
        {
            // 震动模式：物料随机抖动
            var intensity = FeederAmplitude * FeederFrequency / 100.0;
            var spreadRange = intensity * 2.5;
            var angleRange = intensity * 8;

            foreach (var material in DetectedMaterials.Where(m => !m.IsGrabbed))
            {
                if (!_materialVibrationOffsets.ContainsKey(material.Id))
                {
                    _materialVibrationOffsets[material.Id] = (0, 0, 0);
                }

                var offset = _materialVibrationOffsets[material.Id];

                offset.offsetX += (_random.NextDouble() - 0.5) * spreadRange * 0.3;
                offset.offsetY += (_random.NextDouble() - 0.5) * spreadRange * 0.3;
                offset.offsetAngle += (_random.NextDouble() - 0.5) * angleRange * 0.2;

                offset.offsetX = Math.Clamp(offset.offsetX, -spreadRange, spreadRange);
                offset.offsetY = Math.Clamp(offset.offsetY, -spreadRange, spreadRange);
                offset.offsetAngle = Math.Clamp(offset.offsetAngle, -angleRange, angleRange);

                if (_random.NextDouble() < 0.02 * intensity)
                {
                    offset.offsetX += (_random.NextDouble() - 0.5) * spreadRange * 2;
                    offset.offsetY += (_random.NextDouble() - 0.5) * spreadRange * 2;
                    offset.offsetAngle += (_random.NextDouble() - 0.5) * angleRange * 3;
                    offset.offsetX = Math.Clamp(offset.offsetX, -spreadRange * 2, spreadRange * 2);
                    offset.offsetY = Math.Clamp(offset.offsetY, -spreadRange * 2, spreadRange * 2);
                    offset.offsetAngle = Math.Clamp(offset.offsetAngle, -angleRange * 2, angleRange * 2);
                }

                _materialVibrationOffsets[material.Id] = offset;

                var anim = MaterialAnimations.FirstOrDefault(a => a.MaterialId == material.Id);
                if (anim != null)
                {
                    anim.VibrationOffsetX = offset.offsetX;
                    anim.VibrationOffsetY = offset.offsetY;
                    anim.VibrationAngle = offset.offsetAngle;
                }
            }
        }
        else
        {
            // 震动停止后：物料基础位置随机漂移（模拟物料被振散到新位置）
            // 每帧有概率让物料的基础 CanvasX/CanvasY 发生微小变化
            foreach (var anim in MaterialAnimations.Where(a => !a.IsGrabbed))
            {
                // 缓慢漂移到新位置
                if (_random.NextDouble() < 0.01)
                {
                    var shiftX = (_random.NextDouble() - 0.5) * 10;
                    var shiftY = (_random.NextDouble() - 0.5) * 10;
                    var newX = Math.Clamp(anim.CanvasX + shiftX, 20, 240);
                    var newY = Math.Clamp(anim.CanvasY + shiftY, 20, 240);
                    anim.CanvasX = newX;
                    anim.CanvasY = newY;
                }
                // 缓慢归零震动偏移
                if (Math.Abs(anim.VibrationOffsetX) > 0.1 || Math.Abs(anim.VibrationOffsetY) > 0.1)
                {
                    anim.VibrationOffsetX *= 0.9;
                    anim.VibrationOffsetY *= 0.9;
                    anim.VibrationAngle *= 0.9;
                }
            }
        }
    }

    /// <summary>
    /// 机器人手臂动画 - 每帧更新
    /// 由 RobotSimulator.PoseUpdated 事件驱动，不再自己做插值
    /// </summary>
    private void OnAnimationTick()
    {
        // 空闲时不做额外动作，位置更新由 PoseUpdated 事件驱动
    }

    private void SubscribeEvents()
    {
        _robotService.ConnectionChanged += (connected) =>
        {
            _syncContext.Post(_ => IsRobotConnected = connected, null);
            AddLog(connected ? "机器人已连接" : "机器人已断开");
        };

        _robotService.PoseUpdated += (pose) =>
        {
            _syncContext.Post(_ =>
            {
                RobotPoseText = pose.ToString();
                // 由 RobotSimulator 的插值驱动更新画布位置
                UpdateRobotArmPosition(pose.X, pose.Y, pose.Z);
            }, null);
        };

        _cameraService.ConnectionChanged += (opened) =>
        {
            _syncContext.Post(_ => IsCameraOpened = opened, null);
            AddLog(opened ? "相机已打开" : "相机已关闭");
        };

        _gripperService.ConnectionChanged += (connected) =>
        {
            _syncContext.Post(_ => IsGripperConnected = connected, null);
            AddLog(connected ? "夹爪已连接" : "夹爪已断开");
        };

        _gripperService.StateChanged += (state) =>
        {
            _syncContext.Post(_ =>
            {
                GripperStatusText = $"夹爪: {state}";
                GripperOpenPercent = state == GripperState.Closed ? 10 : 60;
            }, null);
        };

        _gripperService.ForceUpdated += (force) =>
        {
            _syncContext.Post(_ =>
                GripperStatusText = $"夹持力: {force:F1}N", null);
        };

        _feederService.StateChanged += (state) =>
        {
            _syncContext.Post(_ =>
            {
                FeederStatusText = $"振动盘: {state}";
                IsFeederVibrating = state == FeederState.Vibrating;
                if (!IsFeederVibrating)
                {
                    _materialVibrationOffsets.Clear();
                    foreach (var anim in MaterialAnimations)
                    {
                        anim.VibrationOffsetX = 0;
                        anim.VibrationOffsetY = 0;
                        anim.VibrationAngle = 0;
                    }
                }
            }, null);
        };

        _placeLogicService.RunStateChanged += (state) =>
        {
            _syncContext.Post(_ =>
            {
                SystemState = state;
                IsRunning = state == SystemRunState.Running;
                StatusBarText = $"系统状态: {state}";
            }, null);
        };

        _placeLogicService.CycleCountUpdated += (count) =>
        {
            _syncContext.Post(_ => CycleCount = count, null);
        };

        _placeLogicService.TotalPlacedUpdated += (count) =>
        {
            _syncContext.Post(_ =>
            {
                TotalPlaced = count;
                // 同步更新料盘占用计数
                UpdateTrayOccupied();
            }, null);
        };

        _placeLogicService.LogMessage += (msg) => AddLog(msg);
        _placeLogicService.ErrorOccurred += (ex) =>
        {
            AddLog($"错误: {ex.Message}");
            _logger.LogError(ex, "系统运行错误");
        };
    }

    private void InitializeTrayCells()
    {
        TrayCells.Clear();
        for (int r = 0; r < Constants.DefaultTrayRows; r++)
        {
            for (int c = 0; c < Constants.DefaultTrayCols; c++)
            {
                TrayCells.Add(new TrayCellViewModel { Row = r, Col = c });
            }
        }
        TrayTotal = Constants.DefaultTrayRows * Constants.DefaultTrayCols;
        TrayOccupied = 0;
    }

    /// <summary>
    /// 从 PlaceLogicService 的 Tray 同步料盘状态到 UI
    /// </summary>
    private void UpdateTrayOccupied()
    {
        var tray = _placeLogicService.Tray;
        if (tray == null) return;

        var occupied = tray.OccupiedCount;
        TrayOccupied = occupied;

        // 同步每个格子的状态到 TrayCellViewModel
        for (int i = 0; i < tray.Cells.Count && i < TrayCells.Count; i++)
        {
            var cell = tray.Cells[i];
            var cellVm = TrayCells[i];
            if (cell.IsOccupied)
            {
                cellVm.SetOccupied();
            }
            else
            {
                cellVm.Reset();
            }
        }
    }

    private void AddLog(string message)
    {
        _syncContext.Post(_ =>
        {
            var time = DateTime.Now.ToString("HH:mm:ss.fff");
            SystemLogs.Insert(0, $"[{time}] {message}");
            if (SystemLogs.Count > 1000)
                SystemLogs.RemoveAt(SystemLogs.Count - 1);
        }, null);
    }

    /// <summary>
    /// 更新物料动画集合 (在视觉检测后调用)
    /// </summary>
    private void UpdateMaterialAnimations()
    {
        MaterialAnimations.Clear();
        _materialVibrationOffsets.Clear();

        foreach (var material in DetectedMaterials)
        {
            var w = 15 + _random.NextDouble() * 15;
            var h = 8 + _random.NextDouble() * 10;
            var angle = _random.NextDouble() * 360;

            var margin = 25;
            var areaSize = 260 - margin * 2;
            var cx = margin + _random.NextDouble() * areaSize;
            var cy = margin + _random.NextDouble() * areaSize;

            MaterialAnimations.Add(new MaterialAnimInfo
            {
                MaterialId = material.Id,
                CanvasX = cx,
                CanvasY = cy,
                Angle = angle,
                Width = w,
                Height = h,
                Confidence = material.Confidence,
                IsGrabbed = material.IsGrabbed
            });
        }
    }

    #region 命令

    [RelayCommand]
    private async Task ConnectRobotAsync()
    {
        AddLog($"正在连接机器人 {RobotIp}:{RobotPort}...");
        var success = await _robotService.ConnectAsync(RobotIp, RobotPort);
        if (success)
        {
            await _robotService.PowerOnAsync();
            await _robotService.EnableAsync();
            AddLog("机器人上电使能完成");
        }
    }

    [RelayCommand]
    private async Task DisconnectRobotAsync()
    {
        await _robotService.DisconnectAsync();
    }

    [RelayCommand]
    private async Task ConnectCameraAsync()
    {
        AddLog("正在打开相机...");
        var success = await _cameraService.OpenAsync();
        if (success)
            AddLog("相机已打开");
    }

    [RelayCommand]
    private async Task DisconnectCameraAsync()
    {
        await _cameraService.CloseAsync();
    }

    [RelayCommand]
    private async Task ConnectGripperAsync()
    {
        AddLog($"正在连接夹爪 {GripperIp}:{GripperPort}...");
        var success = await _gripperService.ConnectAsync(GripperIp, GripperPort);
        if (success)
        {
            await _gripperService.InitializeAsync();
            AddLog("夹爪初始化完成");
        }
    }

    [RelayCommand]
    private async Task DisconnectGripperAsync()
    {
        await _gripperService.DisconnectAsync();
    }

    [RelayCommand]
    private async Task StartFeederAsync()
    {
        AddLog($"启动振动盘 (频率={FeederFrequency}Hz, 振幅={FeederAmplitude}mm)");
        await _feederService.StartAsync(FeederFrequency, FeederAmplitude);
    }

    [RelayCommand]
    private async Task StopFeederAsync()
    {
        await _feederService.StopAsync();
        AddLog("振动盘已停止");
    }

    [RelayCommand]
    private async Task CaptureImageAsync()
    {
        AddLog("正在拍照...");
        var image = await _cameraService.CaptureImageAsync();
        if (image != null)
        {
            AddLog($"拍照成功 ({image.Length} bytes)");
            var materials = await _visionService.DetectMaterialsAsync(image);
            DetectedMaterials.Clear();
            foreach (var m in materials)
                DetectedMaterials.Add(m);
            AddLog($"检测到 {materials.Count} 个物料");
            UpdateMaterialAnimations();
        }
    }

    [RelayCommand]
    private async Task StartAutoRunAsync()
    {
        if (IsRunning) return;

        var config = new SystemConfig
        {
            RobotIP = RobotIp,
            RobotPort = RobotPort,
            RobotSpeed = (int)(RobotSpeed * 100),
            GripperIP = GripperIp,
            GripperPort = GripperPort,
            GripperForce = GripperForce,
            GripperOpenPercent = 60,
            GripperClosePercent = 10,
            FeederFrequency = FeederFrequency,
            FeederAmplitude = FeederAmplitude,
            PickSafeHeight = 0.2,
            PlaceSafeHeight = 0.15,
            UseSimulation = UseSimulation
        };

        await _placeLogicService.InitializeAsync(config);
        AddLog("开始自动摆盘...");
        await _placeLogicService.StartAsync();
    }

    [RelayCommand]
    private async Task StopAutoRunAsync()
    {
        await _placeLogicService.StopAsync();
        AddLog("自动摆盘已停止");
    }

    [RelayCommand]
    private async Task PauseAutoRunAsync()
    {
        await _placeLogicService.PauseAsync();
        AddLog("自动摆盘已暂停");
    }

    [RelayCommand]
    private async Task ResumeAutoRunAsync()
    {
        await _placeLogicService.ResumeAsync();
        AddLog("自动摆盘已恢复");
    }

    [RelayCommand]
    private async Task ResetSystemAsync()
    {
        await _placeLogicService.ResetAsync();
        DetectedMaterials.Clear();
        MaterialAnimations.Clear();
        _materialVibrationOffsets.Clear();
        TrayCells.Clear();
        InitializeTrayCells();
        CycleCount = 0;
        TotalPlaced = 0;
        TrayOccupied = 0;
        AddLog("系统已复位");
    }

    [RelayCommand]
    private async Task SingleCycleAsync()
    {
        AddLog("执行单步循环...");
        var config = new SystemConfig
        {
            RobotIP = RobotIp,
            RobotPort = RobotPort,
            RobotSpeed = (int)(RobotSpeed * 100),
            GripperIP = GripperIp,
            GripperPort = GripperPort,
            GripperForce = GripperForce,
            GripperOpenPercent = 60,
            GripperClosePercent = 10,
            FeederFrequency = FeederFrequency,
            FeederAmplitude = FeederAmplitude,
            PickSafeHeight = 0.2,
            PlaceSafeHeight = 0.15,
            UseSimulation = UseSimulation
        };
        await _placeLogicService.InitializeAsync(config);
        await _placeLogicService.ExecuteSingleCycleAsync();
        // 循环完成后同步料盘状态
        UpdateTrayOccupied();
    }

    [RelayCommand]
    private void ClearLogs()
    {
        SystemLogs.Clear();
    }

    #endregion
}

/// <summary>
/// 物料动画信息 - 用于Canvas定位和旋转
/// </summary>
public partial class MaterialAnimInfo : ObservableObject
{
    [ObservableProperty]
    private int _materialId;

    [ObservableProperty]
    private double _canvasX;

    [ObservableProperty]
    private double _canvasY;

    [ObservableProperty]
    private double _angle;

    [ObservableProperty]
    private double _width;

    [ObservableProperty]
    private double _height;

    [ObservableProperty]
    private double _confidence;

    [ObservableProperty]
    private bool _isGrabbed;

    // 震动偏移
    [ObservableProperty]
    private double _vibrationOffsetX;

    [ObservableProperty]
    private double _vibrationOffsetY;

    [ObservableProperty]
    private double _vibrationAngle;

    /// <summary>显示用X坐标 (CanvasX + VibrationOffsetX)</summary>
    public double DisplayX => CanvasX + VibrationOffsetX;

    /// <summary>显示用Y坐标 (CanvasY + VibrationOffsetY)</summary>
    public double DisplayY => CanvasY + VibrationOffsetY;

    /// <summary>显示用角度 (Angle + VibrationAngle)</summary>
    public double DisplayAngle => Angle + VibrationAngle;

    partial void OnCanvasXChanged(double value) => OnPropertyChanged(nameof(DisplayX));
    partial void OnCanvasYChanged(double value) => OnPropertyChanged(nameof(DisplayY));
    partial void OnAngleChanged(double value) => OnPropertyChanged(nameof(DisplayAngle));
    partial void OnVibrationOffsetXChanged(double value) => OnPropertyChanged(nameof(DisplayX));
    partial void OnVibrationOffsetYChanged(double value) => OnPropertyChanged(nameof(DisplayY));
    partial void OnVibrationAngleChanged(double value) => OnPropertyChanged(nameof(DisplayAngle));
}

/// <summary>
/// 料盘格子 ViewModel
/// </summary>
public partial class TrayCellViewModel : ObservableObject
{
    [ObservableProperty]
    private int _row;

    [ObservableProperty]
    private int _col;

    [ObservableProperty]
    private bool _isOccupied;

    [ObservableProperty]
    private string _statusColor = "#2D2D2D";

    public void SetOccupied()
    {
        IsOccupied = true;
        StatusColor = "#4CAF50"; // 绿色
    }

    public void Reset()
    {
        IsOccupied = false;
        StatusColor = "#2D2D2D";
    }
}
