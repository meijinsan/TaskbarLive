using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;

namespace Visualizer
{
    // All WASAPI calls, including releasing each packet and COM reference, stay
    // on this one worker. The UI only reads the last small snapshot.
    internal sealed class AudioSource : IDisposable
    {
        private readonly object gate = new object();
        private readonly ManualResetEvent stop = new ManualResetEvent(false);
        private readonly Thread worker;
        private AudioFrame frame = new AudioFrame { Bpm = 120 };
        private long sampledAt;
        private volatile string status = "Opening audio output";
        private int disposed, resetTempo;

        public AudioSource()
        {
            worker = new Thread(Run) { IsBackground = true, Name = "Playback analysis" };
            worker.Start();
        }

        public string Status { get { return status; } }
        public AudioFrame Read()
        {
            lock (gate) return Current(frame, Stopwatch.GetTimestamp() - sampledAt);
        }

        // If the capture worker stalls inside a driver call, the last
        // audible buffer must not keep the show or its fan clock running.
        internal static AudioFrame Current(AudioFrame last, long ageTicks)
        {
            return ageTicks >= Stopwatch.Frequency
                ? new AudioFrame { Beats = last.Beats, Bpm = last.Bpm } : last;
        }
        public void ResetTempo() { Interlocked.Exchange(ref resetTempo, 1); }

        public void Dispose()
        {
            if (Interlocked.Exchange(ref disposed, 1) != 0) return;
            stop.Set();
            if (worker.Join(1500)) stop.Dispose();
        }

        private void Run()
        {
            while (!stop.WaitOne(0))
            {
                try { Listen(); }
                catch (Exception error)
                {
                    // Missing, busy and disconnected devices surface as a variety
                    // of HRESULTs. Never display a device name or stream details.
                    lock (gate) frame = new AudioFrame { Beats = frame.Beats, Bpm = 120 };
                    status = "Output unavailable, retrying (" + error.HResult.ToString("X8") + ")";
                    if (stop.WaitOne(2000)) break;
                }
            }
        }

        private static string DefaultOutput(IMMDeviceEnumerator devices, out IAudioClient client, bool open)
        {
            client = null;
            IMMDevice device;
            devices.GetDefaultAudioEndpoint(0, 1, out device); // eRender, eMultimedia
            try
            {
                string id;
                device.GetId(out id);
                if (open)
                {
                    Guid iid = typeof(IAudioClient).GUID;
                    device.Activate(ref iid, 23, IntPtr.Zero, out client);
                }
                return id;
            }
            finally { Marshal.ReleaseComObject(device); }
        }

        private void Listen()
        {
            var devices = (IMMDeviceEnumerator)new DeviceEnumerator();
            IAudioClient client = null;
            IAudioCaptureClient capture = null;
            bool started = false;
            try
            {
                string id = DefaultOutput(devices, out client, true);
                IntPtr format;
                client.GetMixFormat(out format);
                AudioFormat mix;
                try
                {
                    mix = new AudioFormat(format);
                    const int shared = 0, loopback = 0x20000;
                    client.Initialize(shared, loopback, 2000000, 0, format, IntPtr.Zero); // 200 ms buffer
                }
                finally { Marshal.FreeCoTaskMem(format); }
                Guid iid = typeof(IAudioCaptureClient).GUID;
                client.GetService(ref iid, out capture);
                var analyzer = new AudioAnalyzer(mix.Rate, Read().Beats);
                var gap = new PacketGap(mix.Rate);
                client.Start();
                started = true;
                status = "Listening to playback";
                var clock = Stopwatch.StartNew();
                long nextDeviceCheck = 1500;
                while (!stop.WaitOne(gap.Idle ? 60 : 12))
                {
                    long now = clock.ElapsedMilliseconds;
                    if (now >= nextDeviceCheck)
                    {
                        IAudioClient unused;
                        if (DefaultOutput(devices, out unused, false) != id) return;
                        nextDeviceCheck = now + 1500;
                    }
                    if (Interlocked.Exchange(ref resetTempo, 0) != 0) analyzer.ResetTempo();
                    bool received = false;
                    while (disposed == 0)
                    {
                        IntPtr data;
                        int count, flags;
                        capture.GetBuffer(out data, out count, out flags, IntPtr.Zero, IntPtr.Zero);
                        if (count == 0) break;
                        const int silent = 2;
                        try { mix.Process((flags & silent) == 0 ? data : IntPtr.Zero, count, analyzer); }
                        finally { capture.ReleaseBuffer(count); }
                        received = true;
                    }
                    int missing = gap.AfterDrain(clock.ElapsedMilliseconds, received);
                    if (missing > 0) mix.Process(IntPtr.Zero, missing, analyzer);
                    lock (gate)
                    {
                        frame = analyzer.Read();
                        sampledAt = Stopwatch.GetTimestamp();
                    }
                }
            }
            finally
            {
                try { if (started) client.Stop(); }
                finally
                {
                    if (capture != null) Marshal.ReleaseComObject(capture);
                    if (client != null) Marshal.ReleaseComObject(client);
                    Marshal.ReleaseComObject(devices);
                }
            }
        }

