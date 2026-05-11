# 柔性振动盘上料摆盘系统 — 技术方案

> **项目名称：** FeederVisionPlacer  
> **版本：** v1.0.0  
> **目标平台：** Windows 10+ / .NET 10  
> **框架：** WPF (Windows Presentation Foundation)

---

## 一、项目概述

本项目是一套**柔性振动盘上料与视觉引导摆盘系统**，面向工业自动化场景，实现从散乱物料自动上料到精准摆盘的全流程自动化。系统通过**机器视觉识别**物料位置与姿态，由**协作机器人**完成抓取与放置，适用于电子元器件、小五金件等精密物料的自动化生产。

### 核心价值

| 价值点 | 说明 |
|--------|------|
| 🤖 **自动化替代人工** | 替代人工摆盘，提升效率与一致性 |
| 👁️ **视觉引导** | 基于机器视觉识别物料位姿，适应散乱上料 |
| 🔄 **柔性生产** | 支持多种物料规格，快速切换 |
| 🧪 **仿真先行** | 内置完整仿真环境，降低调试风险 |
| 📊 **数据追溯** | 全流程日志记录，支持质量追溯 |

---

## 二、系统架构

### 2.1 整体架构图

```mermaid
graph TB
    subgraph UI层[WPF 客户端 UI]
        MV[MainWindow.xaml<br/>主界面]
        CV[Converters<br/>值转换器]
    end

    subgraph ViewModel层[ViewModel 层]
        MainVM[MainViewModel<br/>主视图模型]
        TrayVM[TrayCellViewModel<br/>料盘格子模型]
        MatAnim[MaterialAnimInfo<br/>物料动画模型]
    end

    subgraph 服务接口层[Service Interfaces]
        IRobot[IRobotService<br/>机器人接口]
        ICam[ICameraService<br/>相机接口]
        IGrip[IGripperService<br/>夹爪接口]
        IFeed[IFeederService<br/>振动盘接口]
        IVis[IVisionService<br/>视觉接口]
        IPlace[IPlaceLogicService<br/>摆盘逻辑接口]
    end

    subgraph 仿真实现层[Simulation Implementations]
        RobotSim[RobotSimulator<br/>机器人仿真]
        CamSim[CameraSimulator<br/>相机仿真]
        GripSim[GripperSimulator<br/>夹爪仿真]
        FeedSim[FeederSimulator<br/>振动盘仿真]
        VisSim[VisionSimulator<br/>视觉仿真]
        PlaceSim[PlaceLogicSimulator<br/>摆盘逻辑仿真]
    end

    subgraph 模型层[Domain Models]
        RobotPose[RobotPose<br/>机器人位姿]
        JointAngles[JointAngles<br/>关节角度]
        MaterialInfo[MaterialInfo<br/>物料信息]
        TrayInfo[TrayInfo<br/>料盘信息]
        TrayCell[TrayCell<br/>料盘格子]
    end

    subgraph 公共层[Common]
        Constants[Constants<br/>系统常量]
        Enums[SystemRunState<br/>RobotMotionState<br/>GripperState<br/>FeederState<br/>CameraState]
    end

    MV --> MainVM
    MainVM --> IRobot & ICam & IGrip & IFeed & IVis & IPlace
    IRobot --> RobotSim
    ICam --> CamSim
    IGrip --> GripSim
    IFeed --> FeedSim
    IVis --> VisSim
    IPlace --> PlaceSim
    RobotSim & CamSim & GripSim & FeedSim & VisSim & PlaceSim --> RobotPose & MaterialInfo & TrayInfo
    IRobot & ICam & IGrip & IFeed --> Constants & Enums
```

### 2.2 项目分层结构

```
FeederVisionPlacer.slnx
├── FeederVisionPlacer.App          # WPF 应用程序入口 (UI层)
├── FeederVisionPlacer.ViewModels   # ViewModel 层 (MVVM)
├── FeederVisionPlacer.Services     # 服务接口定义层
├── FeederVisionPlacer.Simulation   # 仿真实现层
├── FeederVisionPlacer.Models       # 领域模型层
├── FeederVisionPlacer.Common       # 公共常量与枚举
└── FeederVisionPlacer.Presentation # 预留展示层
```

### 2.3 依赖关系

```mermaid
graph LR
    App[App] --> ViewModels[ViewModels]
    App --> Simulation[Simulation]
    App --> Services[Services]
    App --> Models[Models]
    App --> Common[Common]
    ViewModels --> Services
    ViewModels --> Simulation
    ViewModels --> Models
    ViewModels --> Common
    Simulation --> Services
    Simulation --> Models
    Simulation --> Common
    Services --> Models
    Services --> Common
    Presentation --> ViewModels
    Presentation --> Models
    Presentation --> Common
```

---

## 三、核心技术栈

