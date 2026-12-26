static class Program{
    [STAThread] static void Main(){
        using var instance=new Mutex(true,@"Local\Austint30.SoftHorizon",out bool first);
        ApplicationConfiguration.Initialize();
        if(!first){
            MessageBox.Show("Soft Horizon is already open. Select it on the taskbar.","Soft Horizon");
            return;
        }
        Application.Run(new PanelWindow(Preferences.Load()));
    }
}
