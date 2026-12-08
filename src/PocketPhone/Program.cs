using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Net.NetworkInformation;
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
    readonly ComboBox devices = new(), preset = new(), transport = new();
    readonly TextBlock routeStatus = new(){TextWrapping=TextWrapping.Wrap};
    int Mode => transport.SelectedIndex;
    bool Usb => Mode == 2;
    bool Tether => Mode == 1;
    readonly CheckBox off = new(){Content="Turn physical display off (explicit opt-in)"}, audio = new(){Content="Forward audio",IsChecked=true},
        top = new(){Content="Keep mirror always on top",IsChecked=true};
    readonly StackPanel panel = new();
    readonly TextBlock status = new(){Text="Idle — no active mirror",TextWrapping=TextWrapping.Wrap};
    readonly List<Button> actions = new();
    Process? mirror;
    UsbRelay? relay;
    readonly TextBlock relayStatus = new(){Text="PC internet sharing off",TextWrapping=TextWrapping.Wrap};
    bool busy;
    public MainWindow()
    {
        Title="PocketPhone v0.3 | Phase 2 development"; Width=660; Height=760; MinWidth=480; MinHeight=480;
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
        Label("Connection mode",transport);
        foreach(var name in new[]{"Wireless Wi-Fi","USB tethering (experimental LAN)","Direct USB"}) transport.Items.Add(name);
        transport.SelectedIndex=0;
        panel.Children.Add(routeStatus);
        routeStatus.Text="Use the same trusted Wi-Fi network. Android approval is required.";
        transport.SelectionChanged+=(_,__)=>{
            devices.Items.Clear();
            routeStatus.Text=Usb ? "Connect one phone by USB data cable and approve USB debugging on it. No network pairing needed." :
                Tether ? "Enable USB tethering on your phone. Requires reachable modern wireless debugging over the tether adapter; not guaranteed. Check route before starting." :
                "Use the same trusted Wi-Fi network. Android approval is required.";
        };
        Label("Pairing address (IPv4:port from pairing dialog)",pairing); Label("Six-digit pairing code",code); Add("Pair with phone approval",Pair);
        Label("Connection address (IPv4:port from Wireless debugging page)",endpoint); Add("Connect to previously paired phone",Connect);
        Add("Check network route",()=>{if(Usb)throw new InvalidOperationException("Direct USB does not use a network route."); Write(Route(endpoint.Text.Trim()));return Task.CompletedTask;});
        Add("Show local ADB discovery",async()=>{var r=await Adb(new[]{"mdns","services"}); Write(r.Output);});
        Label("Authorized device (select explicitly)",devices); Add("Refresh connected devices",Refresh);
        panel.Children.Add(new TextBlock{Text="PC internet → phone (experimental USB Relay)",FontWeight=FontWeights.Bold,Margin=new Thickness(0,12,0,4)});
        panel.Children.Add(new TextBlock{Text="Direct USB only. Uses Android VPN with your approval; may replace your current VPN. IPv4 only. No automatic reconnect.",TextWrapping=TextWrapping.Wrap});
        Add("Start PC internet sharing",StartRelay);
        Add("Stop PC internet sharing",StopRelay);
        panel.Children.Add(relayStatus);
        Label("Performance preset",preset); foreach(var s in new[]{"Battery saver","Balanced","Performance"})preset.Items.Add(s); preset.SelectedIndex=1;
        panel.Children.Add(top);panel.Children.Add(audio);panel.Children.Add(off);
        Add("Start visible mirror",Start);
        Add("Stop mirror",Stop,false);
        Add("Disconnect selected transport",Disconnect);
        panel.Children.Add(status);
        log.IsReadOnly=true;log.Height=95;log.TextWrapping=TextWrapping.Wrap;log.VerticalScrollBarVisibility=ScrollBarVisibility.Auto;
        Label("Session messages (pairing codes omitted)",log);
        Closing+=(_,e)=>{if(busy){e.Cancel=true;return;} if(relay is not null || (mirror is not null && !mirror.HasExited)){e.Cancel=true;_ = CloseAfterStop();}};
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
        if(Usb)throw new InvalidOperationException("Direct USB uses the phone’s own USB debugging approval, not a pairing code.");
        string addr=pairing.Text.Trim(), pin=code.Password;code.Clear();
        if(!Commands.Endpoint(addr)||!Commands.PairCode(pin))throw new InvalidOperationException("Enter the private IPv4 pairing address and six-digit code displayed on your phone.");
        var r=await Adb(new[]{"pair",addr},pin);
        Write(r.Exit==0 && r.Output.Contains("Successfully paired",StringComparison.OrdinalIgnoreCase)?"Pairing successful. Refresh devices or use the connection address.":"Pairing not confirmed. Check the pairing dialog, code and network.");
    }
    async Task Connect()
    {
        if(Usb)throw new InvalidOperationException("Direct USB: plug in your phone, approve debugging, and refresh.");
        string addr=endpoint.Text.Trim();if(!Commands.Endpoint(addr))throw new InvalidOperationException("Enter the private IPv4 connection address (not the pairing port).");
        var r=await Adb(new[]{"connect",addr});await Refresh();Write(r.Output+(Tether?"\n"+Route(addr):""));
    }
    static string Route(string address)
    {
        if(!Commands.Endpoint(address))throw new InvalidOperationException("Enter the connection address shown by Android (not pairing port).");
        var parts=address.Split(':');
        using var socket=new Socket(AddressFamily.InterNetwork,SocketType.Dgram,ProtocolType.Udp);
        socket.Connect(new IPEndPoint(IPAddress.Parse(parts[0]),int.Parse(parts[1])));
        var local=((IPEndPoint)socket.LocalEndPoint!).Address;
        var nic=NetworkInterface.GetAllNetworkInterfaces().FirstOrDefault(n=>
            n.GetIPProperties().UnicastAddresses.Any(u=>u.Address.Equals(local)));
        return "Windows route: "+(nic?.Name??"unknown adapter")+" ("+(nic?.Description??"unknown")+
            "), local IP "+local+". Route estimate only; this does not prove ADB uses USB tethering.";
    }
    async Task<string[]> Ready(int mode)
    {
        var r=await Adb(new[]{"devices","-l"});
        if(r.Exit!=0)throw new InvalidOperationException("ADB device listing failed.");
        if(mode==2)
        {
            var d=await Adb(new[]{"-d","get-serialno"});
            var serial=d.Exit==0?Commands.UsbDevice(r.Output,d.Output.Trim()):null;
            return serial is null?Array.Empty<string>():new[]{serial};
        }
        var ready=Commands.Devices(r.Output);
        return mode==1?ready.Where(Commands.Endpoint).ToArray():ready;
    }
    async Task Refresh()
    {
        string? previous=devices.SelectedItem as string;
        int mode=Mode;
        var ready=await Ready(mode);
        if(mode!=Mode)return;
        devices.Items.Clear();foreach(var s in ready)devices.Items.Add(s);
        if(previous is not null&&devices.Items.Contains(previous))devices.SelectedItem=previous;
        Write(ready.Length+" authorized device(s). Select your phone explicitly."+
            (mode==2&&ready.Length==0?" Connect one USB debugging-approved phone, check the cable/driver and approve the prompt on Android.":""));
    }
    string Selected()=>devices.SelectedItem as string??throw new InvalidOperationException("Select your own authorized phone.");
    async Task Start()
    {
        if(mirror is not null&&!mirror.HasExited)throw new InvalidOperationException("Stop the current session first.");
        var selected=Selected();int mode=Mode;
        if(!(await Ready(mode)).Contains(selected)||mode!=Mode||!Equals(devices.SelectedItem,selected))throw new InvalidOperationException("Phone is not currently authorized and connected in the selected mode.");
        var route=mode==1?"\n"+Route(selected)+"\nContinue only if the intended adapter is in use.":"";
        if(mode==2&&!Commands.UsbSerial(selected))throw new InvalidOperationException("USB device selection failed.");
        if(MessageBox.Show(this,"Start a visible session with your own selected phone? "+(off.IsChecked==true?"Its physical display will be turned off. ":"")+"Stop at any time."+route,"Confirm mirroring",MessageBoxButton.YesNo,MessageBoxImage.Question)!=MessageBoxResult.Yes)return;
        var info=Info(Engine("scrcpy.exe"),Commands.Mirror(selected,preset.SelectedIndex,off.IsChecked==true,audio.IsChecked==true,top.IsChecked==true,mode==2));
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
        if(relay is not null)throw new InvalidOperationException("Stop internet sharing first.");
        var s=Selected();if(mirror is not null&&!mirror.HasExited)throw new InvalidOperationException("Stop the mirror first.");
        if(Usb)throw new InvalidOperationException("Direct USB: stop mirroring and unplug the cable; revoke USB debugging authorization on the phone if desired.");
        var r=await Adb(new[]{"disconnect",s});Write(r.Output);await Refresh();
    }
    async Task StartRelay()
    {
        if(relay is not null)throw new InvalidOperationException("Stop the existing internet sharing session first.");
        if(!Usb)throw new InvalidOperationException("Choose Direct USB first.");
        string selected=Selected();
        if(!(await Ready(2)).Contains(selected)||!Usb||!Equals(devices.SelectedItem,selected))throw new InvalidOperationException("Select your one authorized USB phone.");
        if(MessageBox.Show(this,"Share this PC's internet with your selected phone? USB Relay is unsigned alpha software and installs its companion APK. Android VPN approval is required; existing VPN may disconnect. Only use a trusted PC. Continue?","PC internet sharing",MessageBoxButton.YesNo,MessageBoxImage.Warning)!=MessageBoxResult.Yes)return;
        transport.IsEnabled=false;devices.IsEnabled=false;
        var current=new UsbRelay(selected,message=>Dispatcher.InvokeAsync(()=>relayStatus.Text=message));
        relay=current;
        try{await current.Start(Engine("adb.exe"));}
        catch{relay=null;transport.IsEnabled=true;devices.IsEnabled=true;await current.DisposeAsync();throw;}
    }
    async Task StopRelay()
    {
        var current=relay;if(current is null)return;
        try{await current.DisposeAsync();}
        finally{relay=null;transport.IsEnabled=true;devices.IsEnabled=true;}
    }
    async Task CloseAfterStop()
    {
        busy=true;
        try{await StopRelay();await Stop();}
        catch(Exception ex){Write(ex.Message);return;}
        finally{busy=false;}
        if(relay is null&&(mirror is null||mirror.HasExited))Close();
    }
}
