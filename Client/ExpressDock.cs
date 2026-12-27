using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Layout;

namespace Hola.Train;

internal partial class TrainWindow
{
    private Button? expressButton;
    private ExpressSign? expressSign;

    private readonly record struct ExpressStatus(int Engine, int Percent, int Guests, bool CanLoad)
    {
        public int Page => Guests > 0 ? 1 : Engine >= 0 ? 2 : 0;
    }

    private ExpressStatus ExpressNow()
    {
        var now = StationTime;
        TrainVisit? trip = null;
        int guests = 0;
        bool canLoad = false;
        if (office != null)
        {
            foreach (var visit in office.Visits)
            {
                if (!visit.Inbound && !visit.Paid) trip = visit;
                if (!office.Open || !visit.Inbound || visit.Peer == null || now < visit.Arrives || now >= visit.Leaves)
                    continue;
                guests++;
                canLoad |= !visit.Special;
            }
        }
        int percent = trip == null ? 0 : (int)Math.Clamp(
            100 * (now - trip.Departed).TotalSeconds / (trip.Returns - trip.Departed).TotalSeconds, 0, 100);
        return new(trip?.Engine ?? -1, percent, guests, canLoad);
    }

    private void UpdateExpressSign()
    {
        if (expressButton != null && expressSign != null)
            expressSign.Update(ExpressNow(), expressButton);
    }

    private void OpenExpress() => OpenOffice();

    // Only the artwork changes. The button, keyboard focus and ticket stay in place.
    private sealed class ExpressSign : Grid
    {
        private ExpressStatus? displayed;

        public ExpressSign(int size)
        {
            Width = Height = size;
            IsHitTestVisible = false;
        }

        public void Update(ExpressStatus status, Button button)
        {
            if (displayed == status) return;
            displayed = status;
            Children.Clear();
            bool compact = Width < 70;
            bool running = status.Engine >= 0;
            var progress = $"进度 {status.Percent}%";
            var notice = status.CanLoad ? "可装特产" : $"来访 {status.Guests}";
            string hint = status.Guests > 0 ? $"有 {status.Guests} 趟好友专列停靠" +
                (status.CanLoad ? "，可装上返程特产" : "") : running ? "查看行程" : "查看好友车站";
            AutomationProperties.SetHelpText(button, running ? $"{hint}，我的专列{progress}" : hint);

            bool arrival = status.Guests > 0;
            if (running)
            {
                var train = new Vehicle(-1, status.Engine, (int)Width)
                {
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(0, compact ? 0 : 11, 0, 0)
                };
                Children.Add(train);
                var bar = Bar(status.Percent / 100d, "#FFCC46", compact ? 7 : 10);
                bar.VerticalAlignment = VerticalAlignment.Bottom;
                bar.Margin = new Thickness(4, 0, 4, compact ? 2 : 6);
                Children.Add(bar);
            }
            else Children.Add(new LandmarkIcon(LandmarkIcon.Friends, (int)Width - (arrival && !compact ? 17 : 0))
            {
                HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Bottom
            });
            if (arrival || running && !compact)
            {
                var label = Text(arrival ? compact ? "!" : notice : progress, compact ? 14 : 12,
                    arrival ? Deep : Gold, true);
                label.HorizontalAlignment = HorizontalAlignment.Center;
                var badge = FrameBox(label, arrival ? "coin" : "well");
                badge.Padding = new Thickness(5, 3, 5, 5);
                badge.HorizontalAlignment = compact ? HorizontalAlignment.Right : HorizontalAlignment.Center;
                badge.VerticalAlignment = VerticalAlignment.Top;
                if (compact) badge.Width = 22;
                else badge.Classes.Add("dock-status");
                Children.Add(badge);
            }
        }
    }
}
