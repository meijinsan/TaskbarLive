using System;
using System.IO;

namespace Visualizer
{
    internal static class CrashLogTests
    {
        public static void Run()
        {
            string root = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, Guid.NewGuid().ToString("N"));
            string folder = Path.Combine(root, Program.ProfileName);
            string file = Path.Combine(folder, "crash.log");
            try
            {
                Exception inner;
                try { throw new IOException(@"Private device C:\Users\Private\song"); }
                catch (IOException ex) { inner = ex; }
                var error = new InvalidOperationException("Private song title", inner);
                if (CrashLog.Write(error, root) != file) throw new InvalidOperationException("Missing crash log");
                string text = File.ReadAllText(file);
                DateTime when;
                if (!DateTime.TryParse(File.ReadAllLines(file)[0], out when) ||
                    !text.Contains(typeof(Program).Assembly.GetName().Version.ToString()) ||
                    !text.Contains("InvalidOperationException") || !text.Contains("IOException") ||
                    !text.Contains("CrashLogTests.Run") || text.Contains("Private") || text.Contains(root))
                    throw new InvalidOperationException("Incomplete or identifying crash log");

                var failures = new Exception[1000];
                for (int i = 0; i < failures.Length; i++) failures[i] = inner;
                if (CrashLog.Write(new AggregateException(failures), root) != file ||
                    new FileInfo(file).Length > 48 * 1024 || !File.ReadAllText(file).EndsWith("[truncated]") ||
                    CrashLog.Write(error, file) != null)
                    throw new InvalidOperationException("Crash log size or write failure");
            }
            finally
            {
                File.Delete(file);
                if (Directory.Exists(folder)) Directory.Delete(folder);
                if (Directory.Exists(root)) Directory.Delete(root);
            }
            Console.WriteLine("PASS  Crash log stack traces, privacy, size limit and failed writes");
        }
    }
}
