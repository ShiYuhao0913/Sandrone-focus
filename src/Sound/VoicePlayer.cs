using System.Buffers.Binary;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;

namespace Atelier;

/// <summary>Short local PCM clips. Control and dispose from the application UI thread.</summary>
public sealed class VoicePlayer : IDisposable
{
    private sealed class Playback
    {
        internal readonly long Requested = Environment.TickCount64;
        internal volatile bool Cancelled;
        internal volatile bool Started;
        internal volatile bool Finished;
        internal volatile bool Failed;
    }

    private readonly object endpointGate = new();
    private Playback? current;
    private bool disposed;

    public bool IsPlaying => current is { Finished: false };
    public bool Started => current is { Started:true };
    public bool Failed => current is { Failed: true };
    public static string[] Devices() => Outputs().Select(x => x.Label).ToArray();
    public static string DefaultDevice() => Outputs().Find(x => x.Default)?.Label ?? "";
    public static bool IsAvailable(string device) => !string.IsNullOrWhiteSpace(device)
        && Outputs().Count(x => x.Label == device) == 1;

    /// <summary>True when a valid request was accepted. Failed reports driver failures after acceptance.</summary>
    public bool Play(byte[] wav, string device, int volume)
    {
        if (disposed) return false;
        Stop();
        if (volume <= 0 || string.IsNullOrWhiteSpace(device) ||
            !ReadClip(wav, out var format, out var pcm)) return false;
        var matches = Outputs().Where(x => x.Label == device).ToArray();
        if (matches.Length != 1) return false;

        short[] samples = pcm.ToArray();
        // Scale our own PCM copy, leaving the WAV, endpoint and mixer untouched.
        if (volume < 100)
            for (int i = 0; i < samples.Length; i++)
                samples[i] = (short)(samples[i] * volume / 100);

        // Initializing an output can take hundreds of milliseconds. Never wait on
        // a driver in the dispatch loop. A superseded clip cannot start later.
        var request = new Playback();
        var thread = new Thread(() =>
        {
            try
            {
                lock (endpointGate)
                    if (!request.Cancelled) Render(request, matches[0].Id, format, samples);
            }
            catch (Exception)
            {
                // Map device invalidation and COM/driver failures to text-only.
                request.Failed = true;
            }
            finally { request.Finished = true; }
        }) { IsBackground = true, Name = "Atelier PCM" };
        thread.SetApartmentState(ApartmentState.STA);
        current = request;
        thread.Start();
        return true;
    }

    private static void Render(Playback request, string id, WaveFormat format, short[] samples)
    {
        // Pin to one endpoint, even if Windows changes the default during playback.
        // Never retry a failed output on the speakers.
        IMMDeviceEnumerator? enumerator = null;
        IMMDevice? endpoint = null;
        IAudioClient? client = null;
        IAudioRenderClient? render = null;
        bool started = false;
        try
        {
            enumerator = (IMMDeviceEnumerator)new DeviceEnumerator();
            enumerator.GetDevice(id, out endpoint);
            const int clsctxAll = 23;
            endpoint.Activate(typeof(IAudioClient).GUID, clsctxAll, 0, out client);
            const uint autoConvertPcm = 0x80000000, srcDefaultQuality = 0x08000000;
            client.Initialize(0, autoConvertPcm | srcDefaultQuality,
                TimeSpan.TicksPerMillisecond * 140, 0, ref format, 0);
            client.GetBufferSize(out int capacity);
            if (capacity <= 0) { request.Failed = true; return; }
            client.GetService(typeof(IAudioRenderClient).GUID, out render);
            int channels = format.Channels, position = 0;
            long deadline = request.Requested + 4000;
            while (!request.Cancelled)
            {
                // Drop stale messages if a device stalled during startup or playback.
                if (Environment.TickCount64 > deadline) { request.Failed = true; break; }
                client.GetCurrentPadding(out int pending);
                if (position == samples.Length && pending == 0) break;
                int frames = Math.Min(capacity - pending, (samples.Length - position) / channels);
                if (frames > 0)
                {
                    render.GetBuffer(frames, out nint buffer);
                    Marshal.Copy(samples, position, buffer, frames * channels);
                    render.ReleaseBuffer(frames, 0);
                    position += frames * channels;
                    if (!started && !request.Cancelled)
                    {
                        client.Start();
                        request.Started=true;
                        started = true;
                        deadline = Environment.TickCount64 + (long)samples.Length * 1000 / channels / format.Rate + 2000;
                    }
                }
                Thread.Sleep(20);
            }
        }
        finally
        {
            if (started)
            {
                try { client!.Stop(); }
                catch (COMException) { }
            }
            Release(render);
            Release(client);
            Release(endpoint);
            Release(enumerator);
        }
    }

