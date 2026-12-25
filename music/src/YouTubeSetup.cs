using System;
using System.Diagnostics;
using System.IO;
using System.Windows.Forms;
using Microsoft.Win32;

namespace Visualizer
{
    internal static class YouTubeSetup
    {
        private const string Title = "Taskbar Live · YouTube helper";
        private const string Host = "local.taskbarlive.youtube";
        private static readonly string Browser = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "browser");
        private static readonly string Extension = Path.Combine(Browser, "extension");
        private static readonly string FirefoxPackage = Path.Combine(Browser, "TaskbarLive-Firefox.xpi");

        // Firefox authorizes an add-on ID. Chrome and Edge authorize a Chromium origin.
        internal static string Manifest(string browser)
        {
            return Path.Combine(Browser, "host", Host + (browser == "Firefox" ? ".firefox.json" : ".json"));
        }

        public static void Populate(ToolStripMenuItem menu)
        {
            menu.DropDownItems.Add("Setup instructions…", null, delegate { Instructions(null); });
            menu.DropDownItems.Add("Open Chrome or Edge folder", null, delegate { OpenFolder(Extension); });
            menu.DropDownItems.Add("Open Firefox package folder", null, delegate { OpenFolder(Browser); });
            menu.DropDownItems.Add(new ToolStripSeparator());
            AddBrowser(menu, "Chrome", @"Software\Google\Chrome\NativeMessagingHosts\" + Host);
            AddBrowser(menu, "Edge", @"Software\Microsoft\Edge\NativeMessagingHosts\" + Host);
            AddBrowser(menu, "Firefox", @"Software\Mozilla\NativeMessagingHosts\" + Host);
        }

        private static void OpenFolder(string path)
        {
            try
            {
                if (!Directory.Exists(path)) throw new DirectoryNotFoundException(path);
                using (Process.Start(new ProcessStartInfo(path) { UseShellExecute = true })) { }
            }
            catch (Exception error) { Warn("Could not open the extension folder.\n\n" + error.Message); }
        }

        private static void Instructions(string browser)
        {
            string steps = browser == null
                ? "In the YouTube helper menu, enable the host for the browser you use."
                : "Taskbar Live registered the " + browser + " host for this Windows account.";
            if (browser == null || browser == "Firefox")
                steps += "\n\nIn Firefox, open about:debugging#/runtime/this-firefox and choose Load Temporary Add-on… " +
                    "Select this file.\n" + FirefoxPackage + "\nRepeat this step after each Firefox restart.";
            if (browser != "Firefox")
            {
                string page = browser == "Edge" ? "edge://extensions" :
                    browser == "Chrome" ? "chrome://extensions" : "chrome://extensions or edge://extensions";
                steps += "\n\nOpen " + page + " and turn on Developer mode. Choose Load unpacked and select this folder.\n" +
                    Extension;
            }
            MessageBox.Show(steps + "\n\nReload any open YouTube tabs. Keep the browser folder beside Taskbar Live." +
                "\n\nTo disconnect, remove the extension in your browser and disable its host in this menu.",
                Title, MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private static void Warn(string message)
        {
            MessageBox.Show(message, Title, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        internal enum Registration { Missing, Here, Other }

        internal static bool Owns(string browser, RegistryValueKind kind, object value)
        {
            return kind == RegistryValueKind.String &&
                String.Equals(value as string, Manifest(browser), StringComparison.OrdinalIgnoreCase);
        }

        private static Registration Read(string browser, RegistryKey key)
        {
            if (key == null || Array.IndexOf(key.GetValueNames(), "") < 0) return Registration.Missing;
            return Owns(browser, key.GetValueKind(""), key.GetValue("", null,
                RegistryValueOptions.DoNotExpandEnvironmentNames)) ? Registration.Here : Registration.Other;
        }

        private static void AddBrowser(ToolStripMenuItem menu, string browser, string path)
        {
            var item = new ToolStripMenuItem(browser);
            menu.DropDownItems.Add(item);
            Registration state = Registration.Other;
            menu.DropDownOpening += delegate {
                try
                {
                    using (var key = Registry.CurrentUser.OpenSubKey(path)) state = Read(browser, key);
                    item.Enabled = state != Registration.Other;
                    item.Text = item.Enabled ? (state == Registration.Here ? "Disable " : "Enable ") + browser + " host"
                        : browser + " host registered elsewhere";
                }
                catch (Exception)
                {
                    item.Enabled = false;
                    item.Text = browser + " host · Cannot read registration";
                }
            };
            item.Click += delegate {
                if (state == Registration.Other) return;
                try { Change(browser, path, state); }
                catch (Exception error) { Warn("Could not update the " + browser + " host.\n\n" + error.Message); }
            };
        }

        internal static string MissingFile(string browser, Func<string, bool> exists)
        {
            string manifest = Manifest(browser);
            if (!exists(manifest)) return manifest;
            string host = Path.Combine(Browser, "host", "TaskbarLive.YouTube.exe");
            if (!exists(host)) return host;
            if (browser == "Firefox") return exists(FirefoxPackage) ? null : FirefoxPackage;
            foreach (string file in new[] { "manifest.json", "worker.js", "player.js", "bridge.js" })
            {
                string path = Path.Combine(Extension, file);
                if (!exists(path)) return path;
            }
            return null;
        }

        // Only an explicit click reaches this method. Recheck the value on the
        // writable handle so a stale menu cannot replace another installation.
        private static void Change(string browser, string path, Registration expected)
        {
            bool enable = expected == Registration.Missing;
            if (enable)
            {
                string missing = MissingFile(browser, File.Exists);
                if (missing != null)
                {
                    Warn("Missing or inaccessible helper file.\n\n" + missing +
                        "\n\nExit Taskbar Live, extract all of TaskbarLive-With-YouTube.zip, " +
                        "then run TaskbarLive.exe from the extracted folder and try again.");
                    return;
                }
            }
            using (var key = enable ? Registry.CurrentUser.CreateSubKey(path) :
                Registry.CurrentUser.OpenSubKey(path, true))
            {
                if (key == null || Read(browser, key) != expected)
                {
                    Warn("The host registration changed. Reopen the YouTube helper menu to check it.");
                    return;
                }
                if (enable) key.SetValue("", Manifest(browser), RegistryValueKind.String);
                else if (key.ValueCount == 1 && key.SubKeyCount == 0) Registry.CurrentUser.DeleteSubKey(path);
                else key.DeleteValue("");
            }
            if (enable) Instructions(browser);
            else MessageBox.Show("Removed the " + browser + " host registration for this Windows account." +
                "\n\nRemove the extension in " + browser + " to stop any active connection." +
                (browser == "Edge" ? " Edge can also use the Chrome host." : ""),
                Title, MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }
}
