using System.Runtime.InteropServices;
using System.Reflection;
using System.Security.Cryptography;

static unsafe class Program {
    [DllImport("HorizonUI",ExactSpelling=true)]
    static extern int RunUI(int* values,delegate* unmanaged<nint,int,int> callback,int tray,int preview);
    static Preferences prefs;
    static Link link;
    static int* data;
    static long retry,save;
    static nint client;
    static bool preview;
    static nint LoadEmbedded(string name){
        var assembly=Assembly.GetExecutingAssembly();
        using var stream=assembly.GetManifestResourceStream(name);
        byte[] bytes=new byte[stream.Length];
        stream.ReadExactly(bytes);
        var hash=SHA256.HashData(bytes);
        var folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"SoftHorizon","runtime",Convert.ToHexString(hash)[..16]);
        Directory.CreateDirectory(folder);
        var path=Path.Combine(folder,name);
        if(!File.Exists(path) || !SHA256.HashData(File.ReadAllBytes(path)).SequenceEqual(hash)){
            var tmp=path+"."+Environment.ProcessId;
            File.WriteAllBytes(tmp,bytes);
            File.Move(tmp,path,true);
        }
        using var locked=File.OpenRead(path);
        if(!SHA256.HashData(locked).SequenceEqual(hash))throw new IOException();
        return NativeLibrary.Load(path);
    }
    static void LoadClient(){
        foreach(string lib in new[]{"vcruntime140.dll","vcruntime140_1.dll","msvcp140.dll"}){
            if(!NativeLibrary.TryLoad(Path.Combine(Environment.SystemDirectory,lib),out _))LoadEmbedded(lib);
        }
        client=LoadEmbedded("SimConnect.dll");
        var assembly=Assembly.GetExecutingAssembly();
        NativeLibrary.SetDllImportResolver(assembly,(name,_,_)=>name=="SimConnect.dll"?client:0);
    }
    static void Apply(){
        prefs.Strength=data[0];prefs.Bumps=data[1];prefs.Response=data[5];
        for(int i=0;i<3;i++){
            prefs.Axis[i]=data[2+i];prefs.Flip[i]=data[6+i]!=0;
        }
        prefs.Swap=data[9]!=0;prefs.Tray=data[10]!=0;prefs.Shortcut=data[11];
        if(link!=null)prefs.Apply(link);
        save=Environment.TickCount64+350;
    }
    [UnmanagedCallersOnly]
    static int Update(nint window,int command){
        try{
            if(preview)return 1;
            long now=Environment.TickCount64;
            if(command==2)Apply();
            if(save!=0 && (now>=save || command==3)){
                save=0;data[12]=prefs.Save()?0:1;
            }
            if(command==3){link?.Dispose();link=null;return 0;}
            if(link==null){
                if(now<retry)return 0;
                link=new();prefs.Apply(link);link.Open(window);
            }
            link.Poll();
            if(command==1)link.Toggle();
            if(link.paused)return link.armed?4:3;
            if(link.active)return 2;
            if(link.armed)return 5;
            if(!link.Fresh)return 0;
            return link.state==0?1:6;
        }catch{
            link?.Dispose();link=null;retry=Environment.TickCount64+3500;return 0;
        }
    }
    [DllImport("user32.dll",CharSet=CharSet.Unicode)]
    static extern int MessageBoxW(nint h,string message,string title,uint flags);
    static int Main(string[] args){
        try{
            Axis.Test();
            preview=args.Contains("--preview");
            prefs=preview?new():Preferences.Load();
            if(!preview)LoadClient();
            int[] values=[prefs.Strength,prefs.Bumps,..prefs.Axis,prefs.Response,
                ..prefs.Flip.Select(v=>v?1:0),prefs.Swap?1:0,prefs.Tray?1:0,prefs.Shortcut,0];
            fixed(int* p=values){
                data=p;
                return RunUI(data,&Update,args.Contains("--tray")?1:0,preview?1:0);
            }
        }catch(Exception e){MessageBoxW(0,"Soft Horizon could not start. "+e.Message,"Soft Horizon",16);return 1;}
    }
}
