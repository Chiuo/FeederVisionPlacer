using System.Windows;
using FeederVisionPlacer.Services.Interfaces;
using FeederVisionPlacer.Simulation;
using FeederVisionPlacer.ViewModels;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Serilog;

namespace FeederVisionPlacer.App;

/// <summary>
/// Interaction logic for App.xaml
/// </summary>
public partial class App : Application
{
    private readonly IHost _host;

    public App()
    {
        Log.Logger = new LoggerConfiguration()
            .MinimumLevel.Debug()
            .WriteTo.File("logs/system.log", rollingInterval: RollingInterval.Day)
            .WriteTo.Debug()
            .CreateLogger();

        _host = Host.CreateDefaultBuilder()
            .UseSerilog()
            .ConfigureServices((context, services) =>
            {
                // 注册服务接口 - 仿真实现
                services.AddSingleton<IRobotService, RobotSimulator>();
                services.AddSingleton<ICameraService, CameraSimulator>();
                services.AddSingleton<IGripperService, GripperSimulator>();
                services.AddSingleton<IFeederService, FeederSimulator>();
                services.AddSingleton<IVisionService, VisionSimulator>();
                services.AddSingleton<IPlaceLogicService, PlaceLogicSimulator>();

                // 注册 ViewModels
                services.AddSingleton<MainViewModel>();

                // 注册 MainWindow
                services.AddSingleton<MainWindow>();
            })
            .Build();
    }

    protected override async void OnStartup(StartupEventArgs e)
    {
        await _host.StartAsync();

        var mainWindow = _host.Services.GetRequiredService<MainWindow>();
        mainWindow.DataContext = _host.Services.GetRequiredService<MainViewModel>();
        mainWindow.Show();

        base.OnStartup(e);
    }

    protected override async void OnExit(ExitEventArgs e)
    {
        await _host.StopAsync();
        Log.CloseAndFlush();
        base.OnExit(e);
    }
}
