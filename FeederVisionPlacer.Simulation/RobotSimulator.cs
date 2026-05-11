using System.Timers;
using FeederVisionPlacer.Common;
using FeederVisionPlacer.Models;
using FeederVisionPlacer.Services.Interfaces;
using Timer = System.Timers.Timer;

namespace FeederVisionPlacer.Simulation;

/// <summary>
/// 机器人仿真器 - 模拟越疆CR系列协作机器人的运动
/// </summary>
public class RobotSimulator : IRobotService
{
    private readonly Timer _updateTimer;
    private readonly Random _random = new();
    private bool _isConnected;
    private bool _isMoving;
    private RobotMotionState _motionState = RobotMotionState.Idle;
    private RobotPose _currentPose = new();
    private JointAngles _currentJoints = new();
    private RobotPose _targetPose = new();
    private JointAngles _targetJoints = new();
    private double _speedPercent = 50;

    // 平滑移动插值
    private RobotPose? _moveStartPose;
    private RobotPose? _moveEndPose;
    private DateTime _moveStartTime;
    private double _moveDurationMs;
    private bool _isInterpolating;

    // 默认初始位姿 - 机器人位于底座正上方 (X=0, Y=0)
    // 这样手臂在画布上从底座向上伸展，视觉上位于振动盘和料盘之间
    private static readonly RobotPose DefaultPose = new()
    {
        X = 0.0, Y = 0.0, Z = 0.4,
        RX = 3.14159, RY = 0.0, RZ = 0.0
    };

    private static readonly JointAngles DefaultJoints = new()
    {
        J1 = 0, J2 = -90, J3 = 90, J4 = 0, J5 = 90, J6 = 0
    };

    public event Action<bool>? ConnectionChanged;
    public event Action<RobotPose>? PoseUpdated;
    public event Action<JointAngles>? JointsUpdated;
    public event Action<RobotMotionState>? MotionStateChanged;

    public bool IsConnected => _isConnected;
    public bool IsMoving => _isMoving;
    public RobotPose CurrentPose => _currentPose;
    public JointAngles CurrentJoints => _currentJoints;

    public RobotSimulator()
    {
        _currentPose = DefaultPose.Clone();
        _currentJoints = DefaultJoints.Clone();
        _targetPose = DefaultPose.Clone();
        _targetJoints = DefaultJoints.Clone();

        _updateTimer = new Timer(Constants.SimulationIntervalMs);
        _updateTimer.Elapsed += OnUpdateTimer;
    }

    public Task<bool> ConnectAsync(string ip, int port)
    {
        _isConnected = true;
        ConnectionChanged?.Invoke(true);
        _updateTimer.Start();
        return Task.FromResult(true);
    }

    public Task DisconnectAsync()
    {
        _isConnected = false;
        _updateTimer.Stop();
        _isMoving = false;
        _isInterpolating = false;
        ConnectionChanged?.Invoke(false);
        return Task.CompletedTask;
    }

    public Task<bool> PowerOnAsync()
    {
        return Task.FromResult(true);
    }

    public Task<bool> EnableAsync()
    {
        return Task.FromResult(true);
    }

    public Task<bool> StopAsync()
    {
        _isMoving = false;
        _isInterpolating = false;
        _motionState = RobotMotionState.Idle;
        MotionStateChanged?.Invoke(_motionState);
        return Task.FromResult(true);
    }

    public async Task<bool> MoveJAsync(JointAngles joints, double speed = 50, double acc = 50)
    {
        if (!_isConnected) return false;
        _targetJoints = joints.Clone();
        _isMoving = true;
        _motionState = RobotMotionState.Moving;
        MotionStateChanged?.Invoke(_motionState);

        // 仿真运动时间
        var duration = Math.Max(500, 2000.0 / speed * 1000);
        await Task.Delay((int)duration);

        _currentJoints = joints.Clone();
        _isMoving = false;
        _motionState = RobotMotionState.Idle;
        JointsUpdated?.Invoke(_currentJoints);
        MotionStateChanged?.Invoke(_motionState);
        return true;
    }

    public async Task<bool> MoveLAsync(RobotPose pose, double speed = 0.5, double acc = 0.5)
    {
        if (!_isConnected) return false;

        _targetPose = pose.Clone();
        _moveStartPose = _currentPose.Clone();
        _moveEndPose = pose.Clone();
        _moveStartTime = DateTime.Now;
        _moveDurationMs = Math.Max(300, 2000.0 / speed);
        _isMoving = true;
        _isInterpolating = true;
        _motionState = RobotMotionState.Moving;
        MotionStateChanged?.Invoke(_motionState);

        // 等待插值完成 (通过定时器更新位姿)
        while (_isInterpolating)
        {
            await Task.Delay(Constants.SimulationIntervalMs);
        }

        _currentPose = pose.Clone();
        _isMoving = false;
        _motionState = RobotMotionState.Idle;
        PoseUpdated?.Invoke(_currentPose);
        MotionStateChanged?.Invoke(_motionState);
        return true;
    }

    public Task<bool> SetSpeedAsync(int speedPercent)
    {
        _speedPercent = Math.Clamp(speedPercent, 1, 100);
        return Task.FromResult(true);
    }

    public Task<RobotPose> GetCurrentPoseAsync()
    {
        return Task.FromResult(_currentPose.Clone());
    }

    public Task<JointAngles> GetCurrentJointsAsync()
    {
        return Task.FromResult(_currentJoints.Clone());
    }

    public Task<bool> SetDigitalOutAsync(int num, bool value)
    {
        // 仿真: 数字输出用于控制夹爪
        return Task.FromResult(true);
    }

    public Task<bool> SetSimulationModeAsync(bool enable)
    {
        return Task.FromResult(true);
    }

    private void OnUpdateTimer(object? sender, ElapsedEventArgs e)
    {
        if (!_isConnected) return;

        if (_isInterpolating && _moveStartPose != null && _moveEndPose != null)
        {
            var elapsed = (DateTime.Now - _moveStartTime).TotalMilliseconds;
            var t = Math.Clamp(elapsed / _moveDurationMs, 0, 1);

            // ease-out cubic
            var eased = 1 - Math.Pow(1 - t, 3);

            _currentPose.X = _moveStartPose.X + (_moveEndPose.X - _moveStartPose.X) * eased;
            _currentPose.Y = _moveStartPose.Y + (_moveEndPose.Y - _moveStartPose.Y) * eased;
            _currentPose.Z = _moveStartPose.Z + (_moveEndPose.Z - _moveStartPose.Z) * eased;
            _currentPose.RX = _moveStartPose.RX + (_moveEndPose.RX - _moveStartPose.RX) * eased;
            _currentPose.RY = _moveStartPose.RY + (_moveEndPose.RY - _moveStartPose.RY) * eased;
            _currentPose.RZ = _moveStartPose.RZ + (_moveEndPose.RZ - _moveStartPose.RZ) * eased;

            PoseUpdated?.Invoke(_currentPose);

            if (t >= 1.0)
            {
                _isInterpolating = false;
            }
        }
        else if (!_isMoving)
        {
            // 仿真微小抖动模拟真实传感器噪声
            _currentPose.X += (_random.NextDouble() - 0.5) * 0.0001;
            _currentPose.Y += (_random.NextDouble() - 0.5) * 0.0001;
            _currentPose.Z += (_random.NextDouble() - 0.5) * 0.0001;

            PoseUpdated?.Invoke(_currentPose);
            JointsUpdated?.Invoke(_currentJoints);
        }
    }
}
