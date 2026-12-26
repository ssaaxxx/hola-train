using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace Hola.Train;

// Owned by the audio thread. WinMM signals an event and never calls managed code.
internal sealed class WaveOutput : IDisposable
{
    // 76 ms in total. Three blocks underrun on devices that batch completions.
    private const int Rate = RailMixer.Rate, Blocks = 5, Samples = 672;
    private const uint Mapper = uint.MaxValue, CallbackEvent = 0x50000, InQueue = 0x10;
    private static readonly int HeaderSize = Marshal.SizeOf<Header>();
    private readonly AutoResetEvent completed = new(false);
    private readonly WaitHandle[] wake = new WaitHandle[2];
    // The driver keeps pointers to both arrays between calls, until waveOutReset.
    private readonly Header[] headers = GC.AllocateArray<Header>(Blocks, pinned: true);
    private readonly short[] samples = GC.AllocateArray<short>(Samples * Blocks, pinned: true);
    private nint device;
    private int prepared, next;
    private long lastWrite;

    private WaveOutput() => wake[0] = completed;

    public static WaveOutput? TryOpen()
    {
        var output = new WaveOutput();
        try
        {
            if (output.Open()) return output;
        }
        catch (Exception e) when (e is DllNotFoundException or EntryPointNotFoundException) { }
        output.Dispose();
        return null;
    }

    private bool Open()
    {
        var pcm = new Format { Tag = 1, Channels = 1, SampleRate = Rate, BytesPerSecond = Rate * 2, Alignment = 2, Bits = 16 };
        if (waveOutOpen(out var handle, Mapper, ref pcm, completed.SafeWaitHandle, 0, CallbackEvent) != 0)
            return false;
        device = handle;
        for (; prepared < Blocks; prepared++)
        {
            ref var header = ref headers[prepared];
            header.Data = Marshal.UnsafeAddrOfPinnedArrayElement(samples, prepared * Samples);
            header.Length = Samples * sizeof(short);
            if (waveOutPrepareHeader(device, ref header, HeaderSize) != 0) return false;
        }
        return true;
    }

    public bool Pump(Action<Memory<short>> fill, WaitHandle changed)
    {
        if (device == 0) return false;
        // One notification can cover several completed buffers. Requeue in playback order.
        for (int i = 0; i < Blocks; i++)
        {
            ref var header = ref headers[next];
            if ((Volatile.Read(ref header.Flags) & InQueue) != 0) break;
            fill(samples.AsMemory(next * Samples, Samples));
            if (waveOutWrite(device, ref header, HeaderSize) != 0) return false;
            next = (next + 1) % Blocks;
            lastWrite = Environment.TickCount64;
        }
        wake[1] = changed;
        // Frequent UI updates must not mask a stalled or disconnected device.
        long remaining = 1000 - (Environment.TickCount64 - lastWrite);
        return remaining > 0 && WaitHandle.WaitAny(wake, (int)remaining) != WaitHandle.WaitTimeout;
    }

    public void Dispose()
    {
        if (device != 0)
        {
            waveOutReset(device);
            for (int i = 0; i < prepared; i++)
                waveOutUnprepareHeader(device, ref headers[i], HeaderSize);
            waveOutClose(device);
            device = 0;
        }
        completed.Dispose();
        GC.KeepAlive(samples);
        GC.KeepAlive(headers);
    }

    [StructLayout(LayoutKind.Sequential, Pack = 2)]
    private struct Format
    {
        public ushort Tag, Channels;
        public uint SampleRate, BytesPerSecond;
        public ushort Alignment, Bits, Extra;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Header
    {
        public nint Data;
        public uint Length, Recorded;
        public nuint User;
        public uint Flags, Loops;
        public nint Next, Reserved;
    }

    [DllImport("winmm.dll")] private static extern int waveOutOpen(out nint device, uint id,
        ref Format format, SafeWaitHandle callback, nint instance, uint flags);
    [DllImport("winmm.dll")] private static extern int waveOutPrepareHeader(nint device, ref Header header, int size);
    [DllImport("winmm.dll")] private static extern int waveOutWrite(nint device, ref Header header, int size);
    [DllImport("winmm.dll")] private static extern int waveOutReset(nint device);
    [DllImport("winmm.dll")] private static extern int waveOutUnprepareHeader(nint device, ref Header header, int size);
    [DllImport("winmm.dll")] private static extern int waveOutClose(nint device);
}
