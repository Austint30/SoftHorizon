using System.Drawing.Drawing2D;

class Surface:Form {
    protected static readonly Color Ink=Color.FromArgb(19,42,64),Muted=Color.FromArgb(68,93,114),
        Accent=Color.FromArgb(0,99,157),Paper=Color.FromArgb(244,248,251);
    protected Surface(string title,int w,int h){
        SuspendLayout();
        Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);Text=title;Font=new("Segoe UI",10);BackColor=Paper;ForeColor=Ink;
        AutoScaleDimensions=new(96,96);AutoScaleMode=AutoScaleMode.Dpi;
        ClientSize=new(w,h);FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;
        StartPosition=FormStartPosition.CenterParent;DoubleBuffered=true;
    }
    protected Label Caption(string s,int x,int y,int w,int h=26,float size=10,bool bold=false){
        var l=new Label{Text=s,Bounds=new(x,y,w,h),Font=new("Segoe UI",size,bold?FontStyle.Bold:FontStyle.Regular),
            BackColor=Color.Transparent,TextAlign=ContentAlignment.MiddleLeft,UseMnemonic=false};
        Controls.Add(l);return l;
    }
    protected Button ActionButton(string s,int x,int y,int w,int h=36,bool main=false){
        var b=new Button{Text=s,Bounds=new(x,y,w,h),FlatStyle=FlatStyle.Flat,Cursor=Cursors.Hand,
            Font=new("Segoe UI",main?12:10,FontStyle.Bold),BackColor=main?Accent:Color.White,ForeColor=main?Color.White:Accent};
        b.FlatAppearance.BorderSize=main?0:1;b.FlatAppearance.BorderColor=Color.FromArgb(188,209,222);
        Controls.Add(b);return b;
    }
    protected TrackBar Slider(string title,int y,int min,int max,int initial,Action<int> change,string unit="%",int width=402){
        Caption(title,26,y,250,26,11,true);
        var value=Caption(initial+unit,26+width-96,y,96,26,11,true);
        value.TextAlign=ContentAlignment.MiddleRight;value.ForeColor=Accent;
        var s=new TrackBar{AccessibleName=title,Minimum=min,Maximum=max,Value=initial,TickStyle=TickStyle.None,
            AutoSize=false,Bounds=new(18,y+28,width+16,30),SmallChange=unit=="%"?1:10,LargeChange=unit=="%"?5:50};
        s.ValueChanged+=(_,_)=>{value.Text=s.Value+unit;change(s.Value);};
        Controls.Add(s);return s;
    }
}

sealed class ShortcutPicker:Surface {
    readonly Label hint;
    readonly Func<Keys,bool> register;
    public static bool Allowed(Keys k){
        var code=k & Keys.KeyCode;
        return ((k & (Keys.Control|Keys.Alt|Keys.Shift))!=0 || code is >=Keys.F1 and <=Keys.F24)
            && code is not (Keys.ControlKey or Keys.Menu or Keys.ShiftKey or Keys.Escape or Keys.None or Keys.LWin or Keys.RWin or Keys.Tab or Keys.Return)
            && k!=(Keys.Alt|Keys.F4);
    }
    public ShortcutPicker(Func<Keys,bool> bind):base("Change shortcut",428,190){
        register=bind;MinimizeBox=false;
        Caption("Press your new shortcut",20,14,390,32,14,true);
        hint=Caption("Use a function key or hold Ctrl, Alt or Shift and press another key. Press Esc to cancel.",20,52,386,68);
        var reset=ActionButton("Use Ctrl + Alt + F12",22,134,210);
        reset.Click+=(_,_)=>TryBind(Keys.Control|Keys.Alt|Keys.F12);
        var cancel=ActionButton("Cancel",296,134,110);
        cancel.Click+=(_,_)=>Close();
        ResumeLayout(true);
    }
    void TryBind(Keys k){
        if(!Allowed(k))return;
        if(register(k)){DialogResult=DialogResult.OK;Close();}
        else hint.Text="That shortcut is unavailable. Try a different combination.";
    }
    protected override bool ProcessCmdKey(ref Message msg,Keys k){
        if(k==Keys.Escape){Close();return true;}
        if(k==Keys.Tab||k==Keys.Return||k==(Keys.Alt|Keys.F4))return base.ProcessCmdKey(ref msg,k);
        TryBind(k);return true;
    }
}

sealed class Tuning:Surface {
    public Tuning(Preferences p,Action update):base("Fine tuning",454,510){
        MinimizeBox=false;
        Caption("Fine tuning",22,12,400,35,16,true);
        Caption("100% follows the main smoothing level.",24,50,410).ForeColor=Muted;
        string[] names=["Pitch · up/down","Roll · banking","Yaw · turning"];
        List<Action> reset=[];
        for(int i=0;i<3;i++){
            int j=i,y=90+69*i;
            var slider=Slider(names[i],y,0,200,p.Axis[i],v=>{p.Axis[j]=v;update();},"%",300);
            var flip=new CheckBox{Text="Reverse",AccessibleName="Reverse "+names[j],Bounds=new(342,y+19,105,30),Checked=p.Flip[j]};
            flip.CheckedChanged+=(_,_)=>{p.Flip[j]=flip.Checked;update();};Controls.Add(flip);
            reset.Add(()=>{slider.Value=100;flip.Checked=false;});
        }
        var response=Slider("Response time",300,50,600,p.Response,v=>{p.Response=v;update();}," ms");
        Caption("Longer times soften more of each turn.",24,356,410).ForeColor=Muted;
        var swap=new CheckBox{Text="Swap roll and yaw",Bounds=new(26,394,300,30),Checked=p.Swap};
        swap.CheckedChanged+=(_,_)=>{p.Swap=swap.Checked;update();};Controls.Add(swap);
        ActionButton("Reset",26,450,184).Click+=(_,_)=>{foreach(var r in reset)r();response.Value=220;swap.Checked=false;};
        var done=ActionButton("Done",304,450,122,36,true);done.Click+=(_,_)=>Close();CancelButton=done;
        ResumeLayout(true);
    }
}


