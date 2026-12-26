# 三道共创题

先在仓库根目录运行游戏，再用 `dotnet run --project examples/Dispatch` 复现实例。参看[调度示例](examples/Dispatch/README.md)。下面给的是起点，欢迎带来完全不同的玩法。只想讨论也可以直接使用[玩法创意模板](.github/ISSUE_TEMPLATE/idea.md)。

## 01 · 到站以后还剩什么

列车先停麦田村，玩家看到收入到账，还想知道去松林镇的乘客有没有下错车。

先在游戏中点「订单」查看在途明细，再试着在 [examples/Dispatch/Program.cs](examples/Dispatch/Program.cs) 的每次 `Advance` 后，加一行“仍在车上”。按目的地归类，区分人数、吨数和待收金币。当所有订单送完时，给出明确的空车提示。

用默认订单核对。先到麦田村，车上应剩去松林镇的 10 人，待收 38 金币。先到松林镇，车上应剩去麦田村的 5 人和 11 吨货，待收 64.5 金币。最后一站都应清空。统计金额可复用 [Shipment.TotalFare](Engine/Contracts.cs)。

## 02 · 下一站去哪儿

如果只能选一个下一站，你更在意尽快交付、尽早收款，还是腾出足够的座位接下一批人？

从 [DirectStops](Engine/Routing.cs) 获取直达站，对同一批订单调用 [PreviewDispatch](Engine/Dispatch.cs)，比较 `Seconds`、`FirstFare` 和预期卸下的客货。给出建议及理由，保留玩家的选择。

试着把松林镇的乘客从 10 人增到 20 人。哪一站更快，哪一站收款更多？请展示一个两种目标给出不同答案的例子，并按[调度检查](Checks/DispatchAudit.cs)验证预览前后库存、余额和路线没有改变。

## 03 · 返程到底值不值

默认示例只比较送完当前订单的代价。若下一趟必须从松林镇接人，原来用时较短的路线还能占优吗？

从 [RunTrip](examples/Dispatch/Program.cs) 开始，在两种停站顺序的最后都加上“回到松林镇”的要求。若列车已经在那里，就不再走一段。否则在完成所有交付后空车接驳。分别记录送完订单和抵达共同终点的里程、用时、金币。

可以再把共同终点换成麦田村。检查接驳没有重复结算旧订单，并说明什么时候仅看前两段会做出错误判断。相关规则见[到站结算](Engine/Operation.cs)和[线路检查](Checks/RouteAudit.cs)。

---

提交时附上能复现结果的步骤，说明你希望玩家多一个什么选择。详见[参与共创](CONTRIBUTING.md)。
