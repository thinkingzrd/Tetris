# 俄罗斯方块（Tetris - .NET 10 / WPF）

C# 大作业：俄罗斯方块（基于 .NET 10 LTS + WPF，逻辑与渲染彻底分离）。

## 运行环境要求
- 操作系统：Windows 10 / 11
- 开发调试：.NET 10 SDK (`10.0.x` LTS)
- 直接运行：使用 `dotnet publish` 生成的 `Tetris.App.exe`（在 `publish/` 目录中）

## 构建、测试与运行

```bash
# 构建整个解决方案
dotnet build Tetris.slnx

# 运行单元测试（23 个 xUnit 测试）
dotnet test Tetris.slnx

# 命令行启动开发调试版
dotnet run --project src/Tetris.App

# 发布可双击启动的 .exe 产物（输出至 ./publish）
dotnet publish src/Tetris.App -c Release -r win-x64 --self-contained false -o ./publish
```

## 核心功能与扩展特性
- **经典玩法**：`12 × 16` 棋盘、7-Bag 随机出块、简易墙踢旋转、软降/硬降、幽灵预览、消行计分（`100 × k`）、每 10 行升 1 级加速、十六进制分数显示（附带十进制）。
- **双持久化与容错**：
  - 历史最高分保存至程序运行目录下的 `highscore.xml`（XML 格式）。
  - 历史对局排行榜保存至运行目录下的 `tetris_scores.db`（SQLite 数据库）。
  - 存档缺失、损坏、只读或被占用时自动安全降级，程序不会闪退。
- **录制与回放**：对局全程自动录制随机种子与操作序列，支持导出 JSON 录像（`replays/`）并支持暂停与 `0.5x / 1x / 2x / 4x` 倍速回放。

## 操作说明
- `← / A`：左移
- `→ / D`：右移
- `↓ / S`：下移（软降）
- `↑ / W`：顺时针旋转
- `空格 (Space)`：一键到底（硬降）
- `P`：暂停 / 继续
- `R`：重新开始
- `Enter`：准备界面开始游戏