        // COM methods retain their native slot order. HRESULT failures become
        // managed exceptions and the worker retries with a fresh default device.
        [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
        private class DeviceEnumerator { }

        [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IMMDeviceEnumerator
        {
            void EnumAudioEndpoints(int flow, int state, out IntPtr devices);
            void GetDefaultAudioEndpoint(int flow, int role, out IMMDevice device);
        }

        [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IMMDevice
        {
            void Activate(ref Guid iid, int context, IntPtr options, out IAudioClient client);
            void OpenPropertyStore(int access, out IntPtr store);
            void GetId([MarshalAs(UnmanagedType.LPWStr)] out string id);
        }

        [ComImport, Guid("1CB9AD4C-DBFA-4C32-B178-C2F568A703B2"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IAudioClient
        {
            void Initialize(int share, int flags, long duration, long period, IntPtr format, IntPtr session);
            void GetBufferSize(out int frames);
            void GetStreamLatency(out long latency);
            void GetCurrentPadding(out int frames);
            void IsFormatSupported(int share, IntPtr format, IntPtr closest);
            void GetMixFormat(out IntPtr format);
            void GetDevicePeriod(out long normal, out long minimum);
            void Start();
            void Stop();
            void Reset();
            void SetEventHandle(IntPtr handle);
            void GetService(ref Guid iid, out IAudioCaptureClient capture);
        }

        [ComImport, Guid("C8ADBD64-E71E-48A0-A4DE-185C395CD317"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IAudioCaptureClient
        {
            void GetBuffer(out IntPtr data, out int frames, out int flags, IntPtr deviceTime, IntPtr timestamp);
            void ReleaseBuffer(int frames);
        }
    }

    // Some drivers return no packets at all between sounds. Feed those gaps
    // through the same silence path as an explicit silent packet, so a brief
    // rest can release Active without resetting the beat clock.
    internal sealed class PacketGap
    {
        private readonly int rate;
        private long lastPacket = -1;
        private int filled;

        internal PacketGap(int sampleRate) { rate = sampleRate; }
        internal bool Idle { get { return lastPacket < 0; } }

        internal int AfterDrain(long now, bool received)
        {
            // Always consume queued packets first. A late poll with a backlog
            // has already advanced the sample clock, even for silent packets.
            if (received)
            {
                lastPacket = now;
                filled = 0;
                return 0;
            }
            if (Idle || now - lastPacket < 60) return 0;
            // Bound the work after a suspended thread. One extra 10 ms hop
            // handles a partial analysis window containing the last sound.
            const int limit = AudioAnalyzer.ResetAfterMilliseconds + 10;
            long milliseconds = Math.Min(limit, now - lastPacket) / 10 * 10;
            int target = (int)(milliseconds * rate / 1000);
            int missing = target - filled;
            filled = target;
            if (milliseconds >= limit) lastPacket = -1;
            return missing;
        }
    }

    internal sealed class AudioFormat
    {
        public readonly int Rate;
        private readonly int channels, bytes;
        private readonly bool floating;

        // WAVEFORMATEX and WAVEFORMATEXTENSIBLE from the shared output mix.
        public AudioFormat(IntPtr format)
        {
            int tag = (ushort)Marshal.ReadInt16(format);
            channels = Marshal.ReadInt16(format, 2);
            Rate = Marshal.ReadInt32(format, 4);
            int align = Marshal.ReadInt16(format, 12);
            int bits = Marshal.ReadInt16(format, 14);
            if (tag == 0xfffe && Marshal.ReadInt16(format, 16) >= 22)
            {
                Guid sub = (Guid)Marshal.PtrToStructure(IntPtr.Add(format, 24), typeof(Guid));
                if (sub == new Guid("00000001-0000-0010-8000-00aa00389b71")) tag = 1;
                if (sub == new Guid("00000003-0000-0010-8000-00aa00389b71")) tag = 3;
            }
            floating = tag == 3 && bits == 32;
            bytes = bits / 8;
            if (channels < 1 || channels > 64 || Rate < 8000 || Rate > 768000 || align != bytes * channels ||
                !(floating || (tag == 1 && (bits == 16 || bits == 24 || bits == 32))))
                throw new NotSupportedException("Unsupported output format.");
        }

        public unsafe void Process(IntPtr packet, int count, AudioAnalyzer analyzer)
        {
            byte* data = (byte*)packet;
            for (int i = 0; i < count; i++)
            {
                float sum = 0;
                if (data != null)
                    for (int channel = 0; channel < channels; channel++, data += bytes)
                    {
                        if (floating) sum += *(float*)data;
                        else if (bytes == 2) sum += *(short*)data / 32768f;
                        else if (bytes == 4) sum += *(int*)data / 2147483648f;
                        else sum += (data[0] | data[1] << 8 | (sbyte)data[2] << 16) / 8388608f;
                    }
                analyzer.Push(sum / channels);
            }
        }
    }
}
