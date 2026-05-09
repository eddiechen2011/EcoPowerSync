# Tasks

## Phase 1: 项目初始化
- [x] Task 1: 创建解决方案和项目结构
  - [x] SubTask 1.1: 创建 PowerManagement.sln 解决方案
  - [x] SubTask 1.2: 创建 PowerManagement.Core 类库项目
  - [x] SubTask 1.3: 创建 PowerManagement.Host WPF 项目
  - [x] SubTask 1.4: 创建 PowerManagement.Client WPF 项目
  - [x] SubTask 1.5: 添加项目引用和 NuGet 包

## Phase 2: 核心功能实现
- [x] Task 2: 实现活动检测服务 (ActivityMonitor)
  - [x] SubTask 2.1: 创建 IActivityMonitor 接口
  - [x] SubTask 2.2: 实现 Windows API 调用检测用户输入
  - [x] SubTask 2.3: 实现空闲状态检测逻辑
  - [x] SubTask 2.4: 添加状态变更事件

- [x] Task 3: 实现电源计划管理服务 (PowerPlanManager)
  - [x] SubTask 3.1: 创建 IPowerPlanManager 接口
  - [x] SubTask 3.2: 实现电源计划枚举和 GUID 管理
  - [x] SubTask 3.3: 实现电源计划切换功能
  - [x] SubTask 3.4: 实现当前电源计划获取功能

- [x] Task 4: 实现网络通信服务 (NetworkService)
  - [x] SubTask 4.1: 创建消息模型和协议
  - [x] SubTask 4.2: 实现主机端 TCP Server
  - [x] SubTask 4.3: 实现分机端 TCP Client
  - [x] SubTask 4.4: 实现心跳机制
  - [x] SubTask 4.5: 实现 JSON 消息序列化

- [x] Task 5: 实现状态管理器 (StatusManager)
  - [x] SubTask 5.1: 创建 IStatusManager 接口
  - [x] SubTask 5.2: 实现状态汇总逻辑
  - [x] SubTask 5.3: 实现电源计划切换决策逻辑
  - [x] SubTask 5.4: 添加状态变更通知事件

## Phase 3: 用户界面实现
- [x] Task 6: 实现主机端界面
  - [x] SubTask 6.1: 创建主窗口布局
  - [x] SubTask 6.2: 实现分机列表显示
  - [x] SubTask 6.3: 实现电源计划状态显示
  - [x] SubTask 6.4: 实现设置面板
  - [x] SubTask 6.5: 实现系统托盘功能

- [x] Task 7: 实现分机端界面
  - [x] SubTask 7.1: 创建主窗口布局
  - [x] SubTask 7.2: 实现连接状态显示
  - [x] SubTask 7.3: 实现主机地址配置
  - [x] SubTask 7.4: 实现系统托盘功能

## Phase 4: 配置和集成
- [x] Task 8: 实现配置管理
  - [x] SubTask 8.1: 创建配置模型
  - [x] SubTask 8.2: 实现 JSON 配置文件读写
  - [x] SubTask 8.3: 实现配置变更保存

- [x] Task 9: 服务集成和依赖注入
  - [x] SubTask 9.1: 配置依赖注入容器
  - [x] SubTask 9.2: 注册所有服务
  - [x] SubTask 9.3: 实现服务生命周期管理

## Phase 5: 测试和优化
- [x] Task 10: 功能测试和优化
  - [x] SubTask 10.1: 测试活动检测功能
  - [x] SubTask 10.2: 测试电源计划切换功能
  - [x] SubTask 10.3: 测试网络通信功能
  - [x] SubTask 10.4: 测试整体集成功能
  - [x] SubTask 10.5: 性能优化和内存泄漏检查

# Task Dependencies
- [Task 2] depends on [Task 1]
- [Task 3] depends on [Task 1]
- [Task 4] depends on [Task 1]
- [Task 5] depends on [Task 2, Task 3, Task 4]
- [Task 6] depends on [Task 5]
- [Task 7] depends on [Task 4]
- [Task 8] depends on [Task 1]
- [Task 9] depends on [Task 2, Task 3, Task 4, Task 5, Task 8]
- [Task 10] depends on [Task 6, Task 7, Task 9]
