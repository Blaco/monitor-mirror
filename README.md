<p align="center">
  <img src="mirror.ico" width="96" alt="Active Monitor Mirror icon">
</p>

<h1 align="center">Active Monitor Mirror</h1>

Mirror a monitor or desktop region to another display or a floating window. Active Monitor Mirror uses Direct3D 11 and DXGI Desktop Duplication for GPU capture and scaling. The Borderless Gaming tab lets you manage application windows and favorites independently of mirroring.

**Requirements** · 64-bit Windows 10 or 11 with .NET Framework 4.8 for Borderless Gaming. Use extended displays for a dedicated mirror monitor.

![Mirror Setup showing the Mirroring, Magnifier, and Borderless Gaming tabs](setup-window-preview.png)

## Mirroring

Choose a fixed source and draw or enter the region to mirror. Use **Follow Mouse** to mirror whichever source display contains the pointer. The target preview lets you position and size the image. **Identify monitors** shows which physical displays correspond to the Setup list.

| Control | Behavior |
| --- | --- |
| **Black background** | Fill the rest of the target display with black in fixed-source mode. |
| **Lock cursor to active screens** | Follow Mouse and full-display mirrors lock automatically. The checkbox is editable for a fixed source with a partial target and Black background off. Floating mode leaves the cursor free. Pause mirroring to access the target desktop. |
| **Keep windows off mirror monitor** | Move ordinary application windows away from the dedicated mirror display while mirroring. |
| **Floating window** | Show the mirror in a movable, resizable window. |
| **Show cursor** | Draw the pointer on the mirrored output. |
| **Rotation / Flip X / Flip Y** | Adjust the image orientation in fixed-source mode. |
| **FPS limit / V-Sync / Low latency** | Tune presentation. An FPS limit of **0** is uncapped. |
| **Log to file** | Write diagnostics to **mirror.log**. |

The tray lets you pause or resume mirroring, open Setup on the pointer's display, and view performance diagnostics. When the pointer is on the active mirror's dedicated target, Setup opens on a source display. Launching a replacement copy prompts for the Setup display before closing the running copy, then starts with mirroring paused. Choose **Save & Start** or resume from the tray.

## Magnifier

The **Magnifier** tab adds a cursor-following lens to the mirrored output. Choose always-on, toggle, or hold activation. The default hotkey is **Alt+Shift+M**.

Adjust the shape, dimensions, and zoom (125%–800%), plus border color, thickness, and edge blur. **Sharp pixels** uses nearest-neighbor sampling.

## Borderless Gaming

The **Borderless Gaming** tab embeds the 9.6.0 WinForms application with its application and favorite lists, context menus, Options, and Tools. Changes take effect as you make them.

- Right-click an application to make it borderless, choose a display, or add it to Favorites.
- Right-click a favorite to choose its display and adjust its window behavior. Display menus use the same monitor names as Mirroring Setup.
- Use the **Borderless Gaming** submenu in the Mirror tray to open the tab, apply or restore borderless windows, pause automatic favorites, or access Options and Tools. Favorites continue processing when Setup closes.

## Settings

- **mirror.cfg** stores mirroring and magnifier settings beside **mirror.exe**. Use **Import** or **Export** in Setup to load or save them.
- **borderless.cfg** stores Borderless Gaming favorites and preferences beside **mirror.exe**. If the file is missing, Mirror copies the previous Borderless configuration from Roaming AppData when available.

## Build

Install MSYS2 UCRT64 and Visual Studio MSBuild with the .NET Framework 4.8 targeting pack. In the MSYS2 UCRT64 terminal, install the C++17 compiler and resource tools.

```sh
pacman -S --needed mingw-w64-ucrt-x86_64-gcc mingw-w64-ucrt-x86_64-binutils
```

Add `C:\msys64\ucrt64\bin` to `PATH`, then run `build.bat` from a Windows command prompt in the repository folder. The build restores protobuf-net from NuGet for Borderless Gaming settings and produces a single `mirror.exe` with the WinForms worker embedded. Mirror extracts the worker to a temporary directory at launch.

## Credits and licenses

Active Monitor Mirror continues [Monitor Mirror by finaea](https://github.com/finaea/monitor-mirror) under the [MIT License](LICENSE). The embedded Borderless Gaming source is covered by its [GPLv2 license](vendor/borderless-gaming/LICENSE).
