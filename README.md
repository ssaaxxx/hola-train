# Hola Train · 果果号

从果果镇发车，把旅客和货物送到山林、麦田与海港。你来决定列车的编组、下一站停在哪里，以及是先跑短途，还是留出座位接一批远客。

![果果号从果果镇出发，前往松林镇](docs/first-trip.png)

## 跑第一趟车

准备好 Windows x64 和 .NET 11 SDK，在仓库根目录运行以下命令。首次构建需要还原 Avalonia 依赖。

```powershell
dotnet run
```

游戏窗口和本机开发服会一起启动。点右下角「发车」，列车装好客货后就会出站。点「订单」查看每站待收的金币与科技点。想试自己的装车方案，选「手动调度」。按 F1 打开列车长手册，按 M 静音。

## 你想给果果号加点什么

| 想做的事 | 对应源码 |
| --- | --- |
| 画一列新车、给沿线增加风景 | [车辆](Client/Art/RollingStock.cs) · [场景和动画](Client/Art/TrainScene.cs) |
| 改进车票、地图或手动调度 | [车票](Client/Dashboard.cs) · [地图](Client/RailMap.cs) · [配载](Client/DispatchBoard.cs) |
| 调整车轮声和列车电台 | [音效](Client/Audio/RailEffects.cs) · [电台](Client/Audio/RailPlaylist.cs) |
| 试验新线路、需求与收益 | [线路](Engine/Routing.cs) · [装载与定价](Engine/Loading.cs) · [车型和科技](Engine/Catalog.cs) |
| 研究断线重连与重复指令 | [指令](Protocol/TrainProtocol.cs) · [客户端同步](Client/GameSession.cs) · [服务端结算](Server/TrainSettlement.cs) |

从[三道共创题](IDEAS.md)或[一车订单，两种走法](examples/Dispatch/README.md)开始。也欢迎用[玩法提案](.github/ISSUE_TEMPLATE/idea.md)描述一个你希望玩家能做的选择。正式版可以直接采用这里的界面、引擎、协议和结算源码。详见[贡献指南](CONTRIBUTING.md)。

## 开发服与存档

启动时客户端会拉起独立的[开发服进程](Development/DevelopmentServer.cs)。两者通过本机管道传递指令和回执，无需账号、端口或额外数据库。服务端按自己的时间推进列车、核对版本与操作编号，在写入成功后返回结果。退出游戏时开发服随之关闭。

数据在游戏可执行文件旁的 `Saves/` 中，与当前终端目录无关。使用 `dotnet run` 时通常在 `bin/Debug/net11.0-windows/Saves/`。更换构建配置、清理构建产物或迁移电脑前，请先退出游戏并备份整个目录。

- `train.json` 保存列车进度和回执，`settings.json` 保存外观、音量和待确认操作。上一次有效写入保留为 `.bak`。
- 同一个目录只允许一局游戏写入。遇到权限问题，请将整个应用文件夹放在可写位置。
- 开发服只用于本机试玩。正式账号、线上存档、排行榜、社交分享和自动更新由官方平台提供。开发服进度与线上进度相互独立。

## 检查改动

在仓库根目录执行。窗口检查使用临时目录和静音输出，约需一分钟。

```powershell
dotnet run --project Checks
dotnet run --project DesktopChecks
dotnet run --project examples/Dispatch
```

[MIT License](LICENSE) · Copyright (c) 2026 Hola Train contributors
