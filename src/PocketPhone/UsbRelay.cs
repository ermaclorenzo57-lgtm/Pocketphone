using System.Collections.Concurrent;
using System.Diagnostics;
using System.IO;
using System.Security.Cryptography;
using System.Text.Json;
namespace PocketPhone;

// Adapter for the pinned USB Relay v0.4.0-alpha.1 private stdio API.
internal sealed class UsbRelay : IAsyncDisposable
{
    const string EngineHash = "e6feef0b6f59d2c157ddff4e09b2c19a739136e2b8f37f3dd6e2cf1dd2046bcb";
    const string ApkHash = "bcd66e77de4b80903b3ef790fba757621b46e454f8cc6dc7ab4c448607373192";
    readonly Action<string> report;
    readonly ConcurrentDictionary<int,TaskCompletionSource<bool>> pending = new();
    readonly TaskCompletionSource<bool> ready = new(TaskCreationOptions.RunContinuationsAsynchronously);
    readonly string serial;
    Process? process;
    Task? reader, stderr;
    int sequence;
    public UsbRelay(string serial, Action<string> report) { this.serial=serial; this.report=report; }
    static void Verify(string path,string expected)
    {
        using var f=File.OpenRead(path);
        if(!Convert.ToHexString(SHA256.HashData(f)).Equals(expected,StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("USB Relay asset checksum mismatch. Re-extract an official PocketPhone build.");
    }
    public async Task Start(string adb)
    {
        if(process is not null)throw new InvalidOperationException("Internet sharing is already running.");
        var dir=Path.Combine(AppContext.BaseDirectory,"engine","tether");
        var exe=Path.Combine(dir,"usb-relayd.exe");
        Verify(exe,EngineHash);Verify(Path.Combine(dir,"usb-transfer-lab.apk"),ApkHash);
        var data=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"PocketPhone","relay-v030");
        var info=new ProcessStartInfo(exe){UseShellExecute=false,CreateNoWindow=true,WorkingDirectory=dir,RedirectStandardInput=true,RedirectStandardOutput=true,RedirectStandardError=true};
        foreach(var arg in new[]{"--adb",adb,"--assets",dir,"--data",data,"--companion-package","io.github.enesoglu.usbrelay"})info.ArgumentList.Add(arg);
        process=Process.Start(info)??throw new InvalidOperationException("Could not start USB Relay.");
        var p=process;
        reader=Read(p);
        stderr=p.StandardError.ReadToEndAsync();
        try
        {
            // Never connect until the full explicit safe settings are acknowledged.
            await ready.Task.WaitAsync(TimeSpan.FromSeconds(15));
            await Send(new {id=Next(),method="settings",settings=new {adbPath=adb,autoConnect=false,startWithWindows=false,startMinimized=false,minimizeToTray=false,closeToTray=false,allowLAN=false,dns="1.1.1.1"}});
            await Send(new {id=Next(),method="connect",serial,remember=true});
        }
        catch { await DisposeAsync(); throw; }
    }
    int Next()=>Interlocked.Increment(ref sequence);
    async Task Send<T>(T command)
    {
        var json=JsonSerializer.Serialize(command);
        int id=JsonDocument.Parse(json).RootElement.GetProperty("id").GetInt32();
        var t=new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        pending[id]=t;
        try{
            var p=process??throw new InvalidOperationException("Relay is not running.");
            await p.StandardInput.WriteLineAsync(json);
            await p.StandardInput.FlushAsync();
            if(!await t.Task.WaitAsync(TimeSpan.FromSeconds(12)))throw new InvalidOperationException("USB Relay rejected the request. Check phone approval and connection.");
        }finally{pending.TryRemove(id,out _);}
    }
    async Task Read(Process p)
    {
        try{
            while(await p.StandardOutput.ReadLineAsync() is string line)
            {
                using var doc=JsonDocument.Parse(line);var root=doc.RootElement;
                var type=root.GetProperty("type").GetString();
                if(type=="result"&&root.TryGetProperty("id",out var i)&&pending.TryGetValue(i.GetInt32(),out var t))
                    t.TrySetResult(root.GetProperty("ok").GetBoolean());
                else if(type=="snapshot")
                {
                    var state=root.GetProperty("state");
                    if(state.TryGetProperty("devices",out var devices))
                        foreach(var d in devices.EnumerateArray())
                            if(d.TryGetProperty("serial",out var s)&&s.GetString()==serial&&d.TryGetProperty("state",out var ds)&&ds.GetString()=="device")ready.TrySetResult(true);
                    var label=state.GetProperty("state").GetString();
                    var active=state.TryGetProperty("serial",out var a)?a.GetString():null;
                    if(!string.IsNullOrEmpty(active)&&active!=serial)
                    {
                        report("Unexpected relay device. Stop internet sharing immediately.");
                        ready.TrySetException(new InvalidOperationException("Unexpected relay device."));
                        continue;
                    }
                    var down=state.TryGetProperty("downloadMbps",out var dn)?dn.GetDouble():0;
                    var up=state.TryGetProperty("uploadMbps",out var un)?un.GetDouble():0;
                    report(label switch{
                        "connected"=>$"Internet sharing connected · ↓ {down:F1} Mbps · ↑ {up:F1} Mbps",
                        "waiting_for_phone"=>"On your phone: open USB Relay, tap Connect and approve the VPN dialog.",
                        "connecting"=>"Preparing authorized USB connection…",
                        "security_error"=>"Phone identity changed. Stop and review trust in USB Relay.",
                        "approval_required"=>"Phone approval required; stop and retry manually.",
                        "adb_unavailable"=>"ADB unavailable. Check USB cable and approval.",
                        "error"=>"Relay error. Stop, check phone and retry.",
                        "reconnecting"=>"USB interrupted. Stop and reconnect manually.",
                        _=>"Relay idle / disconnected"
                    });
                }
                else if(type=="fatal") {ready.TrySetException(new InvalidOperationException("USB Relay initialization failed."));report("Relay initialization failed.");}
            }
        }catch(Exception){report("Relay communication ended.");}
        finally{
            ready.TrySetException(new InvalidOperationException("USB Relay stopped before device approval."));
            foreach(var t in pending.Values)t.TrySetException(new InvalidOperationException("USB Relay stopped."));
        }
    }
    public async ValueTask DisposeAsync()
    {
        var p=process;if(p is null)return;
        bool forced=false;
        try{
            if(!p.HasExited){
                try{await p.StandardInput.WriteLineAsync("{\"id\":0,\"method\":\"shutdown\"}");await p.StandardInput.FlushAsync();p.StandardInput.Close();}catch(IOException){}
                try{await p.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(12));}
                catch(TimeoutException){forced=true;if(!p.HasExited)p.Kill();await p.WaitForExitAsync();}
            }
            if(reader is not null)await reader;
            if(stderr is not null)await stderr;
        }finally{p.Dispose();process=null;report(forced?"Relay forced to stop. Disconnect VPN on phone if still active.":"Internet sharing stopped. Phone may return to Wi-Fi/mobile data.");}
    }
}
