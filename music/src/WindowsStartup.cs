using System;
using System.Windows.Forms;
using Microsoft.Win32;

namespace Visualizer
{
    internal static class WindowsStartup
    {
        private const string Run = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private static readonly string Command = "\"" + Application.ExecutablePath + "\"";

        // Null means another installation owns the name. Never change it.
        internal static bool? State(RegistryValueKind? kind, object value)
        {
            if (kind == null) return false;
            if (kind == RegistryValueKind.String &&
                String.Equals(value as string, Command, StringComparison.OrdinalIgnoreCase)) return true;
            return null;
        }

        private static bool? Read(RegistryKey key)
        {
            string name = Program.ProfileName;
            if (key == null || !Array.Exists(key.GetValueNames(),
                n => String.Equals(n, name, StringComparison.OrdinalIgnoreCase))) return State(null, null);
            return State(key.GetValueKind(name), key.GetValue(name, null,
                RegistryValueOptions.DoNotExpandEnvironmentNames));
        }

        public static void Bind(ToolStripMenuItem item)
        {
            bool? enabled;
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(Run)) enabled = Read(key);
            }
            catch (Exception)
            {
                item.Enabled = false;
                item.ToolTipText = "Could not read the Windows startup setting.";
                return;
            }
            if (!enabled.HasValue)
            {
                item.Enabled = false;
                item.ToolTipText = "Another startup command is using this name.";
                return;
            }
            item.Checked = enabled.Value;
            item.Click += delegate {
                try
                {
                    // Only an explicit click opens a writable handle. Recheck
                    // ownership in case the entry changed while the menu was open.
                    using (var key = item.Checked ? Registry.CurrentUser.OpenSubKey(Run, true) :
                        Registry.CurrentUser.CreateSubKey(Run))
                    {
                        if (key == null || Read(key) != item.Checked)
                            throw new InvalidOperationException("The startup entry changed. Reopen the tray menu.");
                        if (item.Checked) key.DeleteValue(Program.ProfileName);
                        else key.SetValue(Program.ProfileName, Command, RegistryValueKind.String);
                        item.Checked = !item.Checked;
                    }
                }
                catch (Exception error)
                {
                    MessageBox.Show("Could not change Start with Windows.\n\n" + error.Message,
                        Program.Title, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            };
        }
    }
}
