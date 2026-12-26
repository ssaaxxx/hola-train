using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Styling;

namespace Hola.Train;

// The draft can start at a future stop. Only the live leg moves this marker.
internal sealed class MapTrain : Control
{
    private static readonly IBrush Rim = Brush.Parse("#35251F");
    private static readonly IBrush Brass = Brush.Parse("#FFBA3C");
    private static readonly IBrush Light = Brush.Parse("#FFF2B3");
    internal char From { get; private set; }
    internal char To { get; private set; }
    internal int Stage { get; private set; }
    internal double Progress { get; private set; }
    private bool moving;
    private Point start, end;
    private double inset;
    private Matrix pointer;
    internal Point MarkerPosition { get; private set; }

    internal Point TrackPosition => start + (end - start) * Progress;

    internal MapTrain(TrainGame game)
    {
        IsHitTestVisible = false;
        RenderOptions.SetBitmapInterpolationMode(this, BitmapInterpolationMode.MediumQuality);
        ActualThemeVariantChanged += (_, _) => InvalidateVisual();
        SizeChanged += (_, _) => Position();
        Update(game, 0);
    }

    internal void Update(TrainGame game, double elapsed)
    {
        double fraction = game.Moving && game.Duration > 0
            ? Math.Clamp(game.Progress + elapsed / game.Duration, 0, 1) : 0;
        if (From != game.Station || To != game.Next || Stage != game.EngineStage || moving != game.Moving)
        {
            From = game.Station;
            To = game.Next;
            Stage = game.EngineStage;
            moving = game.Moving;
            Progress = fraction;
            Position();
        }
        else if (Progress != fraction)
        {
            Progress = fraction;
            Move();
        }
    }

    private void Position()
    {
        start = Tracks.Center(From - 'A', Bounds.Size);
        end = Tracks.Center(To - 'A', Bounds.Size);
        var leg = end - start;
        // The edges of a sign are 33 and 34 units from its centre. Leave room
        // for the engine and arrow on either side of the visible stretch.
        inset = Math.Min(.4, Math.Min(67 / Math.Abs(leg.X), 55 / Math.Abs(leg.Y)));
        // A stepped arrow sits on the leading edge nearest the track. Its
        // offset also shows the horizontal direction on diagonal lines.
        if (!moving || leg.X == 0 && leg.Y == 0)
            pointer = Matrix.CreateRotation(Math.PI / 2) * Matrix.CreateTranslation(0, 12);
        else if (Math.Abs(leg.Y) * 2 < Math.Abs(leg.X))
            pointer = Matrix.CreateScale(Math.Sign(leg.X), 1) * Matrix.CreateTranslation(Math.Sign(leg.X) * 26, 0);
        else
        {
            var x = Math.Round(Math.Clamp(13 * leg.X / Math.Abs(leg.Y), -14, 14));
            pointer = Matrix.CreateRotation(Math.Sign(leg.Y) * Math.PI / 2) *
                Matrix.CreateTranslation(x, 12 * Math.Sign(leg.Y));
        }
        Move();
        InvalidateVisual();
    }

    private void Move()
    {
        var p = moving ? TrackPosition + (end - start) * (inset * (1 - 2 * Progress))
                       : TrackPosition - new Vector(0, 53);
        var next = new Point(Math.Round(p.X * 4) / 4, Math.Round(p.Y * 4) / 4);
        if (next == MarkerPosition) return;
        MarkerPosition = next;
        InvalidateVisual();
    }

    public override void Render(DrawingContext context)
    {
        if (Bounds.Width <= 0 || Bounds.Height <= 0) return;
        var leg = end - start;
        using var origin = context.PushTransform(Matrix.CreateTranslation(MarkerPosition.X, MarkerPosition.Y));
        using (context.PushTransform(pointer))
        {
            for (int i = 0; i < 5; i++)
                context.FillRectangle(Rim, new Rect(i * 2 - 1, i * 2 - 10, 2, 20 - i * 4));
        }
        context.FillRectangle(Rim, new Rect(-24, -13, 48, 26));
        context.FillRectangle(Rim, new Rect(-27, -10, 54, 20));
        context.FillRectangle(Brass, new Rect(-23, -11, 46, 22));
        context.FillRectangle(Brass, new Rect(-25, -9, 50, 18));
        context.FillRectangle(Light, new Rect(-22, -11, 44, 2));
        using (context.PushTransform(pointer))
        {
            for (int i = 0; i < 4; i++)
                context.FillRectangle(Brass, new Rect(i * 2 - 2, i * 2 - 7, 2, 14 - i * 4));
        }
        using var direction = context.PushTransform(Matrix.CreateScale(leg.X < 0 ? -1 : 1, 1));
        var image = MiniTrain.Sprite(-1, Stage, ActualThemeVariant == ThemeVariant.Dark, 0);
        context.DrawImage(image, new Rect(-22, -10, 44, 19));
    }
}
