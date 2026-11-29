using System;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using BorderlessGaming.Forms;
using BorderlessGaming.Logic.System;
using BorderlessGaming.Logic.Windows;

namespace BorderlessGaming
{
    static class Program
    {
        [DllImport("user32", SetLastError = true)]
        static extern IntPtr SetParent(IntPtr child, IntPtr parent);
        [DllImport("user32")]
        static extern uint GetWindowThreadProcessId(IntPtr hwnd, out int pid);
        [DllImport("user32")]
        static extern bool GetClientRect(IntPtr hwnd, out Rectangle rect);

        [STAThread]
        static void Main(string[] args)
        {
            if (args.Length != 4 || !int.TryParse(args[0], out var pid) ||
                !long.TryParse(args[1], out var handle)) return;
            var panel = new IntPtr(handle);
            GetWindowThreadProcessId(panel, out var owner);
            if (owner != pid) return;
            Environment.SetEnvironmentVariable("AMM_HOST_EXE", args[2]);
            Environment.SetEnvironmentVariable("AMM_HOST_PID", args[0]);
            using (var host = Process.GetProcessById(pid))
            {
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Tools.Setup();
                ForegroundManager.Subscribe();
                using (var form = new MainWindow())
                using (var timer = new Timer { Interval = 250 })
                {
                    form.TopLevel = false;
                    form.FormBorderStyle = FormBorderStyle.None;
                    form.MinimumSize = Size.Empty;
                    SetParent(form.Handle, panel);
                    if (GetParent(form.Handle) != panel) throw new InvalidOperationException("Could not attach the Borderless Gaming tab.");
                    form.Show();
                    timer.Tick += (sender, e) =>
                    {
                        if (host.HasExited) { Application.ExitThread(); return; }
                        if (GetClientRect(panel, out var rect) && form.Size != rect.Size) form.Size = rect.Size;
                    };
                    if (args[3] == "startup" && !BorderlessGaming.Logic.Models.Config.Instance.AppSettings.StartMinimized)
                        PostMessage(GetParent(panel), 0x0111, new IntPtr(4100), IntPtr.Zero);
                    timer.Start();
                    Application.Run();
                    form.RestoreDesktop();
                }
            }
        }

        [DllImport("user32")]
        static extern IntPtr GetParent(IntPtr hwnd);
        [DllImport("user32")]
        static extern bool PostMessage(IntPtr hwnd, int message, IntPtr wp, IntPtr lp);
    }
}