    public void Stop()
    {
        if (current is not null) current.Cancelled = true;
        current = null;
    }

    public void Dispose()
    {
        if (disposed) return;
        Stop();
        disposed = true;
    }

    // Accept mono/stereo signed PCM16 with normal RIFF padding and optional metadata.
    private static bool ReadClip(ReadOnlySpan<byte> bytes, out WaveFormat format, out ReadOnlySpan<short> pcm)
    {
        format = default;
        pcm = default;
        if (bytes.Length < 44 || !bytes.StartsWith("RIFF"u8) || !bytes[8..].StartsWith("WAVE"u8))
            return false;
        int size = BinaryPrimitives.ReadInt32LittleEndian(bytes[4..]);
        if (size < 36 || size > bytes.Length - 8) return false;
        bytes = bytes.Slice(12, size - 4);
        while (bytes.Length >= 8)
        {
            int length = BinaryPrimitives.ReadInt32LittleEndian(bytes[4..]);
            if (length < 0 || length > bytes.Length - 8) return false;
            var chunk = bytes.Slice(8, length);
            if (bytes.StartsWith("fmt "u8))
            {
                if (length < 16) return false;
                format = new WaveFormat
                {
                    Tag = BinaryPrimitives.ReadUInt16LittleEndian(chunk),
                    Channels = BinaryPrimitives.ReadUInt16LittleEndian(chunk[2..]),
                    Rate = BinaryPrimitives.ReadInt32LittleEndian(chunk[4..]),
                    ByteRate = BinaryPrimitives.ReadInt32LittleEndian(chunk[8..]),
                    Align = BinaryPrimitives.ReadUInt16LittleEndian(chunk[12..]),
                    Bits = BinaryPrimitives.ReadUInt16LittleEndian(chunk[14..])
                };
                if (format.Tag != 1 || format.Channels is not (1 or 2) || format.Bits != 16 ||
                    format.Rate is < 8000 or > 192000 || format.Align != format.Channels * 2 ||
                    format.ByteRate != format.Rate * format.Align) return false;
            }
            if (bytes.StartsWith("data"u8))
            {
                if (format.Tag != 1 || length == 0 || length % format.Align != 0 ||
                    length > format.ByteRate * 60) return false;
                pcm = MemoryMarshal.Cast<byte, short>(chunk);
                return true;
            }
            if (length + (length & 1) > bytes.Length - 8) return false;
            bytes = bytes[(8 + length + (length & 1))..];
        }
        return false;
    }

    private sealed record Output(string Id, string Label, bool Default);