| 技术 | 用途 | 版本 |
|------|------|------|
| **.NET 10** | 运行时框架 | net10.0-windows |
| **WPF** | 桌面 UI 框架 | 内置 |
| **CommunityToolkit.Mvvm** | MVVM 架构支持 | 8.4.2 |
| **MaterialDesignThemes** | UI 主题与控件 | 5.3.2 |
| **Microsoft.Extensions.Hosting** | 依赖注入/生命周期管理 | 10.0.7 |
| **Serilog** | 结构化日志 | 4.3.1 |
| **NModbus4** | Modbus TCP 通信 (夹爪) | 2.1.0 |

---

## 四、功能模块详解

### 4.1 设备控制面板（左侧区域）

系统提供四大设备的集中控制界面：

| 模块 | 功能 | 关键参数 |
|------|------|----------|
| 🤖 **机器人控制** | 连接/断开、上电使能、位姿监控 | IP、端口、实时位姿 |
| 📷 **相机控制** | 打开/关闭、拍照检测 | 曝光时间、增益 |
| ✊ **夹爪控制** | 连接/断开、夹持力调节、开度控制 | IP、端口、夹持力 0-100N |
| 📳 **振动盘控制** | 启动/停止、频率/振幅调节 | 频率 0-500Hz、振幅 0-5mm |

### 4.2 仿真视图（中间区域）

可视化仿真界面，实时展示设备状态与物料运动：

- **柔性振动盘**：显示物料散落状态，振动时物料动态散开
- **协作机器人**：6轴机器人手臂动画，平滑插值运动
- **料盘**：4×6 格位，实时显示占用状态
- **操作按钮**：单步循环、自动运行、暂停、恢复、停止、复位

### 4.3 状态监控（右侧区域）

| 区域 | 内容 |
|------|------|
| 📊 **运行统计** | 循环次数、已放置数量、料盘占用率 |
| 📝 **系统日志** | 实时滚动日志，支持清空 |
| 🔵 **状态指示灯** | 机器人/相机/夹爪连接状态 |

### 4.4 自动摆盘流程

```mermaid
flowchart TD
    A[开始循环] --> B[振动盘脉冲振动<br/>使物料散开]
    B --> C[相机拍照]
    C --> D[视觉检测物料<br/>识别位置/角度/置信度]
    D --> E{检测到物料?}
    E -->|否| B
    E -->|是| F[选取置信度最高物料]
    F --> G[计算机器人抓取位姿]
    G --> H[机器人移动到抓取上方<br/>安全高度]
    H --> I[机器人下降到抓取位置]
    I --> J[夹爪闭合抓取物料]
    J --> K[机器人上升到安全高度]
    K --> L[查找料盘空位]
    L --> M{料盘已满?}
    M -->|是| N[摆盘完成]
    M -->|否| O[机器人移动到料盘位置]
    O --> P[机器人下降到放置位置]
    P --> Q[夹爪释放物料]
    Q --> R[机器人回到安全高度]
    R --> S[更新计数]
    S --> T{料盘已满?}
    T -->|是| N
    T -->|否| A
```

### 4.5 设备通信协议

| 设备 | 通信方式 | 协议 | 备注 |
|------|----------|------|------|
| **越疆CR系列机器人** | TCP Socket | 自定义协议 | 端口 7003 |
| **DH-Robotics 夹爪** | Modbus TCP | Modbus | 端口 502 |
| **海康相机** | GigE Vision | GenICam | 预留接口 |
| **柔性振动盘** | 数字IO/模拟量 | 自定义 | 频率/振幅控制 |

---

## 五、领域模型设计

### 5.1 核心实体

```mermaid
classDiagram
    class RobotPose {
        +double X
        +double Y
        +double Z
        +double RX
        +double RY
        +double RZ
        +ToArray()
        +FromArray()
        +Clone()
    }

    class JointAngles {
        +double J1~J6
        +ToArray()
        +FromArray()
        +Clone()
    }

    class MaterialInfo {
        +int Id
        +double X, Y
        +double Angle
        +double Width, Height
        +bool IsGrabbed
        +double Confidence
    }

    class TrayInfo {
        +int Rows, Cols
        +double CellWidth, CellHeight, CellDepth
        +double OriginX, OriginY, OriginZ
        +List~TrayCell~ Cells
        +InitializeCells()
        +GetNextEmptyCell()
    }

    class TrayCell {
        +int Row, Col
        +bool IsOccupied
        +MaterialInfo Material
        +RobotPose PlacePose
    }

    RobotPose --> TrayCell : PlacePose
    MaterialInfo --> TrayCell : Material
    TrayInfo *--> TrayCell : Cells
```

### 5.2 系统状态枚举

| 枚举 | 值 | 说明 |
|------|-----|------|
| `SystemRunState` | Idle / Running / Paused / Stopped / Error / Completed | 系统运行状态 |
| `RobotMotionState` | Idle / Moving / Waiting / Error | 机器人运动状态 |
| `GripperState` | Unknown / Opened / Closed / Moving / Error | 夹爪状态 |
| `FeederState` | Stopped / Vibrating / Error | 振动盘状态 |
| `CameraState` | Disconnected / Connected / Grabbing / Error | 相机状态 |

---

## 六、仿真系统设计

