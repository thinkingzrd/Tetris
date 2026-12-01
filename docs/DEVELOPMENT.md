# 俄罗斯方块（Tetris）开发文档



---

## 1. 技术栈与运行环境

| 类别 | 选型 | 说明 |
| :--- | :--- | :--- |
| **语言与运行时** | C# / .NET 10 (LTS) | 本机已安装 `10.0.401`，目标框架 `net10.0-windows`（UI）与 `net10.0`（Core/Tests） |
| **UI 框架** | WPF (Windows Presentation Foundation) | 仅面向 Windows；使用 `Viewbox` 自适应窗口缩放 |
| **单元测试** | xUnit (`dotnet new xunit`) | 覆盖碰撞、旋转、消行、计分、状态深拷贝、录制回放等 |
| **基础持久化（必选）** | 本地 XML (`System.Xml.Serialization`) | 保存历史最高分，严格满足课程需求与盲测异常处理 |
| **扩展 1：录制与回放** | JSON (`System.Text.Json`) | 记录随机种子 `Seed` 与 `(Tick, Command)` 序列，支持暂停与倍速 |
| **扩展 2：SQLite 数据层** | `Microsoft.Data.Sqlite` | 保存多条历史成绩与排行榜查询，异常时降级不崩溃 |
| **预留扩展接口** | `IGameEngine` / `GameState.Clone()` | 为后续可选的 **AI 自动玩家**、**双人同屏** 预留零侵入扩展点 |
| **发布方式** | `dotnet publish` | 最终提交自包含或框架依赖的 Windows 可执行产物 |

---

## 2. 文件夹与项目结构

```text
俄罗斯方块/
├── Tetris.sln                      # 解决方案文件
├── .gitignore
├── README.md                       # 环境要求、构建运行命令、操作说明
├── 课程要求.md                     # 课程原始需求与评分标准
├── docs/
│   └── DEVELOPMENT.md              # 本开发文档（持续更新）
├── src/
│   ├── Tetris.Core/                # 纯 C# 核心逻辑库（net10.0，零 UI 依赖）
│   │   ├── Models/                 # 棋盘、方块形状、GameState、ReplayData、ScoreRecord
│   │   ├── Engine/                 # GameEngine、IGameEngine、随机生成器（支持 Seed）
│   │   ├── Persistence/            # IHighScoreStore (XML)、IScoreRepository (SQLite)、IReplayStore
│   │   └── Interfaces/             # 预留扩展接口（如 IInputSource / IGameController）
│   └── Tetris.App/                 # WPF 桌面端（net10.0-windows）
│       ├── Views/                  # MainWindow、LeaderboardWindow、ReplayControl 等
│       ├── ViewModels/             # 状态绑定与输入调度（逻辑与渲染分离）
│       └── App.xaml(.cs)           # 启动入口与异常全局兜底
└── tests/
    └── Tetris.Tests/               # xUnit 单元测试（net10.0）
        ├── EngineTests.cs          # 碰撞、旋转、消行、计分、状态复制
        ├── ReplayTests.cs          # 同种子同操作序列回放一致性测试
        └── PersistenceTests.cs     # XML / SQLite 正常读写与损坏文件容错测试
```

---

## 3. 游戏规则约定（待用户确认细则）

### 3.1 课程硬性规则（已锁定，不可更改）
- **棋盘尺寸**：`12 列 × 16 行`（`Width = 12, Height = 16`）。
- **核心玩法**：方块自动下落、左右移动、旋转、消行、等级加速、暂停、游戏结束判定。
- **计分规则**：一次消除 `k` 行得分 `100 × k`（即 1 行=100，2 行=200，3 行=300，4 行=400）。
- **界面展示**：分数（**十六进制**显示，如 `0x0000` 或 `1F4`）、等级、已消行数、下一个方块预览。
- **基础持久化**：历史最高分保存至本地 **XML** 文件，重启自动读取显示。

### 3.2 已确认规则细则
1. **旋转规则**：采用带基础左右偏移 1 格的简易墙踢（Wall Kick）旋转，兼顾手感与边界容错。
2. **下落与锁定**：开启**硬降（`Space` 一键到底）**与**幽灵方块（落点半透明预览）**，硬降作为明确指令纳入录制/回放序列。
3. **等级加速公式**：每消除 **10 行**升 1 级；初始下落间隔 **800ms**，每升 1 级减少 **70ms**，最低 **100ms**。
4. **按键绑定**：
   - `← / A`：左移，`→ / D`：右移，`↓ / S`：软降，`↑ / W`：顺时针旋转
   - `Space`：硬降，`P`：暂停/继续，`R`：重新开始
5. **SQLite 与 XML 关系**：
   - 每次游戏结束写入 SQLite 历史成绩表；若超过历史最高分，同步更新 XML 最高分文件。
   - 若 XML 损坏但 SQLite 正常（或反之），互不阻塞，程序正常启动并给出非中断式提示或静默修复。

---

## 4. 架构与接口预留原则（为 AI / 双人同屏留口子）

1. **游戏状态完全独立**：`GameState` 不包含任何 WPF 类型，提供 `GameState Clone()` 深拷贝方法，未来 AI 可直接在拷贝状态上模拟落点。
2. **输入命令驱动（Command-Driven）**：核心引擎通过 `ApplyCommand(GameCommand cmd)` 和 `StepTick()` 推进，不直接读取键盘。
   - 玩家键盘 → 转换为 `GameCommand`
   - 录制回放 → 按 Tick 喂入录制的 `GameCommand`
   - 未来 AI → 决策后输出 `GameCommand`
   - 未来双人同屏 → UI 层实例化两个 `GameEngine` 即可，核心层零改动。
3. **确定性随机**：`GameEngine` 构造时接收 `int seed`，所有方块生成均基于该 `Random(seed)`，确保录制回放 100% 确定性复现。

---

## 5. 开发流程

> 课程要求：Git 提交不少于 **12 次**，分布在至少 **4 个不同日期**。

- **阶段 0（已完成）**：仓库初始化、`README.md`、`.gitignore` 与开发文档编写。
- **阶段 1：工程骨架搭建**
  - 创建 `Tetris.sln`、`Tetris.Core`、`Tetris.Tests`、`Tetris.App` 并配置项目引用与 NuGet 包。
- **阶段 2：核心引擎与单元测试**
  - 实现 12×16 棋盘、7 种方块、碰撞/旋转/消行/计分/等级/`Clone()` 与 xUnit 测试（目标 10+ 用例）。
- **阶段 3：WPF 基础界面与交互**
  - 完成棋盘渲染、预览区、十六进制分数、快捷键、连按/同时按键防抖、`Viewbox` 缩放。
- **阶段 4：持久化与异常盲测加固**
  - 实现 XML 最高分与 SQLite 排行榜，覆盖文件缺失、损坏、只读、占用等极端异常测试。
- **阶段 5：录制与回放功能**
  - 实现录像录制、JSON 存档/读档、回放控制（播放、暂停、0.5x/1x/2x/4x 倍速）。
- **阶段 6：可选预留实现 / 打包与交付**
  - 视时间决定是否实现 AI/双人；完成 `dotnet publish` 验证、演示视频（含异常演示）、研究报告（3000–5000 字）与《AI 使用声明》。
