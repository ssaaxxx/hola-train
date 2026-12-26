using Avalonia.Controls;

namespace Hola.Train;

internal partial class TrainWindow
{
    private TrainGoal[] milestones = [];
    private int CompletedGoals => milestones.Count(g => g.Completed);

    private void Achievements()
    {
        var completed = CompletedGoals;
        var badges = Col(10);
        foreach (var pair in milestones.Chunk(2))
            badges.Children.Add(Side("*,*", 10, Badge(pair[0]), Badge(pair[1])));
        var progress = FrameBox(Side("Auto,*,Auto", 16,
            Text(completed == milestones.Length ? "全部达成" : "已达成", 15, Cream, true),
            Col(0, Bar((double)completed / milestones.Length, "#F5B432", 12)),
            Text($"{completed} / {milestones.Length}", 17, Gold, true)), "sign", 12);
        var footer = Side("*,Auto", 8, Text(AchievementNote, 13, "Muted"),
            Link("返回运营记录", Journal, "action"));
        ShowDialogCard("列车成就", badges, footer, icon: "medal", width: 640,
            subheader: progress, focus: "返回运营记录", back: Journal);
    }

    private static Control Badge(TrainGoal goal)
    {
        var art = new Pixel(goal.Icon, 42) { Opacity = goal.Completed ? 1 : .67 };
        var title = Text(goal.Title, 16, "Ink", true);
        var description = Text(goal.GoalText, 13, "Muted");
        var status = goal.Target == 1 ? "未达成" : $"{Num(goal.Progress)} / {Num(goal.Target)}";
        var content = goal.Completed
            ? Side("Auto,*,Auto", 10, art, Col(5, title, description), new Pixel("medal", 32))
            : Side("Auto,*", 10, art, Col(4, Side("*,Auto", 5, title, Text(status, 13, "Muted")),
                description, Bar((double)(goal.Progress / goal.Target))));
        var badge = Box(content, goal.Completed ? "Wash" : "Page", 12, 5);
        badge.MinHeight = 78;
        Avalonia.Automation.AutomationProperties.SetName(badge, $"{goal.Title}  {goal.GoalText}  {(goal.Completed ? "已达成" : status)}");
        return badge;
    }
}
