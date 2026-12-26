#define NOMINMAX
#include <windows.h>
#include <commctrl.h>
#include <uxtheme.h>
#include <shellapi.h>
#include <algorithm>
#include <cmath>
#include <string>
#include <vector>
using std::wstring;
using std::to_wstring;

namespace {
constexpr int Width=432, Height=376, TrayMsg=WM_APP+8, Wake=WM_APP+9;
const wchar_t* RunKey=L"Software\\Microsoft\\Windows\\CurrentVersion\\Run";
const wchar_t* statuses[]={L"Waiting for a flight",L"Connected to MSFS 2024",L"Smoothing is on",L"Flight paused",L"Paused, will resume",L"Waiting for camera",L"Camera is in use"};
enum Action { Power=20, Settings, Change, Back, Reset, DefaultKey, Cancel, Open, Quit, Startup, InTray, Status, Shortcut, Hint, Prompt };
int* v;
int (*call)(HWND,int);
HWND win;
bool dark=false;
HBRUSH nightBrush;
HBRUSH background(){return dark?nightBrush:GetSysColorBrush(COLOR_BTNFACE);}
LRESULT colors(HDC dc){
    SetTextColor(dc,dark?RGB(248,248,248):GetSysColor(COLOR_BTNTEXT));
    SetBkColor(dc,dark?RGB(32,32,32):GetSysColor(COLOR_BTNFACE));
    return (LRESULT)background();
}
int state=1,page=0,dpi=96;
bool keyReady=true,preview=false,ending=false,busy=false;
UINT taskbar;
HICON logo,lit;
HFONT font,primary;
NOTIFYICONDATAW tray{};
bool armed(){return state==2||state==4||state==5;}
bool enabled(){return state==1||armed();}
int unit(int n){return MulDiv(n,dpi,96);}
HWND item(int id){return GetDlgItem(win,id);}
void text(int id,const wstring& s){SetWindowText(item(id),s.c_str());}
wstring keyText(){
    wchar_t name[72]={};int k=v[11]&65535;
    int scan=MapVirtualKeyW(k,MAPVK_VK_TO_VSC_EX);
    GetKeyNameTextW(((scan&255)<<16)|((scan&0xff00)?1<<24:0),name,72);
    wstring s;
    if(v[11]&0x20000)s+=L"Ctrl + ";
    if(v[11]&0x40000)s+=L"Alt + ";
    if(v[11]&0x10000)s+=L"Shift + ";
    return s+(name[0]?name:L"Key");
}
HWND add(const wchar_t* type,const wchar_t* caption,int id,DWORD style,int x,int y,int w,int h){
    auto c=CreateWindowEx(0,type,caption,WS_CHILD|WS_VISIBLE|style,unit(x),unit(y),unit(w),unit(h),win,(HMENU)(INT_PTR)id,GetModuleHandle(nullptr),nullptr);
    if(dark)SetWindowTheme(c,L"DarkMode_Explorer",nullptr);
    SendMessage(c,WM_SETFONT,(WPARAM)font,TRUE);
    return c;
}
void label(const wchar_t* caption,int x,int y,int w,int id=-1,DWORD flags=SS_LEFT){
    add(L"STATIC",caption,id,flags|SS_CENTERIMAGE|SS_NOPREFIX,x,y,w,24);
}
void button(int id,const wchar_t* caption,int x,int y,int w){
    add(L"BUTTON",caption,id,BS_PUSHBUTTON|WS_TABSTOP,x,y,w,30);
}
void group(const wchar_t* caption,int y,int h){
    HWND frame=add(L"BUTTON",caption,-1,BS_GROUPBOX|WS_GROUP,16,y,400,h);
    if(dark)SetWindowTheme(frame,L"",L"");
}
void check(int id,const wchar_t* caption,int x,int y,int w){
    auto c=add(L"BUTTON",caption,100+id,BS_AUTOCHECKBOX|WS_TABSTOP,x,y,w,24);
    SendMessage(c,BM_SETCHECK,v[id],0);
}
void number(int id){text(200+id,to_wstring(v[id])+(id==5?L" ms":L"%"));}
void slider(int id,const wchar_t* caption,int y){
    label(caption,30,y,104);
    auto c=add(TRACKBAR_CLASS,caption,100+id,WS_TABSTOP|TBS_NOTICKS|TBS_HORZ,132,y+1,207,24);
    SendMessage(c,TBM_SETRANGE,TRUE,MAKELONG(id==5?50:0,id==5?600:id>=2?200:100));
    SendMessage(c,TBM_SETPOS,TRUE,v[id]);
    SendMessage(c,TBM_SETLINESIZE,0,id==5?10:1);
    label(L"",342,y,58,200+id,SS_RIGHT);number(id);
}
void synchronize(){
    if(page)return;
    text(Status,statuses[state]);
    text(Power,armed()?L"Turn off smoothing":L"Turn on smoothing");
    EnableWindow(item(Power),enabled());
    text(Shortcut,keyReady?keyText():L"Unavailable");
    text(Hint,v[12]?L"Could not save settings.":v[10]?L"Closing keeps the app in the system tray.":L"Closing exits Soft Horizon.");
}
void layout(int next){
    page=next;
    bool visible=IsWindowVisible(win);
    if(visible)SendMessage(win,WM_SETREDRAW,FALSE,0);
    while(HWND c=GetWindow(win,GW_CHILD))DestroyWindow(c);
    if(font)DeleteObject(font);
    if(primary)DeleteObject(primary);
    primary=CreateFont(-unit(16),0,0,0,FW_BOLD,FALSE,FALSE,FALSE,DEFAULT_CHARSET,0,0,CLEARTYPE_QUALITY,0,L"Segoe UI");
    font=CreateFont(-unit(14),0,0,0,FW_NORMAL,FALSE,FALSE,FALSE,DEFAULT_CHARSET,0,0,CLEARTYPE_QUALITY,0,L"Segoe UI");
    if(page==0){
        label(L"",18,22,200,Status);
        auto power=add(L"BUTTON",L"",Power,BS_DEFPUSHBUTTON|WS_TABSTOP,219,13,197,42);
        SendMessage(power,WM_SETFONT,(WPARAM)primary,TRUE);
        group(L"Camera smoothing",64,140);
        slider(0,L"Strength",93);slider(1,L"Small bumps",132);
        label(L"Raise Small bumps to soften quick vibrations.",30,169,374);
        group(L"Keyboard shortcut",218,76);
        label(L"",30,248,234,Shortcut);button(Change,L"Change…",284,245,116);
        button(Settings,L"Fine tuning…",16,314,121);
        label(L"",16,348,400,Hint);
        synchronize();
    }else if(page==1){
        group(L"Fine tuning",12,201);
        slider(2,L"Pitch",40);slider(3,L"Roll",77);slider(4,L"Yaw",114);slider(5,L"Response",151);
        label(L"100% uses the main strength setting.",30,181,374);
        group(L"Camera direction",223,88);
        check(6,L"Reverse pitch",30,246,123);check(7,L"Reverse roll",160,246,120);check(8,L"Reverse yaw",286,246,119);
        check(9,L"Swap roll and yaw",30,276,246);
        button(Reset,L"Reset fine tuning",16,329,155);button(Back,L"Done",307,329,109);
    }else{
        group(L"Change keyboard shortcut",16,170);
        label(L"Press your new shortcut.",30,48,370,Prompt);
        label(L"Hold Ctrl, Alt or Shift and press another key.",30,86,370);
        label(L"You can also use a function key on its own.",30,111,370);
        label(L"Press Esc to cancel.",30,145,370);
        button(DefaultKey,L"Use Ctrl + Alt + F12",16,203,188);button(Cancel,L"Cancel",307,203,109);
    }
    if(visible)SendMessage(win,WM_SETREDRAW,TRUE,0);
    RedrawWindow(win,nullptr,nullptr,RDW_INVALIDATE|RDW_ALLCHILDREN|RDW_ERASE);
}
}
#include <dwmapi.h>
#include <gdiplus.h>
#include <windows.ui.viewmanagement.h>
#include <wrl.h>
#include <wrl/wrappers/corewrappers.h>
namespace {
bool contrast=false;
COLORREF accent;
void updateAccent(){
    using namespace ABI::Windows::UI::ViewManagement;
    using namespace Microsoft::WRL;
    ComPtr<IInspectable> instance;
    ComPtr<IUISettings3> ui;
    ABI::Windows::UI::Color c{};
    accent=dark?RGB(96,205,255):RGB(0,95,184);
    if(SUCCEEDED(RoActivateInstance(Wrappers::HStringReference(RuntimeClass_Windows_UI_ViewManagement_UISettings).Get(), &instance))
        && SUCCEEDED(instance.As(&ui))
        && SUCCEEDED(ui->GetColorValue(dark?UIColorType_AccentLight2:UIColorType_AccentDark1,&c)))
        {
        // Some custom Windows palettes give the thumb and its outer ring nearly identical colors.
        auto linear=[](double x){x/=255;return x<=.04045?x/12.92:std::pow((x+.055)/1.055,2.4);};
        double luminance=.2126*linear(c.R)+.7152*linear(c.G)+.0722*linear(c.B);
        double ratio=dark?(luminance+.05)/(linear(69)+.05):1.05/(luminance+.05);
        if(ratio>=3.0)accent=RGB(c.R,c.G,c.B);
    }
}
// Match WinUI Slider_themeresources while retaining the native trackbar's input and accessibility.
LRESULT drawSlider(NMCUSTOMDRAW& info){
    using namespace Gdiplus;
    HWND bar=info.hdr.hwndFrom;
    if(contrast||info.dwDrawStage!=CDDS_PREPAINT)return CDRF_DODEFAULT;
    RECT bounds{},thumb{},channel{};
    GetClientRect(bar,&bounds);
    SendMessage(bar,TBM_GETTHUMBRECT,0,(LPARAM)&thumb);
    SendMessage(bar,TBM_GETCHANNELRECT,0,(LPARAM)&channel);
    POINT pt;GetCursorPos(&pt);ScreenToClient(bar,&pt);
    bool pressed=GetCapture()==bar,hot=PtInRect(&bounds,pt);
    auto fill=Color(pressed?204:hot?230:255,GetRValue(accent),GetGValue(accent),GetBValue(accent));
    auto unused=dark?Color(139,255,255,255):Color(114,0,0,0);
    float cx=(thumb.left+thumb.right)*.5f,cy=bounds.bottom*.5f;
    float dp=dpi/96.f,outer=9*dp,inner=(pressed?5:hot?7:6)*dp;
    float left=std::max(outer,channel.left*1.f),right=std::min(bounds.right-outer,channel.right*1.f);
    FillRect(info.hdc,&bounds,background());
    {
        Graphics g(info.hdc);g.SetSmoothingMode(SmoothingModeAntiAlias);
        Pen track(unused,4*dp),value(fill,4*dp);
        track.SetEndCap(LineCapRound);value.SetStartCap(LineCapRound);
        if(cx<right)g.DrawLine(&track,cx,cy,right,cy);
        if(cx>left)g.DrawLine(&value,left,cy,cx,cy);
        SolidBrush edge(dark?Color(255,89,89,89):Color(255,185,185,185));
        SolidBrush ring(dark?Color(255,69,69,69):Color(255,255,255,255)),dot(fill);
        g.FillEllipse(&edge,cx-outer-1,cy-outer-1,2*outer+2,2*outer+2);
        g.FillEllipse(&ring,cx-outer,cy-outer,2*outer,2*outer);
        g.FillEllipse(&dot,cx-inner,cy-inner,2*inner,2*inner);
    }
    if(GetFocus()==bar&&!(SendMessage(bar,WM_QUERYUISTATE,0,0)&UISF_HIDEFOCUS))DrawFocusRect(info.hdc,&bounds);
    return CDRF_SKIPDEFAULT;
}
void theme(){
    DWORD light=1,size=sizeof(light);
    RegGetValue(HKEY_CURRENT_USER,L"Software\\Microsoft\\Windows\\CurrentVersion\\Themes\\Personalize",L"AppsUseLightTheme",RRF_RT_REG_DWORD,nullptr,&light,&size);
    HIGHCONTRAST hc={sizeof(hc)};
    SystemParametersInfo(SPI_GETHIGHCONTRAST,sizeof(hc),&hc,0);
    contrast=hc.dwFlags&HCF_HIGHCONTRASTON;
    dark=!light && !contrast;updateAccent();
    BOOL frame=dark;
    DwmSetWindowAttribute(win,20,&frame,sizeof(frame));
}
void trayUpdate(DWORD cmd=NIM_MODIFY){
    if(preview)return;
    tray.hIcon=state==2?lit:logo;
    wstring title=L"Soft Horizon: ";title+=statuses[state];
    wcscpy_s(tray.szTip,title.c_str());
    Shell_NotifyIcon(cmd,&tray);
}
void tick(int cmd=0){
    if(busy||ending)return;
    busy=true;
    int next=call(win,cmd);
    if(next!=state||cmd){
        state=next;synchronize();trayUpdate();
    }
    busy=false;
}
bool bind(int k){
    UINT m=MOD_NOREPEAT|((k&0x10000)?MOD_SHIFT:0)|((k&0x20000)?MOD_CONTROL:0)|((k&0x40000)?MOD_ALT:0);
    return !preview && RegisterHotKey(win,1,m,k&65535);
}
void resize(int next,int x,int y){
    RECT area={0,0,unit(Width),unit(next==2?255:Height)};
    AdjustWindowRectExForDpi(&area,GetWindowLong(win,GWL_STYLE),FALSE,0,dpi);
    int w=area.right-area.left,h=area.bottom-area.top;
    MONITORINFO mon={sizeof(mon)};
    GetMonitorInfo(MonitorFromPoint({x,y},MONITOR_DEFAULTTONEAREST),&mon);
    auto r=mon.rcWork;
    SetWindowPos(win,nullptr,std::max(r.left,std::min((LONG)x,r.right-w)),std::max(r.top,std::min((LONG)y,r.bottom-h)),w,h,SWP_NOZORDER|SWP_NOACTIVATE);
    layout(next);
    if(IsWindowVisible(win))SetFocus(item(next==1?Back:next==2?Cancel:enabled()?Power:Settings));
}
void go(int next){
    RECT r;GetWindowRect(win,&r);resize(next,r.left,r.top);
}
void restore(){
    ShowWindow(win,SW_RESTORE);SetForegroundWindow(win);
}
void setKey(int k){
    if(keyReady)UnregisterHotKey(win,1);
    if(bind(k)||preview){v[11]=k;keyReady=true;tick(2);go(0);}
    else{keyReady=bind(v[11]);text(Prompt,L"Shortcut unavailable. Try another combination.");}
}
bool startup(){
    DWORD n=0;
    return RegGetValue(HKEY_CURRENT_USER,RunKey,L"SoftHorizon",RRF_RT_REG_SZ,nullptr,nullptr,&n)==ERROR_SUCCESS;
}
void setStartup(){
    if(preview)return;
    wchar_t path[32768];GetModuleFileName(nullptr,path,32768);
    wstring command=L"\"";command+=path;command+=L"\" --tray";
    auto result=startup()?RegDeleteKeyValue(HKEY_CURRENT_USER,RunKey,L"SoftHorizon"):
        RegSetKeyValue(HKEY_CURRENT_USER,RunKey,L"SoftHorizon",REG_SZ,command.c_str(),(DWORD)(command.size()+1)*sizeof(wchar_t));
    if(result)MessageBox(win,L"Could not change Windows startup.",L"Soft Horizon",MB_ICONWARNING);
}
void action(int id){
    switch(id){
    case Open:restore();break;
    case Quit:DestroyWindow(win);break;
    case Power:if(enabled())tick(1);break;
    case Settings:go(1);break;
    case Change:go(2);break;
    case Cancel:case Back:go(0);break;
    case Reset:
        v[2]=v[3]=v[4]=100;v[5]=220;
        for(int j=6;j<=9;j++)v[j]=0;
        tick(2);go(1);break;
    case DefaultKey:setKey(0x6007b);break;
    case Startup:setStartup();break;
    case InTray:v[10]=!v[10];tick(2);if(!v[10])restore();break;
    default:if(id>=106&&id<=109){v[id-100]=SendMessage(item(id),BM_GETCHECK,0,0)==BST_CHECKED;tick(2);}
    }
}
void menu(){
    HMENU m=CreatePopupMenu();
    AppendMenu(m,0,Open,L"Open Soft Horizon");
    SetMenuDefaultItem(m,Open,FALSE);
    AppendMenu(m,enabled()?0:MF_GRAYED,Power,armed()?L"Turn off smoothing":L"Turn on smoothing");
    AppendMenu(m,MF_SEPARATOR,0,nullptr);
    AppendMenu(m,v[10]?MF_CHECKED:0,InTray,L"Minimize to tray");
    AppendMenu(m,startup()?MF_CHECKED:0,Startup,L"Start with Windows");
    AppendMenu(m,MF_SEPARATOR,0,nullptr);AppendMenu(m,0,Quit,L"Exit Soft Horizon");
    POINT pt;GetCursorPos(&pt);SetForegroundWindow(win);
    int id=TrackPopupMenu(m,TPM_RETURNCMD|TPM_RIGHTBUTTON,pt.x,pt.y,0,win,nullptr);
    DestroyMenu(m);PostMessage(win,WM_NULL,0,0);if(id)action(id);
}
LRESULT CALLBACK proc(HWND h,UINT msg,WPARAM wp,LPARAM lp){
    if(win && msg==taskbar && taskbar){trayUpdate(NIM_ADD);return 0;}
    switch(msg){
    case WM_NOTIFY:{
        auto hdr=(NMHDR*)lp;
        if(hdr->code==NM_CUSTOMDRAW && hdr->idFrom>=100 && hdr->idFrom<=105)
            return drawSlider(*(NMCUSTOMDRAW*)lp);
        break;
    }
    case WM_CTLCOLORSTATIC:case WM_CTLCOLORBTN: if(dark)return colors((HDC)wp);break;
    case WM_ERASEBKGND:if(dark){RECT r;GetClientRect(h,&r);FillRect((HDC)wp,&r,background());return 1;}break;
    case WM_SETTINGCHANGE:if(win){bool old=dark;theme();if(old!=dark)layout(page);else RedrawWindow(win,nullptr,nullptr,RDW_ALLCHILDREN|RDW_INVALIDATE);}break;
    case WM_DPICHANGED:if(win){
        dpi=HIWORD(wp);auto r=(RECT*)lp;resize(page,r->left,r->top);return 0;
    }break;
    case WM_TIMER:case 0x8051:tick();return 0;
    case WM_HOTKEY:if(page!=2||!IsWindowVisible(h))action(Power);return 0;
    case WM_COMMAND:
        if(HIWORD(wp)==BN_CLICKED){
            if(LOWORD(wp)==IDCANCEL){if(page)go(0);}
            else action(LOWORD(wp));
        }return 0;
    case WM_HSCROLL:if(lp){
        int i=GetDlgCtrlID((HWND)lp)-100;
        if(i>=0&&i<=5){v[i]=(int)SendMessage((HWND)lp,TBM_GETPOS,0,0);number(i);tick(2);}
    }return 0;
    case Wake:restore();return 0;
    case TrayMsg:if(lp==WM_LBUTTONDBLCLK)restore();else if(lp==WM_RBUTTONUP)menu();return 0;
    case WM_SIZE:if(wp==SIZE_MINIMIZED && v[10]&&!preview)ShowWindow(h,SW_HIDE);return 0;
    case WM_CLOSE:
        if(v[10]&&!preview){ShowWindow(h,SW_HIDE);if(page==2)go(0);}
        else DestroyWindow(h);
        return 0;
    case WM_DESTROY:
        ending=true;KillTimer(h,1);if(keyReady)UnregisterHotKey(h,1);
        if(!preview)Shell_NotifyIcon(NIM_DELETE,&tray);
        call(h,3);PostQuitMessage(0);return 0;
    }
    return DefWindowProc(h,msg,wp,lp);
}
bool record(MSG& m){
    if(page!=2||!IsWindowVisible(win)||(m.message!=WM_KEYDOWN && m.message!=WM_SYSKEYDOWN))return false;
    int k=(int)m.wParam;
    if(k==VK_ESCAPE){go(0);return true;}
    if(k==VK_TAB||k==VK_RETURN||k==VK_SPACE||(k==VK_F4&&GetKeyState(VK_MENU)<0))return false;
    if(k==VK_SHIFT||k==VK_CONTROL||k==VK_MENU||k==VK_LWIN||k==VK_RWIN)return true;
    int flags=(GetKeyState(VK_CONTROL)<0?0x20000:0)|(GetKeyState(VK_SHIFT)<0?0x10000:0)|(GetKeyState(VK_MENU)<0?0x40000:0);
    if(flags || (k>=VK_F1&&k<=VK_F24))setKey(flags|k);
    return true;
}
}
extern "C" int RunUI(int* settings,int(*update)(HWND,int),int hidden,int testing){
    v=settings;call=update;preview=testing!=0;
    const wchar_t* name=preview?L"SoftHorizonPreview":L"Austint30SoftHorizon";
    if(HWND previous=FindWindow(name,nullptr)){PostMessage(previous,Wake,0,0);return 0;}
    HRESULT ro=RoInitialize(RO_INIT_SINGLETHREADED);
    ULONG_PTR token=0;Gdiplus::GdiplusStartupInput gdiplus;
    Gdiplus::GdiplusStartup(&token,&gdiplus,nullptr);
    INITCOMMONCONTROLSEX cc={sizeof(cc),ICC_BAR_CLASSES|ICC_STANDARD_CLASSES};InitCommonControlsEx(&cc);
    auto inst=GetModuleHandle(nullptr);
    wchar_t path[32768];GetModuleFileName(nullptr,path,32768);
    ExtractIconEx(path,0,&logo,nullptr,1);
    if(!logo)logo=LoadIcon(nullptr,IDI_APPLICATION);
    lit=CopyIcon(logo);
    ICONINFO info;
    if(GetIconInfo(logo,&info)){
        auto dc=CreateCompatibleDC(nullptr);
        BITMAP bm;GetObject(info.hbmColor,sizeof(bm),&bm);
        std::vector<DWORD> pixels(bm.bmWidth*bm.bmHeight);
        BITMAPINFO bi={};bi.bmiHeader={sizeof(BITMAPINFOHEADER),bm.bmWidth,-bm.bmHeight,1,32,BI_RGB};
        GetDIBits(dc,info.hbmColor,0,bm.bmHeight,pixels.data(),&bi,DIB_RGB_COLORS);
        for(int y=0;y<bm.bmHeight;y++)for(int x=0;x<bm.bmWidth;x++){
            double a=x/double(bm.bmWidth)-.66,b=y/double(bm.bmHeight)-.66;
            if(a*a+b*b<.045)pixels[y*bm.bmWidth+x]=0xff24cb8a;
        }
        SetDIBits(dc,info.hbmColor,0,bm.bmHeight,pixels.data(),&bi,DIB_RGB_COLORS);DeleteDC(dc);
        if(auto fresh=CreateIconIndirect(&info)){DestroyIcon(lit);lit=fresh;}
        DeleteObject(info.hbmColor);DeleteObject(info.hbmMask);
    }
    WNDCLASS wc={};wc.lpfnWndProc=proc;wc.hInstance=inst;wc.hIcon=logo;wc.hCursor=LoadCursor(nullptr,IDC_ARROW);
    wc.hbrBackground=GetSysColorBrush(COLOR_BTNFACE);wc.lpszClassName=name;
    RegisterClass(&wc);
    win=CreateWindow(name,preview?L"Soft Horizon preview":L"Soft Horizon",WS_CAPTION|WS_SYSMENU|WS_MINIMIZEBOX,
        CW_USEDEFAULT,CW_USEDEFAULT,480,420,nullptr,nullptr,inst,nullptr);
    if(!win)return 1;
    nightBrush=CreateSolidBrush(RGB(32,32,32));
    theme();dpi=GetDpiForWindow(win);
    taskbar=RegisterWindowMessage(L"TaskbarCreated");
    keyReady=preview||bind(v[11]);state=call(win,0);
    tray.cbSize=sizeof(tray);tray.hWnd=win;tray.uID=1;tray.uFlags=NIF_ICON|NIF_MESSAGE|NIF_TIP;tray.uCallbackMessage=TrayMsg;
    trayUpdate(NIM_ADD);
    go(0);SetTimer(win,1,150,nullptr);
    ShowWindow(win,hidden&&v[10]?SW_HIDE:SW_SHOWNORMAL);
    MSG m;while(GetMessage(&m,nullptr,0,0)>0){
        if(record(m))continue;
        if(!IsDialogMessage(win,&m)){TranslateMessage(&m);DispatchMessage(&m);}
    }
    DeleteObject(nightBrush);DeleteObject(font);DeleteObject(primary);DestroyIcon(lit);
    Gdiplus::GdiplusShutdown(token);if(SUCCEEDED(ro))RoUninitialize();return 0;
}
