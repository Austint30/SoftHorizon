using System.Text.Json;

sealed class Preferences {
    public int Strength {get;set;}=55;
    public int Bumps {get;set;}=75;
    public int Response {get;set;}=220;
    public int[] Axis {get;set;}=[100,100,100];
    public bool[] Flip {get;set;}=[false,false,false];
    public bool Tray {get;set;}=true;
    public bool Swap {get;set;}
    public Keys Shortcut {get;set;}=Keys.Control|Keys.Alt|Keys.F12;
    static readonly string Folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"SoftHorizon");
    static readonly string FileName=Path.Combine(Folder,"settings.json");
    public static Preferences Load(){
        try{
            var p=JsonSerializer.Deserialize<Preferences>(File.ReadAllText(FileName));
            if(p?.Axis?.Length==3 && p.Flip?.Length==3 && p.Strength is >=0 and <=100 &&
                p.Bumps is >=0 and <=100 && p.Response is >=50 and <=600 &&
                p.Axis.All(v=>v>=0 && v<=200) && ShortcutPicker.Allowed(p.Shortcut))return p;
        }catch(Exception e) when(e is IOException or JsonException or UnauthorizedAccessException){}
        return new();
    }
    public bool Save(){
        try{
            Directory.CreateDirectory(Folder);
            File.WriteAllText(FileName+".tmp",JsonSerializer.Serialize(this));
            File.Move(FileName+".tmp",FileName,true);
            return true;
        }catch(Exception e) when(e is IOException or UnauthorizedAccessException){return false;}
    }
    public void Apply(Link link){
        for(int i=0;i<3;i++)link.gain[i]=Strength*.005*Axis[i]/100*(Flip[i]?-1:1);
        link.swap=Swap;link.tau=Response*.001;link.fine=Bumps*.01;
    }
}
