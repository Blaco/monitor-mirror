#include "borderless_host.h"
#include <objbase.h>
#include <filesystem>
#include <fstream>
#include <stdexcept>
#include <string>
#include <vector>

namespace BorderlessHost {
namespace fs = std::filesystem;
static HWND controller, panel;
static HANDLE process;
static bool startupLaunch, reopening;
static DWORD processId;
static fs::path directory;
static std::vector<fs::path> extracted;
static constexpr UINT commandMessage = WM_APP + 76;

static void unpack() {
    GUID guid{};
    if (FAILED(CoCreateGuid(&guid))) throw std::runtime_error("GUID");
    wchar_t name[40]{};
    StringFromGUID2(guid,name,40);
    auto root=fs::temp_directory_path() / (std::wstring(L"ActiveMonitorMirror-")+name);
    if (!fs::create_directory(root)) throw std::runtime_error("temporary directory");
    directory=root;
    HMODULE module=GetModuleHandleW(nullptr);
    HRSRC resource=FindResourceW(module,MAKEINTRESOURCEW(301),MAKEINTRESOURCEW(10));
    const BYTE* data=static_cast<const BYTE*>(LockResource(LoadResource(module,resource)));
    size_t remaining=SizeofResource(module,resource);
    if (!data || !remaining) throw std::runtime_error("missing payload");
    auto length=[&]() {
        DWORD size;
        if (remaining<sizeof size) throw std::runtime_error("payload length");
        memcpy(&size,data,sizeof size);
        data+=sizeof size;
        remaining-=sizeof size;
        if (size>remaining) throw std::runtime_error("payload bounds");
        return size;
    };
    while (remaining) {
        DWORD size=length();
        if (!size || size%sizeof(wchar_t)) throw std::runtime_error("filename");
        std::wstring name(size/sizeof(wchar_t),0);
        memcpy(name.data(),data,size);
        data+=size;
        remaining-=size;
        fs::path relative(name);
        if (relative.has_root_path()) throw std::runtime_error("absolute entry");
        for (const auto& part:relative) if (part==L"..") throw std::runtime_error("invalid entry");
        auto file=root/relative;
        fs::create_directories(file.parent_path());
        size=length();
        std::ofstream out(file,std::ios::binary);
        extracted.push_back(file);
        out.write(reinterpret_cast<const char*>(data),size);
        out.close();
        if (!out) throw std::runtime_error("write");
        data+=size;
        remaining-=size;
    }
}

static void launch() {
    wchar_t exe[32768]{};
    GetModuleFileNameW(nullptr,exe,32768);
    auto worker=directory/L"BorderlessGaming.exe";
    std::wstring cmd=L"\""+worker.wstring()+L"\" "+std::to_wstring(GetCurrentProcessId())+L" "+
        std::to_wstring(reinterpret_cast<UINT_PTR>(panel))+L" \""+exe+L"\"";
    cmd+=startupLaunch?L" startup":L" tray";
    startupLaunch=false;
    STARTUPINFOW si{sizeof si};
    PROCESS_INFORMATION pi{};
    if (!CreateProcessW(worker.c_str(),cmd.data(),nullptr,nullptr,FALSE,0,nullptr,directory.c_str(),&si,&pi)) {
        SetWindowTextW(panel,L"Could not start Borderless Gaming. Check that .NET Framework 4.8 is installed.");
        return;
    }
    CloseHandle(pi.hThread);
    process=pi.hProcess;
    processId=pi.dwProcessId;
    SetWindowTextW(panel,L"Opening Borderless Gaming...");
}

void Start(HWND owner,bool atLogin) {
    startupLaunch=atLogin;
    controller=owner;
    panel=CreateWindowExW(WS_EX_CONTROLPARENT,L"STATIC",nullptr,WS_CHILD|WS_CLIPCHILDREN|SS_CENTER,
                          0,0,860,480,owner,nullptr,GetModuleHandleW(nullptr),nullptr);
    if (!panel) return;
    try { unpack(); launch(); }
    catch (const std::exception&) { SetWindowTextW(panel,L"Could not unpack Borderless Gaming."); }
}

static HWND form() {
    HWND child=GetWindow(panel,GW_CHILD);
    DWORD pid=0;
    if (child) GetWindowThreadProcessId(child,&pid);
    return pid==processId?child:nullptr;
}

void Poll() {
    DWORD status;
    if (!process || !GetExitCodeProcess(process,&status) || status==STILL_ACTIVE) return;
    CloseHandle(process);
    process=nullptr;
    if (status==71 || reopening) { reopening=false; launch(); } // language change
    else SetWindowTextW(panel,L"Borderless Gaming has closed. Reopen the tab to restart it.");
}

void ShowPage(HWND setup,int x,int y,int width,int height) {
    if (!panel) return;
    SetParent(panel,setup);
    SetWindowPos(panel,HWND_TOP,x,y,width,height,SWP_NOACTIVATE|SWP_SHOWWINDOW);
    PostMessageW(controller,RetryMessage,0,0);
}
void HidePage(HWND setup) {
    if (panel && GetParent(panel)==setup) {
        ShowWindow(panel,SW_HIDE);
        SetParent(panel,controller);
    }
}

void AddTrayMenu(HMENU menu) {
    HMENU gaming=CreatePopupMenu();
    AppendMenuW(gaming,MF_STRING,OpenTab,L"Open Borderless Gaming tab...");
    AppendMenuW(gaming,MF_SEPARATOR,0,nullptr);
    UINT flags=MF_STRING|(form()?MF_ENABLED:MF_GRAYED);
    const wchar_t* labels[]={L"Make borderless on current display...",L"Make borderless on display...",
        L"Restore all borderless windows",L"Pause automatic favorites",L"Options...",L"Tools..."};
    for (UINT i=0;i<6;++i) AppendMenuW(gaming,flags|((i==3 && GetPropW(form(),L"AMM.Paused"))?MF_CHECKED:0),
                                        OpenTab+i+1,labels[i]);
    AppendMenuW(menu,MF_POPUP,reinterpret_cast<UINT_PTR>(gaming),L"Borderless Gaming");
}
bool TrayCommand(UINT id) {
    if (id<OpenTab+1 || id>OpenTab+6) return false;
    if (HWND child=form()) {
        AllowSetForegroundWindow(processId);
        PostMessageW(child,commandMessage,id-OpenTab,0);
    }
    return true;
}

bool ClosePage() {
    if (HWND child=form()) {
        DWORD_PTR hidden=0;
        if (!SendMessageTimeoutW(child,commandMessage,8,0,SMTO_ABORTIFHUNG,500,&hidden) || hidden)
            return false;
        if (GetPropW(child,L"AMM.CloseToTray") && !GetPropW(child,L"AMM.HideTips"))
            PostMessageW(controller,TrayTipMessage,0,0);
        PostMessageW(child,commandMessage,7,0);
    }
    return true;
}

void Retry() {
    Poll();
    if (!process && !directory.empty()) launch();
    else if (process && form() && GetPropW(form(),L"AMM.Closing")) reopening=true;
}

void Stop() {
    if (process) {
        bool requested=false;
        // Dispatch sent messages while the cross-thread child tears down.
        DWORD start=GetTickCount();
        while (GetTickCount()-start<3000 && MsgWaitForMultipleObjects(1,&process,FALSE,100,QS_SENDMESSAGE)!=WAIT_OBJECT_0) {
            if (!requested) if (HWND child=form()) requested=PostMessageW(child,commandMessage,0,0)!=FALSE;
            MSG msg;
            PeekMessageW(&msg,nullptr,0,0,PM_NOREMOVE);
        }
        bool exited=WaitForSingleObject(process,0)==WAIT_OBJECT_0;
        CloseHandle(process);
        process=nullptr;
        if (!exited) return; // its parent-process watcher also handles an abrupt exit
    }
    std::error_code ec;
    for (const auto& path:extracted) {
        fs::remove(path,ec);
        if (path.parent_path()!=directory) fs::remove(path.parent_path(),ec);
    }
    if (!directory.empty()) fs::remove(directory,ec);
}
}
