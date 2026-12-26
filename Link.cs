using System.Runtime.InteropServices;
using System.Diagnostics;

sealed class Link : IDisposable {
    const string Lib="SimConnect.dll";
    [StructLayout(LayoutKind.Explicit,Size=84,Pack=1)]
    struct Camera {
        [FieldOffset(24)] public int positionRef;
        [FieldOffset(56)] public float pitch;
        [FieldOffset(60)] public float bank;
        [FieldOffset(64)] public float heading;
        [FieldOffset(68)] public int rotationRef;
    }
    [DllImport(Lib)] static extern int SimConnect_Open(out nint h,string name,nint window,uint msg,nint ev,uint cfg);
    [DllImport(Lib)] static extern int SimConnect_Close(nint h);
    [DllImport(Lib)] static extern int SimConnect_GetNextDispatch(nint h,out nint p,out uint size);
    [DllImport(Lib)] static extern int SimConnect_AddToDataDefinition(nint h,int id,string name,string unit,int type,float epsilon,uint tag);
    [DllImport(Lib)] static extern int SimConnect_RequestDataOnSimObject(nint h,int request,int definition,int obj,int period,int flags,int start,int interval,int limit);
    [DllImport(Lib)] static extern int SimConnect_CameraAcquire(nint h,string name);
    [DllImport(Lib)] static extern int SimConnect_CameraGetStatus(nint h);
    [DllImport(Lib)] static extern int SimConnect_SubscribeToCameraStatusUpdate(nint h);
    [DllImport(Lib)] static extern int SimConnect_CameraRelease(nint h,string name);
    [DllImport(Lib)] static extern int SimConnect_CameraEnableFlag(nint h,int flag);
    [DllImport(Lib)] static extern int SimConnect_CameraSet(nint h,Camera camera,int mask);
    [DllImport(Lib)] static extern int SimConnect_CameraSetUsingCameraDefinition(nint h,string name);
    [DllImport(Lib)] static extern int SimConnect_CameraGet(nint h,int reference);
    [DllImport(Lib)] static extern int SimConnect_GetLastSentPacketID(nint h,out uint id);
    readonly Dictionary<uint,string> packets=new();
    public string note="";
    public int sent,reads;
    public double peak,echo;
    double nextRead,simTime;
    void Track(int result,string operation){
        Check(result);
        if(SimConnect_GetLastSentPacketID(h,out uint id)==0){
            packets[id]=operation;
            packets.Remove(id-1024);
        }
    }
    nint h;
    readonly Axis[] axes=[new(),new(),new()];
    public double[] gain=[.275,.275,.275], angles=new double[3], correction=new double[3];
    public double tau=.22;
    public double fine=.75;

    bool pilotReady;
    public int count,state=-1;
    public bool pending,active,swap;
    double last=-10, requested, started;
    static double Now=>Stopwatch.GetTimestamp()/(double)Stopwatch.Frequency;
    public bool Fresh=>Now-last<.5;
    static void Check(int hr){if(hr<0) throw new Exception($"SimConnect error {hr:X8}");}
    [DllImport(Lib)] static extern int SimConnect_SubscribeToSystemEvent(nint h,int id,string name);
    public bool armed, paused, game;
    public int frames,merged;
    public double worst;
    int retry;
    double resume,windowStart,maxGap,nextStatus;
    int samples;

