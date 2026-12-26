using Microsoft.Win32;
using System.Runtime.InteropServices;

sealed partial class PanelWindow {
    const string RunKey=@"Software\Microsoft\Windows\CurrentVersion\Run";
    const string AppName="Soft Horizon";
    readonly NotifyIcon tray=new();
    readonly ContextMenuStrip menu=new();
    readonly ToolStripMenuItem trayToggle=new("Turn on smoothing");
    readonly ToolStripMenuItem startup=new("Start with Windows");
    readonly ToolStripMenuItem background=new("Minimize to tray");
    bool exiting,notified;
    Icon activeIcon;
    [DllImport("user32.dll")] static extern bool DestroyIcon(nint icon);
    static Icon ActiveIcon(Icon source){
        using var bitmap=new Bitmap(64,64);
        using var g=Graphics.FromImage(bitmap);
        g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        g.DrawIcon(source,new Rectangle(0,0,64,64));
        g.FillEllipse(Brushes.White,31,31,33,33);
        g.FillEllipse(Brushes.MediumSeaGreen,34,34,27,27);
        var handle=bitmap.GetHicon();
        try{using var borrowed=Icon.FromHandle(handle);return (Icon)borrowed.Clone();}
        finally{DestroyIcon(handle);}
    }
    void SetupTray(bool startHidden){
        activeIcon=ActiveIcon(Icon);
        tray.Icon=Icon;tray.Text=AppName;
        menu.Items.Add("Open Soft Horizon",null,(_,_)=>RestoreWindow());
        trayToggle.Click+=(_,_)=>Switch();menu.Items.Add(trayToggle);
        menu.Items.Add(new ToolStripSeparator());
        background.Checked=settings.Tray;
        background.Click+=(_,_)=>{
            settings.Tray=background.Checked=!settings.Tray;
            Changed();UpdateHint();
            if(!settings.Tray)RestoreWindow();
        };
        menu.Items.Add(background);
        try{
            using var key=Registry.CurrentUser.OpenSubKey(RunKey);
            startup.Checked=key?.GetValue("SoftHorizon") is string;
        }catch{startup.Enabled=false;}
        startup.Click+=(_,_)=>{
            try{
                using var key=Registry.CurrentUser.CreateSubKey(RunKey);
                if(startup.Checked)key.DeleteValue("SoftHorizon",false);
                else key.SetValue("SoftHorizon",$"\"{Application.ExecutablePath}\" --tray");
                startup.Checked=!startup.Checked;
            }catch{MessageBox.Show("Windows could not change the startup setting.",AppName);}
        };
        menu.Items.Add(startup);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Exit Soft Horizon",null,(_,_)=>{exiting=true;Close();});
        tray.ContextMenuStrip=menu;
        tray.MouseDoubleClick+=(_,e)=>{if(e.Button==MouseButtons.Left)RestoreWindow();};
        tray.Visible=true;
        UpdateHint();SyncTray();
        if(startHidden && settings.Tray){notified=true;Hide();}
    }
    void UpdateHint()=>footer.Text=settings.Tray?"Minimize or close to keep running in the tray.":"Closing this window exits Soft Horizon.";
    void SyncTray(){
        if(!tray.Visible)return;
        trayToggle.Text=toggle.Text;
        trayToggle.Enabled=toggle.Enabled;
        var icon=sim?.active==true?activeIcon:Icon;
        if(tray.Icon!=icon)tray.Icon=icon;
        string label=AppName+" · "+status.Text;
        if(tray.Text!=label)tray.Text=label;
    }
    void RestoreWindow(){
        if(!Visible)Show();
        WindowState=FormWindowState.Normal;
        Activate();
    }
    void HideInTray(){
        Hide();
        if(notified)return;
        notified=true;
        tray.ShowBalloonTip(3000,AppName,"Still running. Double-click the tray icon to reopen, or right-click to exit.",ToolTipIcon.Info);
    }
    protected override void OnResize(EventArgs e){
        base.OnResize(e);
        if(WindowState==FormWindowState.Minimized && settings?.Tray==true && tray.Visible && !exiting)HideInTray();
    }
    protected override void OnFormClosing(FormClosingEventArgs e){
        if(!exiting && e.CloseReason==CloseReason.UserClosing && settings.Tray && tray.Visible){
            e.Cancel=true;HideInTray();
        }
        base.OnFormClosing(e);
    }
    protected override void OnFormClosed(FormClosedEventArgs e){
        tray.Visible=false;tray.Dispose();menu.Dispose();activeIcon?.Dispose();
        base.OnFormClosed(e);
    }
}
