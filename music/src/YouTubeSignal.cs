using System;
using System.Diagnostics;
using System.IO;
using System.IO.MemoryMappedFiles;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;
using System.Threading;

namespace Visualizer
{
    internal struct YouTubeFrame
    {
        // Shared memory uses stable one-based IDs. Append new browsers only.
        private static readonly string[] Browsers = { "chrome", "edge", "firefox" };
        public string Title, Browser, Evidence;
        public double Duration, Position;
        public bool Active;

        internal int BrowserCode { get { return Array.IndexOf(Browsers, Browser) + 1; } }

        internal static string BrowserName(int code)
        {
            return code > 0 && code <= Browsers.Length ? Browsers[code - 1] : null;
        }

        internal bool Valid()
        {
            if (String.IsNullOrWhiteSpace(Title) || Title.Length > 512 || BrowserCode == 0 ||
                (Evidence != "song" && Evidence != "category") ||
                !(Duration > 0 && Duration <= 86400 && Position >= 0 && Position < Duration)) return false;
            foreach (char c in Title) if (Char.IsControl(c)) return false;
            return true;
        }
    }

    // One current heartbeat in a page-file-backed section. Either process can
    // start first. Local\ scopes both kernel objects to the desktop session,
    // and the explicit ACL limits access to the current Windows user.
    internal sealed class YouTubeSignal : IDisposable
    {
        private const int TextStart = 44, Capacity = TextStart + 2048;
        private static readonly byte[] Empty = new byte[Capacity];
        private static readonly Encoding Utf8 = new UTF8Encoding(false, true);
        private readonly long owner = BitConverter.ToInt64(Guid.NewGuid().ToByteArray(), 0);
        private MemoryMappedFile map;
        private MemoryMappedViewAccessor view;
        private Mutex gate;

        public YouTubeSignal() : this("") { }

        internal YouTubeSignal(string suffix)
        {
            try
            {
                SecurityIdentifier user;
                using (var identity = WindowsIdentity.GetCurrent()) user = identity.User;
                string name = @"Local\TaskbarLive.YouTube.1." + user.Value + suffix;
                var access = new MemoryMappedFileSecurity();
                access.AddAccessRule(new AccessRule<MemoryMappedFileRights>(user,
                    MemoryMappedFileRights.FullControl, AccessControlType.Allow));
                var locks = new MutexSecurity();
                locks.AddAccessRule(new MutexAccessRule(user, MutexRights.FullControl, AccessControlType.Allow));
                bool created;
                gate = new Mutex(false, name + ".Lock", out created, locks);
                map = MemoryMappedFile.CreateOrOpen(name, Capacity, MemoryMappedFileAccess.ReadWrite,
                    MemoryMappedFileOptions.None, access, HandleInheritability.None);
                view = map.CreateViewAccessor(0, Capacity);
            }
            catch (Exception)
            {
                // A missing optional channel must not stop the normal visualizer.
                Dispose();
            }
        }

        private bool Enter(int timeout)
        {
            if (view == null) return false;
            try { return gate.WaitOne(timeout); }
            catch (AbandonedMutexException) { return true; }
        }

        // Only the host that last wrote the slot may clear it on disconnect.
        internal bool Publish(YouTubeFrame frame)
        {
            if (frame.Active && !frame.Valid()) return false;
            if (!Enter(50)) return false;
            try
            {
                if (!frame.Active && view.ReadInt64(8) != owner) return true;
                view.WriteArray(0, Empty, 0, Capacity);
                if (!frame.Active) return true;
                byte[] title = Utf8.GetBytes(frame.Title);
                view.Write(8, owner);
                view.Write(16, frame.Duration);
                view.Write(24, frame.Position);
                view.Write(32, frame.BrowserCode);
                view.Write(36, title.Length);
                view.Write(40, frame.Evidence == "song" ? 1 : 2);
                view.WriteArray(TextStart, title, 0, title.Length);
                // Publish last so an interrupted write cannot look complete.
                view.Write(0, Stopwatch.GetTimestamp());
                return true;
            }
            finally { gate.ReleaseMutex(); }
        }

        public YouTubeFrame Read() { return Read(Stopwatch.GetTimestamp()); }

        internal YouTubeFrame Read(long now)
        {
            // Never wait behind a browser process on the animation thread.
            if (!Enter(0)) return new YouTubeFrame();
            try
            {
                long stamp = view.ReadInt64(0);
                if (stamp <= 0 || now < stamp) return new YouTubeFrame();
                if (now - stamp >= Stopwatch.Frequency * 2.5)
                {
                    view.WriteArray(0, Empty, 0, Capacity);
                    return new YouTubeFrame();
                }
                string browser = YouTubeFrame.BrowserName(view.ReadInt32(32));
                int length = view.ReadInt32(36), evidence = view.ReadInt32(40);
                if (length < 1 || length > Capacity - TextStart || browser == null ||
                    (evidence != 1 && evidence != 2))
                    return new YouTubeFrame();
                byte[] title = new byte[length];
                view.ReadArray(TextStart, title, 0, length);
                var frame = new YouTubeFrame {
                    Title = Utf8.GetString(title), Browser = browser,
                    Evidence = evidence == 1 ? "song" : "category",
                    Duration = view.ReadDouble(16), Position = view.ReadDouble(24), Active = true
                };
                return frame.Valid() ? frame : new YouTubeFrame();
            }
            catch (DecoderFallbackException) { return new YouTubeFrame(); }
            finally { gate.ReleaseMutex(); }
        }

        public void Dispose()
        {
            if (view != null) { view.Dispose(); view = null; }
            if (map != null) { map.Dispose(); map = null; }
            if (gate != null) { gate.Dispose(); gate = null; }
        }
    }
}