    public void Open(nint window=0){
        Check(SimConnect_Open(out h,"Soft Horizon",window,window==0?0u:0x8051u,0,0));
        foreach(string variable in new[]{"PLANE PITCH DEGREES","PLANE BANK DEGREES","PLANE HEADING DEGREES TRUE"})
            Check(SimConnect_AddToDataDefinition(h,1,variable,"degrees",4,0,uint.MaxValue));
        Check(SimConnect_SubscribeToSystemEvent(h,9,"Pause"));
        Check(SimConnect_AddToDataDefinition(h,1,"ABSOLUTE TIME","seconds",4,0,uint.MaxValue));
        Check(SimConnect_RequestDataOnSimObject(h,1,1,0,2,0,0,0,0));
        Check(SimConnect_SubscribeToCameraStatusUpdate(h));
        Track(SimConnect_CameraGetStatus(h),"status");
    }
    public void Toggle(){
        if(armed){Release();return;}
        if(!Fresh || paused || state!=0)return;
        armed=true;retry=0;note="";sent=reads=0;peak=echo=0;
        Acquire();
    }
    void Acquire(){
        Track(SimConnect_CameraAcquire(h,"Soft Horizon"),"acquire");
        pending=true;requested=Now;
        Track(SimConnect_CameraGetStatus(h),"status");
    }
    void StopCamera(){
        if(active||pending||state==1){
            pilotReady=false;active=pending=false;
            state=-1;
            Track(SimConnect_CameraRelease(h,"Pilot"),"release");
            Track(SimConnect_CameraGetStatus(h),"status");
        }
    }
    public void Release(){
        if(armed||active||pending)StopCamera();
        armed=false;
    }
    void Suspend(){
        active=false;resume=Now+.45;simTime=0;
        Array.Clear(correction);
    }
    void ResumeIfReady(double t){
        if(!armed || active || paused || !Fresh || t<resume)return;
        if(state==1 && !game){
            pending=false;active=true;started=t;nextRead=t+.5;
            if(!pilotReady){
                Track(SimConnect_CameraSetUsingCameraDefinition(h,"Pilot"),"Pilot definition");
                pilotReady=true;
            }
        }else if(state==0 && !pending)Acquire();
    }
    double stamp;
    public void Poll(){
        bool sample=false;
        for(int n=0;n<256 && SimConnect_GetNextDispatch(h,out var p,out var size)==0;n++){
            if(size<12)continue;
            switch(Marshal.ReadInt32(p,8)){
                case 4 when size>=24 && Marshal.ReadInt32(p,16)==9:
                    paused=Marshal.ReadInt32(p,20)!=0;
                    if(armed){
                        // Keep the existing seat while MSFS animates its menu. No camera writes.
                        Suspend();retry=0;
                        Track(SimConnect_CameraGetStatus(h),"status");
                    }
                    break;
                case 1 when size>=24 && Marshal.ReadInt32(p,12)==46:
                    uint id=(uint)Marshal.ReadInt32(p,16);
                    string op=packets.GetValueOrDefault(id,"unknown");
                    if(note=="")note=$"Error 46 on {op} (packet {id}, index {Marshal.ReadInt32(p,20)})";
                    if(op=="Pilot definition")pilotReady=false;
                    if(armed && (op=="rotation" || op=="Pilot definition") && active){
                        Suspend();
                        if(!paused && ++retry>2)Release();
                        else Track(SimConnect_CameraGetStatus(h),"status");
                    }else if(op=="acquire"){pending=false;armed=false;}
                    break;
                case 40 when size>=96 && active:
                    var actual=Marshal.PtrToStructure<Camera>(p+12);
                    reads++;
                    echo=Math.Max(echo,Math.Max(Math.Abs(actual.pitch),Math.Max(Math.Abs(actual.heading),Math.Abs(actual.bank))));
                    break;
                case 1: throw new Exception("Simulator exception "+Marshal.ReadInt32(p,12)+" • packet "+Marshal.ReadInt32(p,16));
                case 3: throw new Exception("Simulator closed");
                case 41 when size>=20:
                    state=Marshal.ReadInt32(p,12);
                    game=Marshal.ReadInt32(p,16)!=0;
                    if(state==1)pending=false;else pilotReady=false;
                    if(active && (game||state!=1))Suspend();
                    if(armed && (state==2 || state==3)){
                        Release();note="Camera unavailable or disabled";
                    }
                    break;
                case 8 when size>=72:
                    if(Marshal.ReadInt32(p,12)!=1)break;
                    Marshal.Copy(p+40,angles,0,3);
                    if(!angles.All(double.IsFinite))throw new Exception("Invalid attitude");
                    stamp=BitConverter.Int64BitsToDouble(Marshal.ReadInt64(p,64));
                    if(sample)merged++;
                    sample=true;count++;break;
            }
        }
        double t=Now;
        if(sample){
            double dt=stamp-simTime;
            simTime=stamp;
            if(!double.IsFinite(dt)||dt<=0)dt=t-last;
            if(t-last>.25 || paused)dt=1;
            maxGap=Math.Max(maxGap,t-last<1?t-last:0);
            samples++;
            if(t-windowStart>=1){
                frames=(int)Math.Round(samples/(t-windowStart));worst=maxGap*1000;
                windowStart=t;maxGap=0;samples=0;
            }
            for(int i=0;i<3;i++)
                correction[i]=axes[i].Step(angles[i],dt,tau,gain[i],fine);
            last=t;
            ResumeIfReady(t);
            if(active){
                Send(Math.Clamp((t-started)/.5,0,1));
                if(t-started>5)retry=0;
            }
        }
        if(!paused && pending && t-requested>3){Release();note="Camera request timed out";}
        if(active && !Fresh)Suspend();
        if(armed && !active && !paused && t>nextStatus){
            nextStatus=t+1;
            Track(SimConnect_CameraGetStatus(h),"status");
        }
    }
    void Send(double mix){
        var c=new Camera{positionRef=3,rotationRef=1,pitch=(float)(mix*correction[0]),
            bank=(float)(mix*correction[1]),heading=(float)(mix*correction[2])};
        if(swap)(c.bank,c.heading)=(c.heading,c.bank);
        Track(SimConnect_CameraSet(h,c,2),"rotation");
        sent++;
        peak=Math.Max(peak,correction.Max(v=>Math.Abs(v))*mix);
        if(Now>=nextRead && note==""){
            nextRead=Now+2;
            Track(SimConnect_CameraGet(h,1),"read");
        }
    }
    public void Dispose(){
        if(h==0)return;
        try{Release();}catch{}finally{SimConnect_Close(h);h=0;}
    }
}


