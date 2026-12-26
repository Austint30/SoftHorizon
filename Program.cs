static class Program{
    [STAThread] static void Main(string[] args){
        using var reopen=new EventWaitHandle(false,EventResetMode.AutoReset,@"Local\Austint30.SoftHorizon.Reopen",out bool first);
        if(!first){reopen.Set();return;}
        ApplicationConfiguration.Initialize();
        Application.Run(new PanelWindow(Preferences.Load(),reopen,args.Contains("--tray")));
    }
}
