using FeederVisionPlacer.Common;
using FeederVisionPlacer.Services.Interfaces;

namespace FeederVisionPlacer.Simulation;

/// <summary>
/// 柔性振动盘仿真器
/// </summary>
public class FeederSimulator : IFeederService
{
    private readonly Random _random = new();
    private FeederState _state = FeederState.Stopped;
    private double _frequency = 100;
    private double _amplitude = 1.0;
    private CancellationTokenSource? _pulseCts;

    public event Action<FeederState>? StateChanged;
    public event Action<double>? FrequencyUpdated;
    public event Action<double>? AmplitudeUpdated;

    public FeederState State => _state;
    public double CurrentFrequency => _frequency;
    public double CurrentAmplitude => _amplitude;
    public bool CanAdjustFrequency => true;
    public bool CanAdjustAmplitude => true;

    public Task<bool> StartAsync(double frequency = 100, double amplitude = 1.0)
    {
        _frequency = frequency;
        _amplitude = amplitude;
        _state = FeederState.Vibrating;
        StateChanged?.Invoke(_state);
        FrequencyUpdated?.Invoke(_frequency);
        AmplitudeUpdated?.Invoke(_amplitude);
        return Task.FromResult(true);
    }

    public Task<bool> StopAsync()
    {
        _state = FeederState.Stopped;
        _pulseCts?.Cancel();
        StateChanged?.Invoke(_state);
        return Task.FromResult(true);
    }

    public async Task<bool> PulseAsync(double durationMs, double frequency = 100, double amplitude = 1.0)
    {
        await StartAsync(frequency, amplitude);

        _pulseCts = new CancellationTokenSource();
        try
        {
            await Task.Delay((int)durationMs, _pulseCts.Token);
        }
        catch (TaskCanceledException)
        {
            // ignored
        }

        await StopAsync();
        return true;
    }

    public Task<bool> SetFrequencyAsync(double frequencyHz)
    {
        _frequency = Math.Clamp(frequencyHz, 0, 500);
        FrequencyUpdated?.Invoke(_frequency);
        return Task.FromResult(true);
    }

    public Task<bool> SetAmplitudeAsync(double amplitudeMm)
    {
        _amplitude = Math.Clamp(amplitudeMm, 0, 5);
        AmplitudeUpdated?.Invoke(_amplitude);
        return Task.FromResult(true);
    }

    public Task<double> GetFrequencyAsync()
    {
        return Task.FromResult(_frequency);
    }

    public Task<double> GetAmplitudeAsync()
    {
        return Task.FromResult(_amplitude);
    }

    public Task<bool> ResetAsync()
    {
        _state = FeederState.Stopped;
        _frequency = 100;
        _amplitude = 1.0;
        _pulseCts?.Cancel();
        StateChanged?.Invoke(_state);
        FrequencyUpdated?.Invoke(_frequency);
        AmplitudeUpdated?.Invoke(_amplitude);
        return Task.FromResult(true);
    }
}
