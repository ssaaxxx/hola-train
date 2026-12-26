using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Rendering.SceneGraph;
using Avalonia.Skia;
using SkiaSharp;

namespace Hola.Train;

// A city has three bits for its skyline and one for the landmark. Each of
// the sixteen slots has two bits for load, independent of the car model.
internal readonly record struct SceneDetails(ulong Towns, uint Loads, int Origin)
{
    public static SceneDetails Capture(TrainGame game)
    {
        ulong towns = 0;
        foreach (var city in TrainGame.Cities)
        {
            int level = game.CityLevel(city.Id);
            if (game.Landmarks.Contains(city.Id)) level |= 8;
            towns |= (ulong)level << ((city.Id - 'A') * 4);
        }

        Span<double> used = stackalloc double[game.Cars.Count];
        used.Clear();
        foreach (var batch in game.Manifest)
            used[batch.CarIndex] += batch.People + batch.Tons;
        uint loads = 0;
        for (int i = 0; i < used.Length; i++)
        {
            if (used[i] <= 0) continue;
            int car = game.Cars[i];
            int capacity = game.CarSeats(car) + game.CarTons(car);
            uint fill = used[i] < capacity / 3d ? 1u : used[i] < capacity * .8 ? 2u : 3u;
            loads |= fill << (i * 2);
        }
        return new(towns, loads, game.Station - 'A');
    }

    public int Load(int carIndex) => (int)(Loads >> (carIndex * 2) & 3);
    public CityView City(int city)
    {
        int state = (int)(Towns >> (city * 4) & 15);
        return new(Math.Max(1, state & 7), (state & 8) != 0);
    }
}

internal readonly record struct CityView(int Level, bool Built);

internal sealed record SceneFrame(double Time, double Distance, float Motion, int City, int Stage,
                                   int[] Cars, bool Night, double StationOffset, int Destination, float Camera, float Footer,
                                   SceneDetails World = default);

// Layout, the simulation and presentation can all run at different rates.
// Only immutable snapshots cross the compositor boundary.
internal sealed class Scenery : Control, IDisposable
{
    private readonly TrainScene scene = new();
    private SceneFrame? frame;
    private bool disposed;
    public void Update(SceneFrame value)
    {
        frame = value;
        InvalidateVisual();
    }

    public override void Render(DrawingContext context)
    {
        if (frame is not null)
            context.Custom(new Draw(new Rect(Bounds.Size), frame, this, null));
    }

    public void Dispose()
    {
        lock (scene)
        {
            disposed = true;
            scene.Dispose();
        }
    }

    internal sealed class Draw(Rect bounds, SceneFrame? frame, Scenery? live, int? car, int stage = 0) : ICustomDrawOperation
    {
        public Rect Bounds => bounds;
        public void Dispose() { }
        public bool Equals(ICustomDrawOperation? other) => false;
        public bool HitTest(Point p) => live is not null && bounds.Contains(p);
        public void Render(ImmediateDrawingContext context)
        {
            var feature = context.TryGetFeature(typeof(ISkiaSharpApiLeaseFeature)) as ISkiaSharpApiLeaseFeature;
            if (feature is null || bounds.Width <= 0 || bounds.Height <= 0) return;
            using var lease = feature.Lease();
            var canvas = lease.SkCanvas;
            using var save = new SKAutoCanvasRestore(canvas, true);
            float w = (float)bounds.Width, h = (float)bounds.Height;
            canvas.ClipRect(new SKRect(0, 0, w, h));
            if (car is int id) TrainScene.DrawVehicle(canvas, w, h, id, stage);
            else if (frame is not null && live is not null)
            {
                lock (live.scene)
                {
                    if (!live.disposed)
                        live.scene.Draw(canvas, w, h, frame.Time, frame.Distance, frame.Motion, frame.City,
                            frame.Stage, frame.Cars, frame.Night, frame.StationOffset, frame.Destination, frame.Camera,
                            frame.Footer, frame.World);
                }
            }
        }
    }
}

internal sealed class Vehicle : Control
{
    private readonly int type, stage;
    public Vehicle(int type, int stage = 0, int width = 84)
    {
        this.type = type;
        this.stage = stage;
        Width = width;
        Height = width * .54;
        IsHitTestVisible = false;
    }
    public override void Render(DrawingContext context) =>
        context.Custom(new Scenery.Draw(new Rect(Bounds.Size), null, null, type, stage));
}
