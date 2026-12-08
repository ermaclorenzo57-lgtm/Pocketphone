using PocketPhone.Core;
static void Check(bool b,string name){if(!b)throw new Exception(name);Console.WriteLine("PASS "+name);}
Check(Commands.Endpoint("192.168.1.3:37123"),"private IPv4");
Check(!Commands.Endpoint("8.8.8.8:37123"),"reject public");
Check(!Commands.Endpoint("192.168.1.3:5555"),"reject legacy");
Check(!Commands.Endpoint("192.168.1.3:70000"),"reject invalid port");
Check(!Commands.Endpoint("192.168.1.3:42;echo"),"reject injected endpoint");
Check(Commands.PairCode("012345")&&!Commands.PairCode("12345"),"pair code");
var ids=Commands.Devices("List of devices attached\n192.168.1.3:37123 device model:phone\nusb123 device\n192.168.1.4:37123 offline\nadb-ABC-xyz._adb-tls-connect._tcp device\n");
Check(ids.Length==2,"only ready wireless devices");
var argsOff=Commands.Mirror(ids[0],1,true,false,true);
Check(argsOff.Contains("--turn-screen-off")&&argsOff.Contains("--keep-active")&&argsOff.Contains("--no-audio"),"explicit screen-off mode");
var argsOn=Commands.Mirror(ids[0],0,false,true,false);
Check(!argsOn.Contains("--turn-screen-off")&&!argsOn.Contains("--keep-active")&&argsOn.Contains("--no-clipboard-autosync"),"normal mode and privacy defaults");
try{Commands.Mirror("unknown",1,false,true,true);throw new Exception("invalid serial accepted");}catch(ArgumentException){Console.WriteLine("PASS invalid serial");}

Check(Commands.UsbDevice("USB123 device usb:1-2\n","USB123")=="USB123","ready USB identified by physical selector");
Check(Commands.UsbDevice("USB123 unauthorized usb:1-2\n","USB123")==null,"reject unauthorized USB");
Check(Commands.UsbDevice("USB123 offline\n","USB123")==null,"reject offline USB");
Check(Commands.UsbDevice("emulator-5554 device\n","emulator-5554")==null,"reject emulator");
Check(Commands.UsbDevice("USB123 device\n","OTHER")==null,"reject unlisted USB");
Check(Commands.UsbDevice("192.168.1.3:37123 device\n","192.168.1.3:37123")==null,"reject network in USB selector");
Check(Commands.Mirror("USB123",1,false,true,true,true).Contains("USB123"),"explicit USB mirror serial");
try{Commands.Mirror("USB123;bad",1,false,true,true,true);throw new Exception("invalid USB serial accepted");}catch(ArgumentException){Console.WriteLine("PASS reject injected USB serial");}
