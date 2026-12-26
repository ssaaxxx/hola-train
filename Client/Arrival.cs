using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace Hola.Train;

internal partial class TrainWindow
{
    private void Arrival(decimal coins, decimal science, int newStamps)
    {
        if (coins == 0 && science == 0 && newStamps == 0 || View.Content is not Grid landscape)
        {
            Notify("已到达" + Station(Game.Station));
            return;
        }
        var amounts = Row(14, Text(Station(Game.Station) + "到站", 16, Cream, true));
        if (coins > 0) amounts.Children.Add(Row(5, new Pixel("coin", 25), Text("+" + Num(coins), 17, Gold, true)));
        if (science > 0) amounts.Children.Add(Row(5, new Pixel("science", 25), Text($"+{science:0.####}", 17, "#99E3FF", true)));
        var receipt = Game.LastDelivery;
        var breakdown = receipt.Points == science && receipt.Coins == coins ? receipt.Breakdown : "";
        var detail = Col(5, amounts);
        if (breakdown != "") detail.Children.Add(Text(breakdown, 13, Soft));
        Control? stamp = null;
        if (newStamps != 0)
        {
            stamp = Row(6, new Pixel("stamp", 22), Text("新印章", 13, Soft),
                Text(TrainGame.StampNames(newStamps), 15, Gold, true));
            detail.Children.Add(stamp);
        }
        var loot = FrameBox(Row(13, new Postcard(Game.Station, 72), detail), "sign", 12);
        loot.Name = "ArrivalReceipt";
        loot.IsHitTestVisible = false;
        loot.HorizontalAlignment = HorizontalAlignment.Center;
        loot.VerticalAlignment = VerticalAlignment.Bottom;
        loot.Margin = new Thickness(0, 0, 0, 184);
        landscape.Children.Add(loot);
        if (Profile.ReducedMotion)
        {
            Avalonia.Threading.DispatcherTimer.RunOnce(() => landscape.Children.Remove(loot), TimeSpan.FromSeconds(2.35));
            return;
        }
        var slide = new TranslateTransform();
        loot.RenderTransform = slide;
        var press = new TranslateTransform();
        if (stamp != null)
        {
            stamp.Opacity = 0;
            stamp.RenderTransform = press;
        }
        double start = watch.Elapsed.TotalSeconds;
        loot.Opacity = 0;
        RequestAnimationFrame(Rise);
        void Rise(TimeSpan _)
        {
            if (closed || away || View.Content != landscape) return;
            double t = (watch.Elapsed.TotalSeconds - start) / 2.35;
            if (t >= 1 || Profile.ReducedMotion)
            {
                landscape.Children.Remove(loot);
                return;
            }
            // The receipt settles first. The new stamp lands in its reserved row.
            slide.Y = Math.Round(18 * Math.Pow(Math.Max(0, 1 - 9 * t), 3) - 8 * Math.Max(0, 6 * t - 5));
            loot.Opacity = Math.Min(1, Math.Min(24 * t, (1 - t) * 6));
            if (stamp != null && stamp.Opacity < 1)
            {
                var progress = Math.Clamp((t - .09) * 15, 0, 1);
                press.Y = Math.Round(-8 * (1 - progress) * (1 - progress));
                stamp.Opacity = progress;
            }
            RequestAnimationFrame(Rise);
        }
    }

    private sealed class TrackMeter : Decorator
    {
        private readonly TrainWindow window;
        private readonly MiniTrain train;
        private readonly TranslateTransform shift = new();
        private static readonly IBrush Sleeper = Brush.Parse("#7F4D34"), Rail = Brush.Parse("#443338"),
            Lit = Brush.Parse("#EBB544");
        private double value, litWidth;

        public TrackMeter(TrainWindow window)
        {
            this.window = window;
            Height = 29;
            Child = train = new MiniTrain(window.Game.EngineStage, window.cars, window.world) { RenderTransform = shift };
        }

        protected override Size ArrangeOverride(Size finalSize)
        {
            // Leave room for the progress marker to move even with all 16 cars.
            var size = train.Fit(Math.Floor(finalSize.Width * .58), 21);
            train.Arrange(new Rect(0, 23 - size.Height, size.Width, size.Height));
            // Bounds still describes the previous frame until ArrangeOverride returns.
            PositionTrain(finalSize.Width);
            return finalSize;
        }

        public void Update(double progress)
        {
            value = Math.Clamp(progress, 0, 1);
            PositionTrain(Bounds.Width);
        }

        private void PositionTrain(double width)
        {
            // Snap the moving sprite in device pixels, including the large-window game zoom.
            // The lit rail travels farther than the train and can advance independently.
            double scale = window.RenderScaling * (window.Board.LayoutTransform is ScaleTransform zoom ? zoom.ScaleX : 1);
            double x = Math.Round(value * Math.Max(0, width - train.Bounds.Width) * scale) / scale;
            if (shift.X != x) shift.X = x;
            double lit = Math.Round(width * value * scale) / scale;
            if (litWidth == lit) return;
            litWidth = lit;
            InvalidateVisual();
        }

        public override void Render(DrawingContext context)
        {
            double width = Bounds.Width;
            for (int x = 2; x < width - 4; x += 10)
                context.FillRectangle(Sleeper, new Rect(x, 24, 5, 5));
            context.FillRectangle(Rail, new Rect(0, 23, width, 3));
            context.FillRectangle(Lit, new Rect(0, 23, litWidth, 2));
        }
    }
}
