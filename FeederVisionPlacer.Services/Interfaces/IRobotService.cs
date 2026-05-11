using FeederVisionPlacer.Common;
using FeederVisionPlacer.Models;

namespace FeederVisionPlacer.Services.Interfaces;

/// <summary>
/// 机器人控制服务接口
/// </summary>
public interface IRobotService
{
    /// <summary>连接状态变化事件</summary>
    event Action<bool>? ConnectionChanged;
    /// <summary>位姿更新事件</summary>
    event Action<RobotPose>? PoseUpdated;
    /// <summary>关节角度更新事件</summary>
    event Action<JointAngles>? JointsUpdated;
    /// <summary>运动状态变化事件</summary>
    event Action<RobotMotionState>? MotionStateChanged;

    /// <summary>是否已连接</summary>
    bool IsConnected { get; }
    /// <summary>是否正在运动</summary>
    bool IsMoving { get; }
    /// <summary>当前位姿</summary>
    RobotPose CurrentPose { get; }
    /// <summary>当前关节角度</summary>
    JointAngles CurrentJoints { get; }

    /// <summary>连接机器人</summary>
    Task<bool> ConnectAsync(string ip, int port);
    /// <summary>断开连接</summary>
    Task DisconnectAsync();
    /// <summary>上电</summary>
    Task<bool> PowerOnAsync();
    /// <summary>上使能</summary>
    Task<bool> EnableAsync();
    /// <summary>停止</summary>
    Task<bool> StopAsync();
    /// <summary>关节运动</summary>
    Task<bool> MoveJAsync(JointAngles joints, double speed = 50, double acc = 50);
    /// <summary>直线运动</summary>
    Task<bool> MoveLAsync(RobotPose pose, double speed = 0.5, double acc = 0.5);
    /// <summary>设置速度</summary>
    Task<bool> SetSpeedAsync(int speedPercent);
    /// <summary>获取当前位姿</summary>
    Task<RobotPose> GetCurrentPoseAsync();
    /// <summary>获取当前关节角度</summary>
    Task<JointAngles> GetCurrentJointsAsync();
    /// <summary>设置数字输出 (用于夹爪IO控制)</summary>
    Task<bool> SetDigitalOutAsync(int num, bool value);
    /// <summary>切换仿真模式</summary>
    Task<bool> SetSimulationModeAsync(bool enable);
}
