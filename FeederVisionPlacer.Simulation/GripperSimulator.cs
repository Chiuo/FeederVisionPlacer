using FeederVisionPlacer.Common;
using FeederVisionPlacer.Services.Interfaces;

namespace FeederVisionPlacer.Simulation;

/// <summary>
/// 电动夹爪仿真器 - 模拟DH-Robotics夹爪 (Modbus TCP)
/// </summary>
public class GripperSimulator : IGripperService
{
    private readonly Random _random = new();
    private bool _isConnected;
    private GripperState _state = GripperState.Unknown;
    private double _currentForce;
    private double _currentOpening;
    private double _targetForce;
    private double _targetOpening;
    private double _speed = 20; // mm/s

    public const double DefaultMaxOpening = 80; // mm
    public const double DefaultMinOpening = 0;  // mm

    public event Action<bool>? ConnectionChanged;
    public event Action<GripperState>? StateChanged;
    public event Action<double>? ForceUpdated;
    public event Action<double>? OpeningUpdated;

    public bool IsConnected => _isConnected;
    public GripperState State => _state;
    public double CurrentForce => _currentForce;
    public double CurrentOpening => _currentOpening;
    public double MaxOpening => DefaultMaxOpening;
    public double MinOpening => DefaultMinOpening;

    public Task<bool> ConnectAsync(string ip, int port = 502)
    {
        _isConnected = true;
        _state = GripperState.Opened;
        _currentOpening = DefaultMaxOpening;
        ConnectionChanged?.Invoke(true);
        StateChanged?.Invoke(_state);
        OpeningUpdated?.Invoke(_currentOpening);
        return Task.FromResult(true);
    }

    public Task DisconnectAsync()
    {
        _isConnected = false;
        _state = GripperState.Unknown;
        ConnectionChanged?.Invoke(false);
        StateChanged?.Invoke(_state);
        return Task.CompletedTask;
    }

    public Task<bool> InitializeAsync()
    {
        if (!_isConnected) return Task.FromResult(false);
        _currentOpening = DefaultMaxOpening;
        _currentForce = 0;
        _state = GripperState.Opened;
        StateChanged?.Invoke(_state);
        OpeningUpdated?.Invoke(_currentOpening);
        ForceUpdated?.Invoke(_currentForce);
        return Task.FromResult(true);
    }

    public async Task<bool> OpenAsync(double openingMm)
    {
        if (!_isConnected) return false;
        _state = GripperState.Moving;
        StateChanged?.Invoke(_state);

        var distance = Math.Abs(openingMm - _currentOpening);
        var duration = (int)(distance / _speed * 1000);
        await Task.Delay(Math.Max(100, duration));

        _currentOpening = Math.Clamp(openingMm, DefaultMinOpening, DefaultMaxOpening);
        _currentForce = 0;
        _state = GripperState.Opened;
        OpeningUpdated?.Invoke(_currentOpening);
        ForceUpdated?.Invoke(_currentForce);
        StateChanged?.Invoke(_state);
        return true;
    }

    public Task<bool> OpenFullyAsync()
    {
        return OpenAsync(DefaultMaxOpening);
    }

    public async Task<bool> CloseAsync(double openingMm)
    {
        if (!_isConnected) return false;
        _state = GripperState.Moving;
        StateChanged?.Invoke(_state);

        var distance = Math.Abs(_currentOpening - openingMm);
        var duration = (int)(distance / _speed * 1000);
        await Task.Delay(Math.Max(100, duration));

        _currentOpening = Math.Clamp(openingMm, DefaultMinOpening, DefaultMaxOpening);
        _state = GripperState.Closed;
        OpeningUpdated?.Invoke(_currentOpening);
        StateChanged?.Invoke(_state);
        return true;
    }

    public Task<bool> CloseFullyAsync()
    {
        return CloseAsync(DefaultMinOpening);
    }

    public Task<bool> StopAsync()
    {
        _state = _currentOpening > DefaultMaxOpening / 2 ? GripperState.Opened : GripperState.Closed;
        StateChanged?.Invoke(_state);
        return Task.FromResult(true);
    }

    public Task<bool> SetForceAsync(double forceN)
    {
        _targetForce = Math.Clamp(forceN, 0, 100);
        _currentForce = _targetForce;
        ForceUpdated?.Invoke(_currentForce);
        return Task.FromResult(true);
    }

    public Task<bool> SetPositionAsync(double positionMm)
    {
        _targetOpening = Math.Clamp(positionMm, DefaultMinOpening, DefaultMaxOpening);
        _currentOpening = _targetOpening;
        OpeningUpdated?.Invoke(_currentOpening);
        return Task.FromResult(true);
    }

    public Task<bool> SetSpeedAsync(double speedMmPerSec)
    {
        _speed = Math.Clamp(speedMmPerSec, 1, 100);
        return Task.FromResult(true);
    }

    public Task<double> ReadForceAsync()
    {
        // 仿真: 夹持力有微小波动
        _currentForce += (_random.NextDouble() - 0.5) * 0.1;
        _currentForce = Math.Max(0, _currentForce);
        return Task.FromResult(_currentForce);
    }

    public Task<double> ReadPositionAsync()
    {
        return Task.FromResult(_currentOpening);
    }

    public Task<double> ReadTemperatureAsync()
    {
        // 仿真: 温度在25-35度之间
        return Task.FromResult(25 + _random.NextDouble() * 10);
    }

    public async Task<bool> GraspAsync(double openingMm, double forceN)
    {
        if (!_isConnected) return false;

        // 先移动到目标开度
        await CloseAsync(openingMm);
        // 再施加力控
        await SetForceAsync(forceN);

        _state = GripperState.Closed;
        StateChanged?.Invoke(_state);
        return true;
    }

    public async Task<bool> ReleaseAsync(double openingMm)
    {
        if (!_isConnected) return false;

        await SetForceAsync(0);
        await OpenAsync(openingMm);

        _state = GripperState.Opened;
        StateChanged?.Invoke(_state);
        return true;
    }
}