    private static List<Output> Outputs()
    {
        List<Output> devices = [];
        IMMDeviceEnumerator? enumerator = null;
        IMMDeviceCollection? endpoints = null;
        try
        {
            enumerator = (IMMDeviceEnumerator)new DeviceEnumerator();
            string? preferred = null;
            IMMDevice? current = null;
            try
            {
                enumerator.GetDefaultAudioEndpoint(0, 1, out current); // eRender, eMultimedia
                current.GetId(out preferred);
            }
            catch (Exception error) when (DeviceError(error)) { }
            finally { Release(current); }

            enumerator.EnumAudioEndpoints(0, 1, out endpoints); // DEVICE_STATE_ACTIVE
            endpoints.GetCount(out int count);
            for (int i = 0; i < count; i++)
            {
                IMMDevice? endpoint = null;
                IPropertyStore? properties = null;
                PropVariant name = default;
                try
                {
                    endpoints.Item(i, out endpoint);
                    endpoint.GetId(out string id);
                    endpoint.OpenPropertyStore(0, out properties);
                    var key = new PropertyKey { Id = new("A45C254E-DF1C-4EFD-8020-67D146A850E0"), Index = 14 };
                    properties.GetValue(ref key, out name);
                    if (name.Type != 31 || name.Text == 0) continue; // VT_LPWSTR
                    string? label = Marshal.PtrToStringUni(name.Text);
                    // Distinguish identically named USB devices across connection changes.
                    string marker = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(id)), 0, 4);
                    var output = new Output(id, $"{label} · {marker}", id == preferred);
                    if (output.Default) devices.Insert(0, output);
                    else devices.Add(output);
                }
                catch (Exception error) when (DeviceError(error)) { } // Device vanished mid-enumeration.
                finally
                {
                    PropVariantClear(ref name);
                    Release(properties);
                    Release(endpoint);
                }
            }
        }
        catch (Exception error) when (DeviceError(error)) { }
        finally { Release(endpoints); Release(enumerator); }
        return devices;
    }

    // COM interop maps a few HRESULTs to specific .NET exceptions.
    private static bool DeviceError(Exception error) => error is COMException or InvalidCastException
        or InvalidComObjectException or UnauthorizedAccessException or ArgumentException or System.IO.IOException;

    private static void Release(object? value)
    {
        if (value != null) Marshal.ReleaseComObject(value);
    }

    [DllImport("ole32.dll")]
    private static extern int PropVariantClear(ref PropVariant value);

    [StructLayout(LayoutKind.Sequential, Pack = 2)]
    private struct WaveFormat
    {
        public ushort Tag, Channels;
        public int Rate, ByteRate;
        public ushort Align, Bits, Extra;
    }
    [StructLayout(LayoutKind.Sequential)]
    private struct PropertyKey { public Guid Id; public uint Index; }
    [StructLayout(LayoutKind.Explicit, Size = 24)]
    private struct PropVariant
    {
        [FieldOffset(0)] public ushort Type;
        [FieldOffset(8)] public nint Text;
    }

    // Native vtable order from mmdeviceapi.h, propsys.h and audioclient.h.
    [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
    private class DeviceEnumerator { }
    [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IMMDeviceEnumerator
    {
        void EnumAudioEndpoints(int flow, int state, out IMMDeviceCollection devices);
        void GetDefaultAudioEndpoint(int flow, int role, out IMMDevice device);
        void GetDevice([MarshalAs(UnmanagedType.LPWStr)] string id, out IMMDevice device);
    }
    [ComImport, Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IMMDeviceCollection
    {
        void GetCount(out int count);
        void Item(int index, out IMMDevice device);
    }
    [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IMMDevice
    {
        void Activate(in Guid iid, int context, nint options, out IAudioClient service);
        void OpenPropertyStore(int access, out IPropertyStore properties);
        void GetId([MarshalAs(UnmanagedType.LPWStr)] out string id);
    }
    [ComImport, Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IPropertyStore
    {
        void GetCount(out int count);
        void GetAt(int index, out PropertyKey key);
        void GetValue(ref PropertyKey key, out PropVariant property);
    }
    [ComImport, Guid("1CB9AD4C-DBFA-4C32-B178-C2F568A703B2"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IAudioClient
    {
        void Initialize(int mode, uint flags, long duration, long period, ref WaveFormat format, nint session);
        void GetBufferSize(out int frames);
        void GetStreamLatency(out long latency);
        void GetCurrentPadding(out int count);
        void IsFormatSupported(int mode, nint format, out nint bestMatch);
        void GetMixFormat(out nint format);
        void GetDevicePeriod(out long normal, out long minimum);
        void Start();
        void Stop();
        void Reset();
        void SetEventHandle(nint handle);
        void GetService(in Guid iid, out IAudioRenderClient service);
    }
    [ComImport, Guid("F294ACFC-3146-4483-A7BF-ADDCA7C260E2"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IAudioRenderClient
    {
        void GetBuffer(int frames, out nint data);
        void ReleaseBuffer(int frames, int flags);
    }
}
