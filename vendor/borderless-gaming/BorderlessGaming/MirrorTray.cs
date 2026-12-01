using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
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
                case 1: ShowWindowsPicker(false); break;
                case 2: ShowWindowsPicker(true); break;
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

        private async void ShowWindowsPicker(bool chooseDisplay)
        {
            await _watcher.Refresh();
            var windows = lstProcesses.Items.OfType<ProcessDetails>()
                .Where(window => window.Manageable && window.WindowHandle != IntPtr.Zero).ToArray();
            var displays = Screen.AllScreens;
            var labels = ReadMonitorLabels();
            var point = Cursor.Position;
            var source = Screen.FromPoint(point);
            var area = Rectangle.Intersect(source.WorkingArea, Cursor.Clip);
            if (area.Width <= 0 || area.Height <= 0) area = source.WorkingArea;

            using (var picker = new Form
            {
                Text = "Make Window Borderless",
                FormBorderStyle = FormBorderStyle.FixedDialog,
                StartPosition = FormStartPosition.Manual,
                ClientSize = new Size(450, 300),
                MinimizeBox = false,
                MaximizeBox = false,
                ShowInTaskbar = false,
                TopMost = true
            })
            {
                var appList = new ListBox { Dock = DockStyle.Fill, IntegralHeight = false };
                appList.Items.AddRange(windows);
                if (windows.Length != 0) appList.SelectedIndex = 0;
                var displayList = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
                foreach (var display in displays) displayList.Items.Add(MonitorMenuLabel(display, labels).Replace("&&", "&"));
                displayList.SelectedIndex = Math.Max(0, Array.FindIndex(displays, display => display.Equals(source)));
                var move = new Button { Text = "Make Borderless", AutoSize = true, Enabled = windows.Length != 0 };
                var cancel = new Button { Text = "Cancel", AutoSize = true, DialogResult = DialogResult.Cancel };
                var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft };
                buttons.Controls.Add(cancel);
                buttons.Controls.Add(move);
                var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, Padding = new Padding(12) };
                layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 82));
                layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
                layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
                layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
                layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
                if (chooseDisplay)
                {
                    layout.Controls.Add(new Label { Text = "Display", TextAlign = ContentAlignment.MiddleLeft, Dock = DockStyle.Fill }, 0, 0);
                    layout.Controls.Add(displayList, 1, 0);
                }
                layout.Controls.Add(appList, 0, 1);
                layout.SetColumnSpan(appList, 2);
                layout.Controls.Add(buttons, 0, 2);
                layout.SetColumnSpan(buttons, 2);
                picker.Controls.Add(layout);
                picker.AcceptButton = move;
                picker.CancelButton = cancel;
                picker.Size = new Size(Math.Min(picker.Width, area.Width), Math.Min(picker.Height, area.Height));
                picker.Location = new Point(
                    Math.Max(area.Left, Math.Min(point.X, area.Right - picker.Width)),
                    Math.Max(area.Top, Math.Min(point.Y, area.Bottom - picker.Height)));
                move.Click += async (sender, e) =>
                {
                    if (!(appList.SelectedItem is ProcessDetails window) || window.WindowHandle == IntPtr.Zero) return;
                    move.Enabled = false;
                    try
                    {
                        if (!chooseDisplay)
                        {
                            await _watcher.RemoveBorder(window);
                            picker.Close();
                        }
                        else if (await MoveWindowToDisplay(window, displays[displayList.SelectedIndex], picker))
                        {
                            picker.Close();
                        }
                    }
                    finally { if (!picker.IsDisposed) move.Enabled = true; }
                };
                appList.DoubleClick += (sender, e) => { if (appList.SelectedIndex >= 0) move.PerformClick(); };
                picker.ShowDialog();
            }
        }

        [DllImport("user32", CharSet = CharSet.Unicode)]
        private static extern IntPtr GetProp(IntPtr hwnd, string name);

        [DllImport("user32")]
        private static extern IntPtr MonitorFromPoint(Point point, uint flags);

        [DllImport("user32")]
        private static extern bool PostMessage(IntPtr hwnd, uint message, IntPtr wp, IntPtr lp);

        private async Task<bool> MoveWindowToDisplay(ProcessDetails window, Screen display, IWin32Window owner)
        {
            if (window.WindowHandle == IntPtr.Zero) return false;

            var bounds = display.Bounds;
            var destination = MonitorFromPoint(new Point(bounds.Left + bounds.Width / 2, bounds.Top + bounds.Height / 2), 0);
            var controller = Native.FindWindow("MirrorControllerWindow", "Mirror controller");
            Native.GetWindowThreadProcessId(controller, out var pid);
            const string reservedDisplay = "AMM.ReservedDisplay";
            if (destination != IntPtr.Zero && pid.ToString() == Environment.GetEnvironmentVariable("AMM_HOST_PID") &&
                GetProp(controller, reservedDisplay) == destination)
            {
                var choice = MessageBox.Show(owner,
                    "Mirroring covers this display. Pause mirroring before moving the window?\r\n\r\nChoose No to move it behind the mirror.",
                    "Active Monitor Mirror", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question,
                    MessageBoxDefaultButton.Button3);
                if (choice == DialogResult.Cancel) return false;
                if (choice == DialogResult.Yes)
                {
                    if (!PostMessage(controller, 0x8000 + 79, destination, IntPtr.Zero)) return false;
                    for (int attempt = 0; attempt < 30 && GetProp(controller, reservedDisplay) == destination; attempt++)
                        await Task.Delay(100);
                    if (GetProp(controller, reservedDisplay) == destination)
                    {
                        MessageBox.Show(owner, "The display is still in use by mirroring. Pause mirroring from the tray and try again.",
                            "Active Monitor Mirror", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return false;
                    }
                }
            }
            if (window.WindowHandle == IntPtr.Zero) return false;
            await _watcher.RemoveBorder_ToSpecificScreen(window.WindowHandle, display);
            return true;
        }
    }
}
