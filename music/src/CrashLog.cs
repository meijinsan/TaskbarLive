using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Text;

namespace Visualizer
{
    internal static class CrashLog
    {
        // Keep only the latest failure, at most 48 KiB in UTF-8.
        private const int MaxChars = 16 * 1024;

        internal static string Write(Exception error, string local = null)
        {
            try
            {
                if (local == null) local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                if (String.IsNullOrEmpty(local)) return null;
                string folder = Path.Combine(local, Program.ProfileName);
                string path = Path.Combine(folder, "crash.log");
                var log = new StringBuilder();
                log.AppendLine(DateTime.UtcNow.ToString("O"));
                log.AppendLine(Program.Title + " " + typeof(Program).Assembly.GetName().Version);

                // Exception.ToString() can include player metadata, device names
                // and local paths. Keep every cause and stack without source paths.
                var pending = new Stack<Exception>();
                pending.Push(error);
                while (pending.Count > 0 && log.Length < MaxChars)
                {
                    var cause = pending.Pop();
                    log.AppendFormat("{0} (0x{1:X8})", cause.GetType().FullName, cause.HResult);
                    var native = cause as Win32Exception;
                    if (native != null) log.AppendFormat(" Win32 {0}", native.NativeErrorCode);
                    // The two fixed application diagnostics carry no user input.
                    if ((cause is NotSupportedException && cause.Message == "Unsupported output format.") ||
                        (cause is ArgumentException && cause.Message == "The frame does not match the overlay surface."))
                        log.Append(" ").Append(cause.Message);
                    log.AppendLine();
                    log.AppendLine(new StackTrace(cause, false).ToString());
                    var aggregate = cause as AggregateException;
                    if (aggregate != null)
                    {
                        for (int i = aggregate.InnerExceptions.Count - 1; i >= 0; i--)
                            pending.Push(aggregate.InnerExceptions[i]);
                    }
                    else if (cause.InnerException != null) pending.Push(cause.InnerException);
                }
                if (log.Length > MaxChars || pending.Count > 0)
                {
                    const string marker = "\n[truncated]";
                    log.Length = MaxChars - marker.Length;
                    log.Append(marker);
                }
                Directory.CreateDirectory(folder);
                File.WriteAllText(path, log.ToString());
                return path;
            }
            catch (Exception) { return null; } // Always show the original error dialog.
        }
    }
}
