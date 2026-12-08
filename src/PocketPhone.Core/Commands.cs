using System.Net;
using System.Net.Sockets;
using System.Text.RegularExpressions;
namespace PocketPhone.Core;
public static class Commands
{
    public static bool Endpoint(string value)
    {
        var parts = value.Split(':');
        if (parts.Length != 2 || !Regex.IsMatch(parts[0], @"^\d{1,3}(\.\d{1,3}){3}$") ||
            !IPAddress.TryParse(parts[0], out var ip) || ip.AddressFamily != AddressFamily.InterNetwork ||
            !int.TryParse(parts[1], out int port) || port < 1 || port > 65535 || port == 5555) return false;
        var b = ip.GetAddressBytes();
        return b[0] == 10 || (b[0] == 172 && b[1] >= 16 && b[1] <= 31) ||
               (b[0] == 192 && b[1] == 168) || (b[0] == 169 && b[1] == 254);
    }
    public static bool PairCode(string code) => Regex.IsMatch(code, @"^[0-9]{6}$");
    public static bool WirelessSerial(string s) => Endpoint(s) ||
        Regex.IsMatch(s, @"^adb-[A-Za-z0-9_-]+\._adb-tls-connect\._tcp\.?$");
    public static string[] Devices(string output) => output.Split('\n')
        .Select(s => s.Trim().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
        .Where(s => s.Length >= 2 && s[1] == "device" && WirelessSerial(s[0]))
        .Select(s => s[0]).Distinct().ToArray();
    public static string[] Mirror(string serial, int preset, bool screenOff, bool audio, bool top)
    {
        if (!WirelessSerial(serial)) throw new ArgumentException("Select an authorized wireless device.");
        var profile = preset switch { 0 => new[]{"--max-size=720","--max-fps=24","--video-bit-rate=2M"},
            1 => new[]{"--max-size=1280","--max-fps=30","--video-bit-rate=4M"},
            2 => new[]{"--max-size=1920","--max-fps=60","--video-bit-rate=8M"},
            _ => throw new ArgumentOutOfRangeException(nameof(preset)) };
        var args = new List<string>{"--serial",serial,"--window-title=PocketPhone — authorized session","--window-width=320","--no-clipboard-autosync"};
        args.AddRange(profile);
        if (top) args.Add("--always-on-top");
        if (screenOff) { args.Add("--turn-screen-off"); args.Add("--keep-active"); }
        if (!audio) args.Add("--no-audio");
        return args.ToArray();
    }
}
