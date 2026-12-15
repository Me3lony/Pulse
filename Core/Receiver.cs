using System.Text.RegularExpressions;

namespace Pulse;

// Descriptor metadata only. Never store report payloads or device paths.
public record HidInfo(ushort? Page = null, ushort? Usage = null, ushort? Input = null,
    ushort? Output = null, ushort? Feature = null, int? Win32 = null);

public static partial class Receiver
{
    [GeneratedRegex(@"(?:^|[#\\&])VID_([0-9A-F]{4})&PID_([0-9A-F]{4})(?=[&#\\]|$)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex HardwareIds();

    public static (ushort? Vid, ushort? Pid) Ids(string path)
    {
        var match = HardwareIds().Match(path);
        if (!match.Success) return (null, null);
        return (Convert.ToUInt16(match.Groups[1].Value, 16), Convert.ToUInt16(match.Groups[2].Value, 16));
    }

    public static string? Container(string raw) =>
        Guid.TryParse(raw, out var guid) && guid != Guid.Empty &&
        guid != new Guid("00000000-0000-0000-ffff-ffffffffffff") ? Reading.Key(guid.ToString()) : null;

    // A composite USB parent identifies one physical instance. Never group by model or VID/PID.
    public static string? PhysicalUsb(string instance, ushort? vid, ushort? pid)
    {
        if (vid == null || pid == null) return null;
        var prefix = $@"USB\VID_{vid:X4}&PID_{pid:X4}\";
        return instance.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) && instance.Length > prefix.Length
            ? Reading.Key(instance.ToUpperInvariant()) : null;
    }

    public static Reason Failure(int error) => error switch
    {
        5 => Reason.Denied,
        32 or 33 => Reason.Busy,
        2 or 1167 => Reason.Offline,
        121 or 1460 => Reason.Timeout,
        _ => Reason.Failed
    };

    public static Reading Merge(IEnumerable<Reading> group)
    {
        var rows = group.Select(r => r.Checked()).ToArray();
        // Windows may expose both Classic and BLE endpoints for one physical device.
        // An offline sibling must not hide a connected endpoint or its Windows reading.
        bool Radio(Reading r) => r.Source is Source.BLE or Source.Bluetooth or Source.Gatt;
        bool connected = rows.Any(r => Radio(r) && r.Connected == true && r.Error != Reason.Offline);
        bool hasLiveLevel = rows.Any(r => r.Level.HasValue && r.Source != Source.Windows);
        bool preferOffline = !connected && !hasLiveLevel;
        var best = rows.OrderByDescending(r => r.Source == Source.Gatt && r.Level.HasValue)
            .ThenByDescending(r => preferOffline && r.Error == Reason.Offline && Radio(r))
            .ThenByDescending(r => r.Level.HasValue)
            .ThenByDescending(r => r.Connected == true && r.Error != Reason.Offline)
            .ThenByDescending(r => r.Error == Reason.NoData)
            .ThenBy(r => r.Error == Reason.Offline).First();
        var hid = rows.FirstOrDefault(r => r.Source == Source.Hid && r.Vid.HasValue && r.Pid.HasValue);
        return best with
        {
            Vid = best.Vid ?? hid?.Vid,
            Pid = best.Pid ?? hid?.Pid,
            Maker = string.IsNullOrWhiteSpace(best.Maker) ? hid?.Maker ?? "" : best.Maker,
            Interfaces = rows.SelectMany(r => r.Interfaces).ToArray()
        };
    }
}
