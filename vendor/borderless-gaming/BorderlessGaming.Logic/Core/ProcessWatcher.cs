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
        public enum WindowChange { Added, Updated, Removed }

        private Action<ProcessDetails, WindowChange> _callback;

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

        public void Start(Action<ProcessDetails, WindowChange> callback)
        {
            _callback = callback;
            _watcherToken = new CancellationTokenSource();
            Task.Factory.StartNew(Watch, _watcherToken.Token, TaskCreationOptions.LongRunning, TaskScheduler.Default);
        }

        private async void Watch()
        {
            var firstSeen = new Dictionary<(ProcessDetails Window, Favorite Rule), long>();
            while (!_watcherToken.IsCancellationRequested)
            {
                var windows = UpdateProcesses();
                var activeDelays = new HashSet<(ProcessDetails Window, Favorite Rule)>();
                if (AutoHandleFavorites)
                {
                    // check favorites against the cache
                    foreach (var pd in windows)
                    {
                        try
                        {
                            foreach (var favProcess in Config.Instance.Favorites.ToArray())
                            {

                                if (favProcess.Matches(pd))
                                {
                                    if (pd.WindowHandle == IntPtr.Zero) continue;
                                    favProcess.IsRunning = true;
                                    favProcess.RunningId = pd.Proc.Id;
                                    if (favProcess.DelayBorderless)
                                    {
                                        var key = (pd, favProcess);
                                        activeDelays.Add(key);
                                        if (!firstSeen.TryGetValue(key, out var started))
                                        {
                                            started = Stopwatch.GetTimestamp();
                                            firstSeen.Add(key, started);
                                        }
                                        if (Stopwatch.GetTimestamp() - started < 10L * Stopwatch.Frequency)
                                            continue;
                                    }
                                    if (FromHandle(pd.TrackedWindow) == pd && pd.WindowHandle != IntPtr.Zero)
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
                foreach (var key in firstSeen.Keys.ToArray())
                    if (!activeDelays.Contains(key)) firstSeen.Remove(key);
                await Task.Delay(TimeSpan.FromSeconds((Config.Instance.AppSettings.SlowWindowDetection ? 10 : 3)));
            }
        }

        /// <summary>
        ///     remove the menu, resize the window, remove border, and maximize
        /// </summary>
        public async Task RemoveBorder(ProcessDetails pd, Favorite favDetails = null)
        {

            // If a Favorite screen exists, use the Rect from that, instead
            if (favDetails?.FavScreen != null)
            {
                await RemoveBorder_ToSpecificRect(pd, PRectangle.ToRectangle(favDetails.FavScreen), favDetails);
                return;
            }
            await Manipulation.MakeWindowBorderless(pd, _form, pd.WindowHandle, new Rectangle(), favDetails ?? Favorite.FromWindow(pd));
        }

        /// <summary>
        ///     remove the menu, resize the window, remove border, and maximize
        /// </summary>
        public async Task RemoveBorder_ToSpecificScreen(IntPtr hWnd, Screen screen, Favorite favDetails = null)
        {

            var pd = FromHandle(hWnd);
            if (pd == null) return;
            await Manipulation.MakeWindowBorderless(pd, _form, hWnd, screen.Bounds, favDetails ?? Favorite.FromWindow(pd), explicitPlacement: favDetails == null);
        }

        /// <summary>
        ///     remove the menu, resize the window, remove border, and maximize
        /// </summary>
        public async Task RemoveBorder_ToSpecificRect(IntPtr hWnd, Rectangle targetFrame, Favorite favDetails = null)
        {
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
                        _callback(window, WindowChange.Removed);
                        if (window.MadeBorderless) HandlePrunedProcess(window);
                        continue;
                    }

                    var caption = Native.ReadWindowCaption(window.TrackedWindow);
                    if (refreshLabels || caption != window.WindowTitle)
                    {
                        window.WindowTitle = caption;
                        _callback(window, WindowChange.Updated);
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
                        _callback(window, WindowChange.Added);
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
