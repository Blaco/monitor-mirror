<p align="center">
  <img src="mirror.ico" width="96" alt="Active Monitor Mirror icon">
</p>

<h1 align="center">Active Monitor Mirror</h1>

<p align="center">
  A low-latency Windows monitor mirroring tool with automatic source switching,<br>
  target-monitor guardrails, a cursor-following magnifier, and an integrated Borderless Gaming tab.
</p>

> **Windows 10 / 11 only** (64-bit). Use extended displays for a dedicated mirror monitor. The Borderless Gaming tab requires .NET Framework 4.8.

---

## What it's for

Active Monitor Mirror is a continuation of [Monitor Mirror by finaea](https://github.com/finaea/monitor-mirror).

It mirrors a desktop region or an entire monitor onto another display or a floating window using Direct3D 11 and DXGI Desktop Duplication. It can also automatically switch the mirrored source based on the mouse position, which makes it useful for a dedicated preview or mirror monitor that follows the active screen.

## The setup window

![Setup window on the borderless branch](./setup-window-preview.png)

## Key features

- ⚡ **Native GPU mirroring** — Direct3D 11 and DXGI Desktop Duplication with GPU scaling and no video encoding.
- 🖥️ **Fixed source or Follow Mouse** — mirror a selected monitor region, or automatically mirror whichever non-target display contains the cursor.
- 🔍 **Magnifier tab** — magnify a configurable area around the cursor on the mirrored output, using the original source texture for better readability after downscaling.
- 🎮 **Borderless Gaming tab** lets you make application windows borderless, choose a destination display, and configure favorites from Setup or the tray.
- 🪟 **Floating window mode** — mirror into a movable, resizable window instead of a dedicated output display.
- 🧷 **Target monitor guardrails** — optionally keep the cursor and normal application windows off the mirror monitor while mirroring is active.
- 🎚️ **Display controls** — FPS limit, V-Sync, low latency mode, cursor visibility, rotation, Flip X / Flip Y, and black background.
- 🪪 **Monitor identification** — identify monitors from the setup window and save selections using hardware identifiers where available.
- 🌗 **Windows theme-aware UI** — setup window follows the active Windows light/dark theme and accent color.
- 📌 **Tray operation** — pause/resume, open or move Setup to the pointer's display, and view performance diagnostics. A replacement launch asks where to open Setup before closing the running copy. Mirroring stays paused until **Save & Start** or until enabled from the tray.

---

## Build

Build with a MinGW-w64 C++17 toolchain, such as **MSYS2 UCRT64**, and Visual Studio MSBuild with the .NET Framework 4.8 targeting pack. The build restores protobuf-net from NuGet for Borderless Gaming settings.

Install the compiler and resource tools in the MSYS2 UCRT64 terminal:

```sh
pacman -S --needed mingw-w64-ucrt-x86_64-gcc mingw-w64-ucrt-x86_64-binutils
```

Add `C:\msys64\ucrt64\bin` to `PATH`, open a Windows command prompt in the repository folder, and run:

```bat
build.bat
```

The build produces a single `mirror.exe` with the Borderless Gaming worker embedded. Mirror extracts the worker to a temporary directory at launch. The first launch opens Setup.

## Mirroring options

| Option | Description |
|---|---|
| **FPS** | Fixed-source frame-rate limit. `0` means uncapped. |
| **V-Sync** | Synchronize presentation with the target monitor refresh rate. Off by default. |
| **Low latency** | Prefer the newest frame and skip unchanged-frame presentation work. Off by default. |
| **Show cursor** | Draw the mouse pointer on the mirrored output. |
| **Black background** | Fill the rest of the target display with black in fixed-source mode. |
| **Rotation / Flip X / Flip Y** | Control mirrored image orientation in fixed-source mode. |
| **Lock cursor to active screens** | Follow Mouse and full-display mirrors lock automatically. The checkbox is editable for a fixed source with a partial target and Black background off. Floating mode leaves the cursor free. Pause mirroring to access the target desktop. |
| **Keep windows off mirror monitor** | Relocate ordinary application windows away from the mirror monitor. |
| **Floating window** | Show the mirror in a separate window instead of on a dedicated target monitor. |
| **Log to file** | Write diagnostic output to `mirror.log`. |

After an unexpected pause or desktop refresh, right-click the tray icon and select **Export recent log to Desktop…**. The export includes recent Windows notifications, capture and recovery events, and frame activity. It works with **Log to file** off.

### NVIDIA background frame limit

If the mirror gets choppy when you switch away from Setup or close it, NVIDIA's **Background Application Max Frame Rate** may be capping `mirror.exe`. Mirror usually runs in the background while you work in another app.

1. In **NVIDIA Control Panel**, open **Manage 3D settings → Program Settings**.
2. Select **Active Monitor Mirror**, or use **Add → Browse** to select the `mirror.exe` you run.
3. Set **Background Application Max Frame Rate** to **Off** for Mirror and click **Apply**.
4. Quit Mirror from the tray and relaunch it. If you use both builds or move the executable, check the profile for each executable path.

This per-program setting preserves your global frame limit. You can also enable **Low latency** in Mirror to skip submitting unchanged frames. Mirror's own settings cannot override the driver cap.


## Magnifier

The Magnifier tab adds a configurable lens on the mirrored output only.

- **Activation modes:** always on, toggle hotkey, or hold hotkey.
- **Default shortcut:** `Alt+Shift+M`.
- **Shapes:** ellipse, rectangle, or rounded rectangle.
- **Size controls:** independent lens width and height.
- **Magnification:** 125% to 800%.
- **Border:** adjustable thickness and RGB color picker.
- **Edge blur:** feather the lens edge from 0 to 64 pixels.
- **Sampling:** optional sharp-pixel mode for nearest-neighbor magnification.

## Borderless Gaming

The **Borderless Gaming** tab embeds the 9.6.0 WinForms application with its application and favorite lists, context menus, Options, and Tools. Changes take effect as you make them.

- Right-click an application to make it borderless, choose a display, or add it to Favorites.
- Right-click a favorite to choose its display and adjust its window behavior. Display menus use the same monitor names as Mirroring Setup.
- Use the **Borderless Gaming** submenu in the Mirror tray to open the tab, apply or restore borderless windows, pause automatic favorites, or access Options and Tools. Favorites continue processing when Setup closes.

## Configuration

Settings are stored in `mirror.cfg` beside the executable. Use **Import** and **Export** in the setup window to load or save configurations.

Borderless Gaming stores favorites and preferences in `borderless.cfg` beside the executable. If that file is missing, Mirror copies the previous Borderless configuration from Roaming AppData when available.

If Setup is opened while mirroring is active, the stream continues until new settings are applied.

## Project layout

The native C++ mirroring application and build script are at the repository root. The embedded Borderless Gaming 9.6.0 WinForms source is under [vendor/borderless-gaming](vendor/borderless-gaming).

## License

[MIT](LICENSE). Original project by [finaea](https://github.com/finaea/monitor-mirror).

Borderless Gaming 9.6.0 is licensed under the [GNU General Public License, version 2 (GPLv2)](vendor/borderless-gaming/LICENSE).
