using System.Runtime.InteropServices;
using System.Drawing.Drawing2D;

sealed partial class PanelWindow:Surface {
    [DllImport("user32")] static extern bool RegisterHotKey(nint h,int id,uint modifiers,int key);
    [DllImport("user32")] static extern bool UnregisterHotKey(nint h,int id);
    readonly System.Windows.Forms.Timer timer=new(){Interval=100};
    readonly Preferences settings;
    readonly Button toggle;
    readonly Label status,shortcut,help,footer;
    Link sim;
    long next,reconnect,saveAt;
    bool bound,busy,recording;
    public PanelWindow(Preferences initial,EventWaitHandle reopen=null,bool startHidden=false):base("Soft Horizon",454,572){
        settings=initial;StartPosition=FormStartPosition.CenterScreen;
        Caption("Soft Horizon",23,11,305,44,21,true).ForeColor=Color.White;
        Caption("Microsoft Flight Simulator 2024",26,54,365,25,10).ForeColor=Color.FromArgb(192,225,247);
        status=Caption("Looking for your flight…",26,108,402,29,11,true);
        toggle=ActionButton("Turn on smoothing",26,145,402,50,true);
        toggle.Enabled=false;toggle.Click+=(_,_)=>Switch();
        shortcut=Caption("",26,209,285,34);
        ActionButton("Change",326,209,102,34).Click+=(_,_)=>{
            recording=true;
            try{using var picker=new ShortcutPicker(Bind);picker.ShowDialog(this);}
            finally{recording=false;}
        };
        Slider("Smoothing",269,0,100,settings.Strength,v=>{settings.Strength=v;Changed();});
        Caption("Turn up to soften motion during turbulence.",26,325,408,24,9.5f).ForeColor=Muted;
        Slider("Small bumps",368,0,100,settings.Bumps,v=>{settings.Bumps=v;Changed();});
        Caption("Turn down if quick vibrations feel worse.",26,424,408,24,9.5f).ForeColor=Muted;
        ActionButton("Fine tuning",26,472,150).Click+=(_,_)=>{using var dialog=new Tuning(settings,Changed);dialog.ShowDialog(this);};
        help=Caption("Changes save automatically.",183,472,246,36,9);help.TextAlign=ContentAlignment.MiddleRight;help.ForeColor=Muted;
        footer=Caption("",26,522,410,32,9);footer.ForeColor=Muted;UpdateHint();
        timer.Tick+=(_,_)=>{if(reopen?.WaitOne(0)==true)RestoreWindow();Run();SyncTray();};
        Shown+=(_,_)=>{Bind(settings.Shortcut);timer.Start();Run();SetupTray(startHidden);};
        FormClosed+=(_,_)=>{timer.Stop();if(bound)UnregisterHotKey(Handle,1);sim?.Dispose();if(saveAt>0)settings.Save();};
        ResumeLayout(true);
    }
    protected override void OnPaintBackground(PaintEventArgs e){
        base.OnPaintBackground(e);
        var g=e.Graphics;var state=g.Save();g.ScaleTransform(ClientSize.Width/454f,ClientSize.Height/572f);
        g.SmoothingMode=SmoothingMode.AntiAlias;
        using var sky=new LinearGradientBrush(new Rectangle(0,0,454,94),Ink,Color.FromArgb(18,93,137),0f);
        g.FillRectangle(sky,0,0,454,94);
        using var line=new Pen(Color.FromArgb(108,213,229),2);
        g.DrawArc(line,363,18,55,55,205,130);g.DrawArc(line,363,18,55,55,25,130);
        using var wing=new Pen(Color.White,3);
        g.DrawLines(wing,new Point[]{new(350,43),new(379,43),new(390,51),new(401,43),new(430,43)});
        g.FillEllipse(Brushes.White,387,36,6,6);
        using var rule=new Pen(Color.FromArgb(208,222,231));
        g.DrawLine(rule,26,256,428,256);g.DrawLine(rule,26,460,428,460);
        g.Restore(state);
    }
    static string KeyName(Keys k)=>new KeysConverter().ConvertToInvariantString(k).Replace("+"," + ");
    bool Bind(Keys k){
        var old=settings.Shortcut;
        bool Register(Keys value)=>RegisterHotKey(Handle,1,0x4000u|(value.HasFlag(Keys.Alt)?1u:0u)|
            (value.HasFlag(Keys.Control)?2u:0u)|(value.HasFlag(Keys.Shift)?4u:0u),(int)(value&Keys.KeyCode));
        if(bound)UnregisterHotKey(Handle,1);
        bool ok=Register(k);
        bound=ok || (old!=k && Register(old));
        if(ok && k!=old){settings.Shortcut=k;Changed();}
        shortcut.Text=bound?"Shortcut    "+KeyName(settings.Shortcut):"Shortcut unavailable";
        return ok;
    }
    void Changed(){
        if(sim!=null)settings.Apply(sim);
        saveAt=Environment.TickCount64+400;
    }
    void Switch(){
        if(recording||sim==null||!toggle.Enabled)return;
        try{sim.Toggle();next=0;Run();}catch(Exception){Disconnect();}
    }
    protected override void WndProc(ref Message m){
        if(m.Msg==0x8051){if(timer.Enabled && sim!=null)Run();return;}
        if(m.Msg==0x312){Switch();return;}
        base.WndProc(ref m);
    }
    void Disconnect(){
        var old=sim;sim=null;old?.Dispose();
        reconnect=Environment.TickCount64+3500;
        status.Text="Start MSFS 2024 and enter the cockpit.";
        toggle.Enabled=false;toggle.Text="Waiting for a flight";
    }
    void Run(){
        if(busy)return;
        busy=true;
        try{
            long now=Environment.TickCount64;
            if(saveAt>0 && now>=saveAt){
                saveAt=0;help.Text=settings.Save()?"Settings saved":"Could not save settings.";
            }
            if(sim==null){
                if(now<reconnect)return;
                sim=new Link();settings.Apply(sim);sim.Open(Handle);
            }
            sim.Poll();
            if(now<next)return;
            next=now+100;
            bool on=sim.armed;
            toggle.Enabled=on||(sim.Fresh&&!sim.paused&&sim.state==0);
            toggle.Text=on?"Turn off smoothing":"Turn on smoothing";
            status.Text=sim.paused?(on?"Paused · Auto-resume is on":"Resume your flight to start"):
                !sim.Fresh?"Waiting for your flight…":sim.active?"Smoothing is on":
                on?"Waiting for camera control…":sim.state!=0?"Camera busy · Return to pilot view":
                sim.note.StartsWith("Error")?"Camera stopped · Try again":"Ready · Smoothing is off";
        }catch(Exception){Disconnect();}
        finally{busy=false;}
    }
}

