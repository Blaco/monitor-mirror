using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using BorderlessGaming.Logic.Models;
using BorderlessGaming.Logic.Windows;

namespace BorderlessGaming.Logic.Core
{


    public class ProcessWatcher
    {
        private readonly Form _form;
        private CancellationTokenSource _watcherToken;
        private Action<ProcessDetails, bool> _callback;

        private readonly Dictionary<IntPtr, ProcessDetails> _windows = new Dictionary<IntPtr, ProcessDetails>();

        public bool AutoHandleFavorites { get; set; }

        private readonly object _updateLock = new object();

        public ProcessWatcher(Form form)
        {
            _form = form;
            AutoHandleFavorites = true;
        }

        public ProcessDetails FromHandle(IntPtr hCurrentActiveWindow)
        {
            lock (_updateLock)
            {
                return _windows.TryGetValue(hCurrentActiveWindow, out var window) &&
                    window.WindowHandle != IntPtr.Zero ? window : null;
            }
        }

        public Task Refresh(bool refreshLabels = false)
        {
            return Task.Run(() => UpdateProcesses(refreshLabels));
        }

        public void Start(Action<ProcessDetails, bool> callback)
        {
            _callback = callback;
            _watcherToken = new CancellationTokenSource();
            Task.Factory.StartNew(Watch, _watcherToken.Token, TaskCreationOptions.LongRunning, TaskScheduler.Default);
        }

        private async void Watch()
        {
            while (!_watcherToken.IsCancellationRequested)
            {
                var windows = UpdateProcesses();
                if (AutoHandleFavorites)
                {
                    // check favorites against the cache
                    foreach (var pd in windows)
                    {
                        try
                        {
                            foreach (var favProcess in Config.Instance.Favorites)
                            {

                                if (favProcess.Matches(pd))
                                {
                                    if (pd.WindowHandle == IntPtr.Zero) continue;
                                    favProcess.IsRunning = true;
                                    favProcess.RunningId = pd.Proc.Id;
                                    await RemoveBorder(pd, favProcess);
                                }
                            }
                        }
                        catch
                        {
                            // ignored
                        }
                    }
                }
                await Task.Delay(TimeSpan.FromSeconds((Config.Instance.AppSettings.SlowWindowDetection ? 10 : 3)));
            }
        }

        /// <summary>
        ///     remove the menu, resize the window, remove border, and maximize
        /// </summary>
        public async Task RemoveBorder(ProcessDetails pd, Favorite favDetails = null, bool overrideTimeout = false)
        {
            if (favDetails != null && favDetails.DelayBorderless && overrideTimeout == false)
            {
                //Wait 10 seconds before removing the border.
                var task = new Task(async () => await RemoveBorder(pd, favDetails, true));
                task.Wait(TimeSpan.FromSeconds(10));
            }

            // If a Favorite screen exists, use the Rect from that, instead
            if (favDetails?.FavScreen != null)
            {
                await RemoveBorder_ToSpecificRect(pd, PRectangle.ToRectangle(favDetails.FavScreen), favDetails,
                    overrideTimeout);
                return;
            }
            await Manipulation.MakeWindowBorderless(pd, _form, pd.WindowHandle, new Rectangle(), favDetails ?? Favorite.FromWindow(pd));
        }

        /// <summary>
        ///     remove the menu, resize the window, remove border, and maximize
        /// </summary>
        public async Task RemoveBorder_ToSpecificScreen(IntPtr hWnd, Screen screen, Favorite favDetails = null,
            bool overrideTimeout = false)
        {
            if (favDetails != null && favDetails.DelayBorderless && overrideTimeout == false)
            {
                //Wait 10 seconds before removing the border.
                var task = new Task(async () => await RemoveBorder_ToSpecificScreen(hWnd, screen, favDetails, true));
                task.Wait(TimeSpan.FromSeconds(10));
            }

            var pd = FromHandle(hWnd);
            if (pd == null) return;
            await Manipulation.MakeWindowBorderless(pd, _form, hWnd, screen.Bounds, favDetails ?? Favorite.FromWindow(pd), explicitPlacement: favDetails == null);
        }

        /// <summary>
        ///     remove the menu, resize the window, remove border, and maximize
        /// </summary>
        public async Task RemoveBorder_ToSpecificRect(IntPtr hWnd, Rectangle targetFrame, Favorite favDetails = null,
            bool overrideTimeout = false)
        {
            if (favDetails != null && favDetails.DelayBorderless && overrideTimeout == false)
            {
                //Wait 10 seconds before removing the border.
                var task = new Task(async () => await RemoveBorder_ToSpecificRect(hWnd, targetFrame, favDetails, true));
                task.Wait(TimeSpan.FromSeconds(10));
            }
            var pd = FromHandle(hWnd);
            if (pd == null) return;
            await Manipulation.MakeWindowBorderless(pd, _form, hWnd, targetFrame, favDetails ?? Favorite.FromWindow(pd), explicitPlacement: favDetails == null);
        }

        /// <summary>
        ///     Handle a removed process
        /// </summary>
        /// <param name="pd"></param>
        private void HandlePrunedProcess(ProcessDetails pd)
        {
            // If we made this process borderless at some point, then check for a favorite that matches and undo
            // some stuff to Windows.
            foreach (var fav in Config.Instance.Favorites)
            {
                if (fav.Matches(pd))
                {
                    fav.IsRunning = false;
                    if (fav.HideWindowsTaskbar)
                    {
                        Manipulation.ToggleWindowsTaskbarVisibility(Boolstate.True);
                    }
                    if (fav.HideMouseCursor)
                    {
                        Manipulation.ToggleMouseCursorVisibility(_form, Boolstate.True);
                    }
                }
            }
        }

        private ProcessDetails[] UpdateProcesses(bool refreshLabels = false)
        {
            lock (_updateLock)
            {
                if (_callback == null) return Array.Empty<ProcessDetails>();
                var visibleWindows = Native.EnumerateApplicationWindows();
                foreach (var window in _windows.Values.ToArray())
                {
                    if (!visibleWindows.Contains(window.TrackedWindow) || window.WindowHandle == IntPtr.Zero ||
                        Config.Instance.IsHidden(window.BinaryName))
                    {
                        _windows.Remove(window.TrackedWindow);
                        _callback(window, true);
                        if (window.MadeBorderless) HandlePrunedProcess(window);
                        continue;
                    }

                    var caption = Native.ReadWindowCaption(window.TrackedWindow);
                    if (refreshLabels || caption != window.WindowTitle)
                    {
                        window.WindowTitle = caption;
                        _callback(window, true);
                        _callback(window, false);
                    }
                    visibleWindows.Remove(window.TrackedWindow);
                }

                foreach (var hwnd in visibleWindows)
                {
                    Native.GetWindowThreadProcessId(hwnd, out var pid);
                    if (pid == 0 || pid.ToString() == Environment.GetEnvironmentVariable("AMM_HOST_PID")) continue;
                    try
                    {
                        var process = Process.GetProcessById((int)pid);
                        if (Config.Instance.IsHidden(process.ProcessName))
                        {
                            process.Dispose();
                            continue;
                        }
                        var window = new ProcessDetails(process, hwnd) { Manageable = true };
                        if (window.WindowHandle == IntPtr.Zero)
                        {
                            process.Dispose();
                            continue;
                        }
                        _windows.Add(hwnd, window);
                        _callback(window, false);
                    }
                    catch (ArgumentException)
                    {
                        // The process exited during enumeration.
                    }
                    catch (InvalidOperationException)
                    {
                        // The process exited before its details could be read.
                    }
                }
                return _windows.Values.ToArray();
            }
        }
    }
}
