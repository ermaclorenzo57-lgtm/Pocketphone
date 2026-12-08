using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;
using PocketPhone.Core;

namespace PocketPhone;
public static class Program
{
    [STAThread] public static void Main() => new Application().Run(new MainWindow());
}
public sealed class MainWindow : Window
{
    readonly TextBox folder = new(), pairing = new(), endpoint = new(), log = new();
    readonly PasswordBox code = new();
    readonly ComboBox devices = new(), preset = new();
    readonly CheckBox off = new(){Content="Turn physical display off (explicit opt-in)"}, audio = new(){Content="Forward audio",IsChecked=true},
        top = new(){Content="Keep mirror always on top",IsChecked=true};
    readonly StackPanel panel = new();
    readonly TextBlock status = new(){Text="Idle — no active mirror",TextWrapping=TextWrapping.Wrap};
    readonly List<Button> actions = new();
    Process? mirror;
    bool busy;
    public MainWindow()
    {
        Title="PocketPhone v0.1.1 | Phase 1"; Width=660; Height=760; MinWidth=480; MinHeight=480;
        Background=new SolidColorBrush(Color.FromRgb(240,244,249));
        panel.Margin=new Thickness(24); Content=new ScrollViewer{Content=panel,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
        panel.Children.Add(new TextBlock{Text="PocketPhone",FontSize=30,FontWeight=FontWeights.Bold});
        panel.Children.Add(new TextBlock{Text="Enhanced mode · Trusted local network only. Pair only your own phone. ADB grants broad device access.",TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,4,0,12)});
        var bundled=Path.Combine(AppContext.BaseDirectory,"engine","scrcpy");
        if(File.Exists(Path.Combine(bundled,"scrcpy.exe")) && File.Exists(Path.Combine(bundled,"adb.exe")))
        {
            folder.Text=bundled; folder.IsReadOnly=true;
            panel.Children.Add(new TextBlock{Text="Built-in engine: Scrcpy 5.0.1",FontWeight=FontWeights.SemiBold,Margin=new Thickness(0,4,0,8)});
        }
        else
        {
            Label("Official scrcpy folder (development fallback)",folder);
            Add("Browse for scrcpy.exe",()=>{var d=new OpenFileDialog{Filter="scrcpy.exe|scrcpy.exe",CheckFileExists=true};if(d.ShowDialog(this)==true)folder.Text=Path.GetDirectoryName(d.FileName)!;return Task.CompletedTask;});
        }
        Label("Pairing address (IPv4:port from pairing dialog)",pairing); Label("Six-digit pairing code",code); Add("Pair with phone approval",Pair);
        Label("Connection address (IPv4:port from Wireless debugging page)",endpoint); Add("Connect to previously paired phone",Connect);
        Add("Show local ADB discovery",async()=>{var r=await Adb(new[]{"mdns","services"}); Write(r.Output);});
        Label("Authorized wireless device",devices); Add("Refresh connected devices",Refresh);
        Label("Performance preset",preset); foreach(var s in new[]{"Battery saver","Balanced","Performance"})preset.Items.Add(s); preset.SelectedIndex=1;
        panel.Children.Add(top);panel.Children.Add(audio);panel.Children.Add(off);
        Add("Start visible mirror",Start);
        Add("Stop mirror",Stop,false);
        Add("Disconnect selected transport",Disconnect);
        panel.Children.Add(status);
        log.IsReadOnly=true;log.Height=95;log.TextWrapping=TextWrapping.Wrap;log.VerticalScrollBarVisibility=ScrollBarVisibility.Auto;
        Label("Session messages (pairing codes omitted)",log);
        Closing+=(_,e)=>{if(busy){e.Cancel=true;return;} if(mirror is not null && !mirror.HasExited){e.Cancel=true;_ = CloseAfterStop();}};
    }
    void Label(string text,Control c){panel.Children.Add(new TextBlock{Text=text,Margin=new Thickness(0,7,0,2)});c.Margin=new Thickness(0,0,0,3);c.MinHeight=25;panel.Children.Add(c);}
    void Add(string title,Func<Task> run,bool lockable=true)
    {
        var b=new Button{Content=title,Padding=new Thickness(8),Margin=new Thickness(0,3,0,3)};
        actions.Add(b);panel.Children.Add(b);b.Click+=async(_,__)=>{if(busy)return;busy=true;foreach(var a in actions)a.IsEnabled=false;try{await run();}catch(Exception ex){Write(ex.Message);}finally{busy=false;foreach(var a in actions)a.IsEnabled=true;}};
    }
    void Write(string text){log.Text=(text.Length>3000?text[..3000]:text);log.ScrollToEnd();}
    string Engine(string name)
    {
        var root=Path.GetFullPath(folder.Text.Trim());
        var p=Path.Combine(root,name);if(!File.Exists(p))throw new InvalidOperationException("Select an extracted official scrcpy folder containing both scrcpy.exe and adb.exe.");
        return p;
    }
    ProcessStartInfo Info(string exe,IEnumerable<string> args)
    {
        var p=new ProcessStartInfo(exe){UseShellExecute=false,WorkingDirectory=Path.GetDirectoryName(exe)!};
        foreach(var arg in args)p.ArgumentList.Add(arg);
        p.Environment["ADB"]=Path.Combine(p.WorkingDirectory,"adb.exe");
        return p;
    }
    async Task<(int Exit,string Output)> Adb(string[] args,string? secret=null)
    {
        var info=Info(Engine("adb.exe"),args);info.CreateNoWindow=true;info.RedirectStandardOutput=true;info.RedirectStandardError=true;info.RedirectStandardInput=true;
        using var p=Process.Start(info)??throw new InvalidOperationException("Cannot start adb.");
        var output=p.StandardOutput.ReadToEndAsync();var error=p.StandardError.ReadToEndAsync();
        try{
            if(secret is not null)await p.StandardInput.WriteLineAsync(secret);
            p.StandardInput.Close();
            using var timeout=new CancellationTokenSource(TimeSpan.FromSeconds(25));
            await p.WaitForExitAsync(timeout.Token);
            return(p.ExitCode,(await output)+"\n"+(await error));
        }catch(OperationCanceledException){if(!p.HasExited)p.Kill();throw new InvalidOperationException("ADB timed out. Check the phone and retry.");}
    }
    async Task Pair()
    {
        string addr=pairing.Text.Trim(), pin=code.Password;code.Clear();
        if(!Commands.Endpoint(addr)||!Commands.PairCode(pin))throw new InvalidOperationException("Enter the private IPv4 pairing address and six-digit code displayed on your phone.");
        var r=await Adb(new[]{"pair",addr},pin);
        Write(r.Exit==0 && r.Output.Contains("Successfully paired",StringComparison.OrdinalIgnoreCase)?"Pairing successful. Refresh devices or use the connection address.":"Pairing not confirmed. Check the pairing dialog, code and network.");
    }
    async Task Connect()
    {
        string addr=endpoint.Text.Trim();if(!Commands.Endpoint(addr))throw new InvalidOperationException("Enter the private IPv4 connection address (not the pairing port).");
        var r=await Adb(new[]{"connect",addr});Write(r.Output);await Refresh();
    }
    async Task Refresh()
    {
        string? previous=devices.SelectedItem as string;
        var r=await Adb(new[]{"devices","-l"});if(r.Exit!=0)throw new InvalidOperationException("ADB device listing failed.");
        devices.Items.Clear();foreach(var s in Commands.Devices(r.Output))devices.Items.Add(s);
        if(previous is not null&&devices.Items.Contains(previous))devices.SelectedItem=previous;
        Write(devices.Items.Count+" authorized wireless device(s). Select your phone explicitly.");
    }
    string Selected()=>devices.SelectedItem as string??throw new InvalidOperationException("Select your own authorized wireless phone.");
    async Task Start()
    {
        if(mirror is not null&&!mirror.HasExited)throw new InvalidOperationException("Stop the current session first.");
        var selected=Selected();var current=await Adb(new[]{"devices","-l"});
        if(current.Exit!=0||!Commands.Devices(current.Output).Contains(selected))throw new InvalidOperationException("Phone is not currently authorized and connected.");
        if(MessageBox.Show(this,"Start a visible session with your own selected phone? "+(off.IsChecked==true?"Its physical display will be turned off. ":"")+"Stop at any time.","Confirm mirroring",MessageBoxButton.YesNo,MessageBoxImage.Question)!=MessageBoxResult.Yes)return;
        var info=Info(Engine("scrcpy.exe"),Commands.Mirror(selected,preset.SelectedIndex,off.IsChecked==true,audio.IsChecked==true,top.IsChecked==true));
        info.CreateNoWindow=true;info.RedirectStandardError=true;info.RedirectStandardOutput=true;
        mirror?.Dispose();var p=Process.Start(info)??throw new InvalidOperationException("Cannot start scrcpy.");
        mirror=p;status.Text="Mirror process running — use Stop to end session.";
        _=Observe(p);
    }
    async Task Observe(Process p)
    {
        try{
            var stdout=p.StandardOutput.ReadToEndAsync();var stderr=p.StandardError.ReadToEndAsync();
            await p.WaitForExitAsync();var msg=(await stdout)+"\n"+(await stderr);
            if(ReferenceEquals(mirror,p)){status.Text="Mirror stopped (exit "+p.ExitCode+").";Write(msg);mirror=null;}
        }catch(Exception){if(ReferenceEquals(mirror,p)){mirror=null;status.Text="Mirror ended; diagnostics unavailable.";}}finally{p.Dispose();}
    }
    async Task Stop()
    {
        var p=mirror;if(p is null)return;
        try{if(!p.HasExited){p.CloseMainWindow();using var c=new CancellationTokenSource(TimeSpan.FromSeconds(3));try{await p.WaitForExitAsync(c.Token);}catch(OperationCanceledException){if(!p.HasExited)p.Kill();}}}catch(InvalidOperationException){}
        status.Text="Stop requested. Restore display normally on phone if needed.";
    }
    async Task Disconnect()
    {
        var s=Selected();if(mirror is not null&&!mirror.HasExited)throw new InvalidOperationException("Stop the mirror first.");
        var r=await Adb(new[]{"disconnect",s});Write(r.Output);await Refresh();
    }
    async Task CloseAfterStop(){await Stop();if(mirror is null||mirror.HasExited)Close();}
}
