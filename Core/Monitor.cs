using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Pulse;

public enum Source { Bluetooth, BLE, Gatt, Hid, GameController, Windows }
public enum Reason { None, Offline, NoData, Denied, Invalid, Failed, Timeout, Busy }
public record Reading(string Id, string Model, Source Source, int? Level = null, bool? Charging = null,
    Reason Error = Reason.NoData, string Maker = "", ushort? Vid = null, ushort? Pid = null)
{
    [JsonIgnore] public bool? Connected { get; init; }
    [JsonIgnore] public string? LegacyId { get; init; }
    [JsonIgnore] public HidInfo[] Interfaces { get; init; } = [];
    public static string Key(string raw) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(raw)));
    public Reading Checked() => Error == Reason.Offline ? this with { Level = null, Charging = null }
        : Level is < 0 or > 100 ? this with { Level = null, Error = Reason.Invalid }
        : Level.HasValue ? this with { Error = Reason.None }
        : Error == Reason.None ? this with { Error = Reason.NoData } : this;
    public static int? Capacity(int? remaining, int? full) =>
        remaining is >= 0 && full is > 0 && remaining <= full ?
        (int)Math.Round(remaining.Value * 100d / full.Value) : null;
}

public interface IAdapter
{
    Task<List<Reading>> Scan();
}

public record Sample(DateTimeOffset Time, int Level, bool? Charging);
public class Device
{
    public required Reading Data { get; set; }
    public string Alias { get; set; } = "";
    public bool Hidden { get; set; }
    public bool AutoHidden { get; set; }
    public int Threshold { get; set; } = 20;
    public DateTimeOffset Seen { get; set; }
    public List<Sample> History { get; set; } = [];
    [JsonIgnore] public string Name => string.IsNullOrWhiteSpace(Alias) ? Data.Model : Alias;
    [JsonIgnore] public string Percent => Data.Level is int n ? $"{n}%" : "—";
    bool warned;
    int start;
    public bool Update(Reading input, DateTimeOffset now)
    {
        Data = input.Checked();
        if (Data.Error != Reason.Offline) Seen = now;
        if (Data.Level is not int n) { start = History.Count; return false; }
        var last = History.LastOrDefault();
        if (last == null || last.Level < n || last.Charging != Data.Charging || now - last.Time > TimeSpan.FromMinutes(15))
            start = History.Count;
        if (last == null || start == History.Count || last.Level != n || last.Charging != Data.Charging ||
            now - last.Time >= TimeSpan.FromMinutes(5))
            History.Add(new(now, n, Data.Charging));
        if (History.Count > 1000) { History.RemoveAt(0); start = Math.Max(0, start - 1); }
        if (n > Threshold || Data.Charging == true) warned = false;
        else if (!warned && !Hidden && Threshold > 0) return warned = true;
        return false;
    }

    [JsonIgnore]
    public double? Hours
    {
        get
        {
            if (Data.Level is not int n || History.Count - start < 4 || Data.Charging == true) return null;
            var first = History[start];
            var span = (History[^1].Time - first.Time).TotalHours;
            int drop = first.Level - n;
            return span >= .5 && drop >= 3 ? n * span / drop : null;
        }
    }
    public void Disconnect() { start = History.Count; Data = (Data with { Error = Reason.Offline }).Checked(); }
}

public enum Mode { Minimal, Compact, Detailed, Rings, Horizontal, Vertical }
public class Dashboard
{
    public List<Device> Devices { get; set; } = [];
    public Mode Mode { get; set; } = Mode.Rings;
    public int Theme { get; set; }
    public bool Russian { get; set; } = System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ru";
    public string Accent { get; set; } = "#70EDBD";
    public bool Locked { get; set; }
    public int Layer { get; set; }
    public double Scale { get; set; } = 1;
    public double Opacity { get; set; } = .95;
    public double? X { get; set; }
    public double? Y { get; set; }

    public List<Device> Apply(IEnumerable<Reading> rows, DateTimeOffset now)
    {
        List<Device> alerts = [];
        var readings = rows.Select(r => r.Checked()).ToArray();
        var current = readings.GroupBy(r => r.Id).Select(g => Receiver.Merge(g)).ToDictionary(r => r.Id);
        // Old builds used a hash per HID interface. Only migrate exact matches from this scan.
        foreach (var r in readings.Where(r => r.LegacyId != null && !current.ContainsKey(r.LegacyId)))
        {
            var old = Devices.Find(d => d.Data.Source == Source.Hid && d.Data.Id == r.LegacyId);
            if (old == null) continue;
            var target = Devices.Find(d => d.Data.Id == r.Id);
            if (target == null) old.Data = old.Data with { Id = r.Id };
            else if (old.History.Count == 0 && old.Alias == "" && old.Threshold == 20 && old.Hidden)
                Devices.Remove(old);
            else if (target.History.Count == 0 && target.Alias == "" && target.Threshold == 20 && target.Hidden)
            {
                Devices.Remove(target);
                old.Data = old.Data with { Id = r.Id };
            }
        }
        foreach (var d in Devices)
            if (!current.ContainsKey(d.Data.Id)) d.Disconnect();
        foreach (var r in current.Values)
        {
            var d = Devices.Find(x => x.Data.Id == r.Id);
            if (d == null)
            {
                bool autoHide = r.Source == Source.Hid && r.Level == null;
                d = new() { Data = r, Hidden = autoHide, AutoHidden = autoHide };
                Devices.Add(d);
            }
            if (d.AutoHidden && r.Level.HasValue) d.AutoHidden = d.Hidden = false;
            if (d.Update(r, now)) alerts.Add(d);
        }
        return alerts;
    }

    // Only numeric hardware IDs and closed vocabularies may leave the machine.
    public string Report() => JsonSerializer.Serialize(Devices.Select(d => new
    {
        source = d.Data.Source.ToString(),
        vid = d.Data.Vid?.ToString("X4"),
        pid = d.Data.Pid?.ToString("X4"),
        status = d.Data.Error.ToString(),
        hid = d.Data.Interfaces
    }), new JsonSerializerOptions { WriteIndented = true });
}
