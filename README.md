# Tetris (.NET 10 / WPF)

C# 大作业：俄罗斯方块（基于 .NET 10 LTS + WPF）。

## 运行环境要求
- 操作系统：Windows 10 / 11
- SDK：.NET 10 SDK (`10.0.x` LTS)

## 构建与运行

```bash
# 构建整个解决方案
dotnet build Tetris.slnx

# 运行单元测试
dotnet test Tetris.slnx

# 启动 WPF 客户端
dotnet run --project src/Tetris.App
```

## 操作说明
- `← / A`：左移
- `→ / D`：右移
- `↓ / S`：软降
- `↑ / W`：顺时针旋转
- `Space`：硬降（一键到底）
- `P`：暂停 / 继续
- `R`：重新开始
