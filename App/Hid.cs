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
            var row = new Reading(d.Identity(), d.Name, Source.Hid, d.Level(), Maker: d.Value(Properties.Manufacturer));
            try { rows.Add(Inspect(d.Id, row)); }
            catch { rows.Add(row with { Error = Reason.Failed }); }
        }
        return rows;
    }
    static Reading Inspect(string path, Reading row)
    {
        using var file = CreateFileW(path, 0, 3, 0, 3, 0, 0);
        if (file.IsInvalid) return row with { Error = Reason.Denied };
        var a = new Attributes { Size = Marshal.SizeOf<Attributes>() };
        if (HidD_GetAttributes(file, ref a)) row = row with { Vid = a.Vid, Pid = a.Pid };
        StringBuilder text = new(256);
        if (HidD_GetManufacturerString(file, text, 512)) row = row with { Maker = text.ToString() };
        text.Clear();
        if (HidD_GetProductString(file, text, 512)) row = row with { Model = text.ToString() };
        if (row.Level != null || !HidD_GetPreparsedData(file, out var data)) return row;
        try
        {
            var caps = new short[32];
            if (HidP_GetCaps(data, caps) != Success || caps[4] <= 0 || caps[30] <= 0) return row;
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
                if (!HidD_GetFeature(file, bytes, bytes.Length)) return row with { Error = Reason.Failed };
                if (HidP_GetUsageValue(Feature, page, Word(6), usage, out uint v, data, bytes, bytes.Length) == Success)
                    return v <= max ? row with { Level = Reading.Capacity((int)v, max) } : row with { Error = Reason.Invalid };
            }
            return row;
        }
        finally { HidD_FreePreparsedData(data); }
    }

    const int Feature = 2, Success = 0x110000;
    [StructLayout(LayoutKind.Sequential)] struct Attributes { public int Size; public ushort Vid, Pid, Version; }
    [DllImport("kernel32", CharSet = CharSet.Unicode, ExactSpelling = true)] static extern SafeFileHandle CreateFileW(string path, int access, int share, nint security, int disposition, int flags, nint template);
    [DllImport("hid")] static extern void HidD_GetHidGuid(out Guid guid);
    [DllImport("hid")][return: MarshalAs(UnmanagedType.U1)] static extern bool HidD_GetAttributes(SafeFileHandle h, ref Attributes info);
    [DllImport("hid", CharSet = CharSet.Unicode, ExactSpelling = true)][return: MarshalAs(UnmanagedType.U1)] static extern bool HidD_GetManufacturerString(SafeFileHandle h, StringBuilder name, int length);
    [DllImport("hid", CharSet = CharSet.Unicode, ExactSpelling = true)][return: MarshalAs(UnmanagedType.U1)] static extern bool HidD_GetProductString(SafeFileHandle h, StringBuilder name, int length);
    [DllImport("hid")][return: MarshalAs(UnmanagedType.U1)] static extern bool HidD_GetPreparsedData(SafeFileHandle h, out nint data);
    [DllImport("hid")][return: MarshalAs(UnmanagedType.U1)] static extern bool HidD_FreePreparsedData(nint data);
    [DllImport("hid")][return: MarshalAs(UnmanagedType.U1)] static extern bool HidD_GetFeature(SafeFileHandle h, [In, Out] byte[] bytes, int length);
    [DllImport("hid")] static extern int HidP_GetCaps(nint data, [Out] short[] caps);
    [DllImport("hid")] static extern int HidP_GetValueCaps(int type, [Out] byte[] caps, ref ushort count, nint data);
    [DllImport("hid")] static extern int HidP_GetUsageValue(int type, ushort page, ushort link, ushort usage, out uint value, nint data, byte[] buffer, int length);
}