系统内置完整的仿真层，可在无实际硬件的情况下完成全流程验证：

| 仿真器 | 模拟对象 | 关键特性 |
|--------|----------|----------|
| `RobotSimulator` | 越疆CR系列6轴协作机器人 | 平滑插值运动、ease-out缓动、传感器噪声模拟 |
| `CameraSimulator` | 海康工业相机 | 640×480灰度图生成、物料圆形模拟 |
| `GripperSimulator` | DH-Robotics电动夹爪 | Modbus TCP通信、力控/位置控制、温度模拟 |
| `FeederSimulator` | 柔性振动盘 | 频率/振幅调节、脉冲振动模式 |
| `VisionSimulator` | 视觉处理系统 | 物料检测、位姿计算、相机标定 |
| `PlaceLogicSimulator` | 摆盘逻辑控制器 | 协调全流程、自动循环、异常处理 |

---

## 七、UI 界面设计

### 7.1 界面布局

```
┌─────────────────────────────────────────────────────────────┐
│ 🏭 柔性振动盘上料摆盘系统 v1.0.0    ●机器人 ●相机 ●夹爪   │
├──────────┬──────────────────────────────────┬───────────────┤
│          │                                  │  📊 运行状态   │
│ 🤖 机器人│     🎯 仿真视图                   │  循环: 12     │
│ 📷 相机  │                                  │  放置: 10     │
│ ✊ 夹爪  │  ┌──────┐   🤖   ┌──────┐       │  料盘: 10/24  │
│ 📳 振动盘│  │振动盘│──→──→│ 料盘 │       │               │
│ ⚙ 系统  │  │物料  │ 机器人 │ 4×6 │       │  📝 系统日志   │
│          │  └──────┘       └──────┘       │  [10:00:01]...│
│          │                                  │  [10:00:00]...│
│          │  [▶单步] [▶▶自动] [⏸暂停] ...   │               │
├──────────┴──────────────────────────────────┴───────────────┤
│ 就绪                             仿真模式 | 越疆CR | DH夹爪  │
└─────────────────────────────────────────────────────────────┘
```

### 7.2 设计风格

- **暗色主题**：深色背景 (#1E1E1E) + 蓝色强调 (#64B5F6)
- **卡片式布局**：圆角卡片分区，清晰的信息层级
- **实时动画**：机器人手臂平滑运动、物料振动散开效果
- **状态指示**：绿/红指示灯直观显示设备连接状态

---

## 八、技术亮点

### 8.1 MVVM 架构 + 依赖注入

- 使用 `CommunityToolkit.Mvvm` 实现 MVVM 模式
- 通过 `Microsoft.Extensions.Hosting` 实现依赖注入
- 服务接口与实现分离，便于切换仿真/真实设备

### 8.2 平滑动画系统

- 机器人手臂采用 **ease-out cubic 缓动函数** 实现平滑运动
- 物料振动动画模拟物理散落效果
- 60fps 动画刷新率，视觉体验流畅

### 8.3 3D→2D 坐标映射

- 将机器人 3D 空间坐标 (m) 映射到 2D 画布坐标 (px)
- 侧视图投影，兼顾深度感与清晰度
- 逆运动学计算关节角度用于视觉展示

### 8.4 结构化日志

- 使用 Serilog 实现文件日志 + Debug 输出
- 日志按日滚动，便于追溯
- UI 实时显示最近 1000 条日志

---

## 九、开发与运行环境

| 项目 | 要求 |
|------|------|
| **SDK** | .NET 10 SDK |
| **IDE** | Visual Studio 2022+ / JetBrains Rider |
| **操作系统** | Windows 10 / Windows 11 |
| **分辨率** | 推荐 1920×1080 及以上 |

### 构建与运行

```bash
# 还原依赖
dotnet restore

# 构建项目
dotnet build

# 运行应用
dotnet run --project FeederVisionPlacer.App
```

---

## 十、项目状态与后续规划

### ✅ 已完成

- [x] 完整 WPF 桌面应用框架搭建
- [x] 6大服务接口定义
- [x] 全设备仿真实现（机器人、相机、夹爪、振动盘、视觉、摆盘逻辑）
- [x] 可视化仿真视图（含机器人手臂动画、物料振动效果）
- [x] 自动摆盘全流程逻辑
- [x] MVVM 架构 + 依赖注入
- [x] 结构化日志系统

### 🔜 后续可扩展

| 方向 | 说明 |
|------|------|
| **真实设备驱动** | 实现各服务接口的真实硬件驱动层 |
| **多相机支持** | 支持多视角相机，提升检测精度 |
| **AI 视觉检测** | 集成深度学习模型，提升物料识别率 |
| **多料盘管理** | 支持料盘自动更换，实现连续生产 |
| **MES 对接** | 与制造执行系统数据对接 |
| **远程监控** | 基于 Web 的远程监控界面 |
| **报表系统** | 生产数据统计与报表导出 |

---

> **文档版本：** v1.0  
> **编制日期：** 2026-05-10  
> **适用场景：** 客户技术方案展示 / 项目立项评审
