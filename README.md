# Hola Train · 果果号

从果果镇发车，把旅客和货物送到山林、麦田与海港。你来决定列车的编组、下一站停在哪里，以及是先跑短途，还是留出座位接一批远客。

![果果号从果果镇出发，前往松林镇](docs/first-trip.png)

## 跑第一趟车

准备好 Windows x64 和 .NET 11 SDK，在仓库根目录运行以下命令。首次构建需要还原 Avalonia 依赖。

```powershell
dotnet run
```

游戏窗口和本机开发服会一起启动。点右下角「发车」，列车装好客货后就会出站。点「订单」查看每站待收的金币与科技点。想试自己的装车方案，选「手动调度」。按 F1 打开列车长手册，按 M 静音。

## 算算多停一站值不值

从果果镇出发，打开「路线图」里的「规划路线」，先选松林镇。把鼠标停在麦田村的站牌上，看看加站后麦田村能收多少金币、整条线路要跑多久、收入会增加还是减少。点站牌才会加站。

站牌上的金币按旅客下车、货物送达的车站计算。同一站停靠多次，地图显示合计，点「预览行程」可逐次核对。长线路可点「展开站序」查看全部停靠。

单程显示全程收入，循环显示首圈收入，并用第 2、3 圈估算后续每小时收入。途中改线从下一站算起，一次性接驳和要先送完的订单只计入首次行程。

## 和好友互开专列

在主界面点「好友专列」或按 Ctrl+5。车站默认关闭。本机开发服提供三位模拟好友，不需要登录。首次开放车站后，可以这样试玩。

1. 打开「来访」，给小满的列车装上返程特产。接待费到站时已计入本机余额。
2. 点「回访」，查看两站的路线、编组、自己的运费和对方的接待费。确认后发出专列，原来的日常列车照常运行。
3. 在「行程」查看完整编组、客货数量、预计运费和四个时刻。发车、到达、离站和返回都按本机时间显示，跨日标明「次日」。

去程 90 分钟、停靠 30 分钟、返程 60 分钟。显示正在玩的模拟好友会在专列到站时装上特产，返程多收 10% 运费。关闭车站后仍按原报价结算。

想马上核对收入，可以运行 `dotnet run --project Checks`。测试用独立存档推进时间，覆盖重启、重复发车和写盘失败后的重试。

## 你想给果果号加点什么

| 想做的事 | 对应源码 |
| --- | --- |
| 画一列新车、给沿线增加风景 | [车辆](Client/Art/RollingStock.cs) · [场景和动画](Client/Art/TrainScene.cs) |
| 改进车票、地图或手动调度 | [车票](Client/Dashboard.cs) · [地图](Client/RailMap.cs) · [配载](Client/DispatchBoard.cs) |
| 改进好友专列或接待玩法 | [车站](Client/ExpressOffice.cs) · [往返与收益](Engine/Express.cs) · [模拟好友](Development/DevelopmentStation.cs) |
| 调整车轮声和列车电台 | [音效](Client/Audio/RailEffects.cs) · [电台](Client/Audio/RailPlaylist.cs) |
| 试验新线路、需求与收益 | [线路预估](Engine/Routing.cs) · [到站收入](Engine/Operation.cs) · [行程预览](Client/Routes.cs) · [装载与定价](Engine/Loading.cs) · [车型和科技](Engine/Catalog.cs) |
| 研究断线重连与重复指令 | [指令](Protocol/TrainProtocol.cs) · [客户端同步](Client/GameSession.cs) · [服务端结算](Server/TrainSettlement.cs) |

从[三道共创题](IDEAS.md)或[一车订单，两种走法](examples/Dispatch/README.md)开始。也欢迎用[玩法提案](.github/ISSUE_TEMPLATE/idea.md)描述一个你希望玩家能做的选择。正式版可以直接采用这里的界面、引擎、协议和结算源码。详见[贡献指南](CONTRIBUTING.md)。

## 开发服与存档

启动时客户端会拉起独立的[开发服进程](Development/DevelopmentServer.cs)。两者通过本机管道传递指令和回执，无需账号、端口或额外数据库。服务端按自己的时间推进列车、核对版本与操作编号，在写入成功后返回结果。退出游戏时开发服随之关闭。

数据在游戏可执行文件旁的 `Saves/` 中，与当前终端目录无关。使用 `dotnet run` 时通常在 `bin/Debug/net11.0-windows/Saves/`。更换构建配置、清理构建产物或迁移电脑前，请先退出游戏并备份整个目录。

- `train.json` 保存列车进度和回执，`settings.json` 保存外观、音量和待确认操作。上一次有效写入保留为 `.bak`。
- 旧开发服存档可直接打开。首次同意开放车站后，`train.json` 升级到格式 2，保存已锁定的车票、来访和收款状态。旧版开发服无法读取新格式。如需退回旧版，请先还原升级前备份的整个 `Saves/`。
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
