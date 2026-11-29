#pragma once
#include <windows.h>

namespace BorderlessHost {
constexpr UINT OpenTab = 4100;
constexpr UINT RetryMessage = WM_APP + 77;
void Start(HWND controller);
void Stop();
void Poll();
void Retry();
void RefreshMonitorLabels();
void ShowPage(HWND setup, int x, int y, int width, int height);
void HidePage(HWND setup);
void AddTrayMenu(HMENU menu);
bool TrayCommand(UINT id);
}
