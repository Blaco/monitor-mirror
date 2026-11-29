using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using BorderlessGaming.Logic.Models;
using BorderlessGaming.Logic.Windows;

namespace BorderlessGaming.Forms
{
    public partial class MainWindow
    {
        [System.Runtime.InteropServices.DllImport("user32", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
        static extern bool SetProp(IntPtr hwnd, string name, IntPtr value);

        // The native tray dispatches commands to the same STA and watcher as the tab.
        private void HandleMirrorCommand(int command)
        {
            switch (command)
            {
                case 0: Application.ExitThread(); break;
                case 1: ShowWindowsMenu(false); break;
                case 2: ShowWindowsMenu(true); break;
                case 3:
                    foreach (var window in lstProcesses.Items.OfType<ProcessDetails>().Where(p => p.MadeBorderless).ToArray())
                        Manipulation.RestoreWindow(window);
                    break;
                case 4: toolStripPauseAutomaticProcessing.PerformClick(); break;
                case 5: toolStripOptions.DropDown.Show(Cursor.Position); break;
                case 6: toolsToolStripMenuItem.DropDown.Show(Cursor.Position); break;

            }
        }

        internal void RestoreDesktop()
        {
            if (Manipulation.WindowsTaskbarIsHidden) Manipulation.ToggleWindowsTaskbarVisibility(Boolstate.True);
            Manipulation.ToggleMouseCursorVisibility(this, Boolstate.True);
            UnregisterHotkeys();
        }

        private static Dictionary<string, string> ReadMonitorLabels()
        {
            var labels = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            var path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "monitors.txt");
            try
            {
                using (var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete))
                using (var reader = new StreamReader(file))
                {
                    string line;
                    while ((line = reader.ReadLine()) != null)
                    {
                        var fields = line.Split(new[] { '\t' }, 2);
                        if (fields.Length == 2) labels[fields[0]] = fields[1];
                    }
                }
            }
            catch (IOException) { /* A display change can leave the labels temporarily unavailable. */ }
            return labels;
        }

        private static string MonitorMenuLabel(Screen screen, Dictionary<string, string> labels)
        {
            var device = screen.DeviceName.TrimEnd('\0');
            return (labels.TryGetValue(device, out var label) ? label : device).Replace("&", "&&");
        }

        private void ShowWindowsMenu(bool chooseDisplay)
        {
            var menu = new ContextMenuStrip();
            var windows = lstProcesses.Items.OfType<ProcessDetails>().Where(p => p.Manageable && !p.ProcessHasExited).ToArray();
            Action<ToolStripItemCollection, Screen> populate = (items, screen) =>
            {
                foreach (var window in windows)
                {
                    var item = items.Add(window.ToString().Replace("&", "&&"));
                    item.Click += async (sender, e) =>
                    {
                        if (window.ProcessHasExited) return;
                        if (screen == null) await _watcher.RemoveBorder(window);
                        else await _watcher.RemoveBorder_ToSpecificScreen(window.WindowHandle, screen);
                    };
                }
                if (windows.Length == 0) items.Add("No running windows").Enabled = false;
            };
            if (chooseDisplay)
            {
                var labels = ReadMonitorLabels();
                foreach (var screen in Screen.AllScreens)
                {
                    var item = new ToolStripMenuItem(MonitorMenuLabel(screen, labels));
                    populate(item.DropDownItems, screen);
                    menu.Items.Add(item);
                }
            }
            else populate(menu.Items, null);
            menu.Closed += (sender, e) => BeginInvoke((Action)menu.Dispose);
            menu.Show(Cursor.Position);
        }
    }
}
