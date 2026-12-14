using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;
using Windows.Devices.Enumeration;
using System.Text;

namespace Pulse;

// Generic Device Controls / Battery Strength and Battery System / RelativeStateOfCharge.
// Only descriptor-declared, single-value Feature fields. No output reports.
sealed class Hid : IAdapter
{
    public async Task<List<Reading>> Scan()
    {
        HidD_GetHidGuid(out var guid);
        var list = await DeviceInformation.FindAllAsync($"System.Devices.InterfaceClassGuid:=\"{guid:B}\"",
            new[] { Properties.Container, Properties.Manufacturer, Properties.Battery });
        List<Reading> rows = [];
        foreach (var d in list)
        {
            var (vid, pid) = Receiver.Ids(d.Id);
            var row = new Reading(DeviceIdentity.ForHid(d, vid, pid), d.Name, Source.Hid, d.Level(),
                Maker: d.Value(Properties.Manufacturer), Vid: vid, Pid: pid)
            { LegacyId = Reading.Key(d.Id), Interfaces = [new HidInfo()] };
            try { rows.Add(Inspect(d.Id, row)); }
            catch { rows.Add(row with { Error = Reason.Failed }); }
        }
        return rows;
    }
    static Reading Inspect(string path, Reading row)
    {
        using var file = CreateFileW(path, 0, 3, 0, 3, 0, 0);
        if (file.IsInvalid) return Failure(row);

        var a = new Attributes { Size = Marshal.SizeOf<Attributes>() };
        if (HidD_GetAttributes(file, ref a)) row = row with { Vid = a.Vid, Pid = a.Pid };
        StringBuilder text = new(256);
        if (HidD_GetManufacturerString(file, text, 512)) row = row with { Maker = text.ToString() };
        text.Clear();
        if (HidD_GetProductString(file, text, 512)) row = row with { Model = text.ToString() };
        if (!HidD_GetPreparsedData(file, out var data)) return Failure(row);
        try
        {
            var caps = new short[32];
            if (HidP_GetCaps(data, caps) != Success) return row with { Error = Reason.Failed };
            row = row with { Interfaces = [new HidInfo((ushort)caps[1], (ushort)caps[0], (ushort)caps[2], (ushort)caps[3], (ushort)caps[4])] };
            if (row.Level != null || caps[4] <= 0 || caps[30] <= 0) return row;
            ushort count = (ushort)caps[30];
            var values = new byte[count * 72];
            if (HidP_GetValueCaps(Feature, values, ref count, data) != Success) return row;
            for (int i = 0; i < count * 72; i += 72)
            {
                ushort Word(int offset) => BitConverter.ToUInt16(values, i + offset);
                var page = Word(0);
                var usage = Word(56);
                if (!Protocols.BatteryField(values, i, out int max)) continue;
                var bytes = new byte[caps[4]];
                bytes[0] = values[i + 2];
                if (!HidD_GetFeature(file, bytes, bytes.Length)) return Failure(row);
                if (HidP_GetUsageValue(Feature, page, Word(6), usage, out uint v, data, bytes, bytes.Length) == Success)
                    return v <= max ? row with { Level = Reading.Capacity((int)v, max) } : row with { Error = Reason.Invalid };
            }
            return row;
        }
        finally { HidD_FreePreparsedData(data); }
    }

    static Reading Failure(Reading row)
    {
        int error = Marshal.GetLastPInvokeError();
        return row with
        {
            Error = row.Level.HasValue ? Reason.None : Receiver.Failure(error),
            Interfaces = [row.Interfaces[0] with { Win32 = error }]
        };
    }

    const int Feature = 2, Success = 0x110000;
    [StructLayout(LayoutKind.Sequential)] struct Attributes { public int Size; public ushort Vid, Pid, Version; }
    [DllImport("kernel32", SetLastError = true, CharSet = CharSet.Unicode, ExactSpelling = true)] static extern SafeFileHandle CreateFileW(string path, int access, int share, nint security, int disposition, int flags, nint template);
    [DllImport("hid")] static extern void HidD_GetHidGuid(out Guid guid);
    [DllImport("hid")][return: MarshalAs(UnmanagedType.U1)] static extern bool HidD_GetAttributes(SafeFileHandle h, ref Attributes info);
    [DllImport("hid", CharSet = CharSet.Unicode, ExactSpelling = true)][return: MarshalAs(UnmanagedType.U1)] static extern bool HidD_GetManufacturerString(SafeFileHandle h, StringBuilder name, int length);
    [DllImport("hid", CharSet = CharSet.Unicode, ExactSpelling = true)][return: MarshalAs(UnmanagedType.U1)] static extern bool HidD_GetProductString(SafeFileHandle h, StringBuilder name, int length);
    [DllImport("hid", SetLastError = true)][return: MarshalAs(UnmanagedType.U1)] static extern bool HidD_GetPreparsedData(SafeFileHandle h, out nint data);
    [DllImport("hid")][return: MarshalAs(UnmanagedType.U1)] static extern bool HidD_FreePreparsedData(nint data);
    [DllImport("hid", SetLastError = true)][return: MarshalAs(UnmanagedType.U1)] static extern bool HidD_GetFeature(SafeFileHandle h, [In, Out] byte[] bytes, int length);
    [DllImport("hid")] static extern int HidP_GetCaps(nint data, [Out] short[] caps);
    [DllImport("hid")] static extern int HidP_GetValueCaps(int type, [Out] byte[] caps, ref ushort count, nint data);
    [DllImport("hid")] static extern int HidP_GetUsageValue(int type, ushort page, ushort link, ushort usage, out uint value, nint data, byte[] buffer, int length);
}
