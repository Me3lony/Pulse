using Pulse;
using System.Text.Json;

int tests = 0;
void Check(bool ok, string label)
{
    if (!ok) throw new Exception(label);
    Console.WriteLine($"PASS {++tests}: {label}");
}
var now = DateTimeOffset.UtcNow;
var r = new Reading("address", "private", Source.Gatt, 20, Maker: "serial", Vid: 0x1234, Pid: 0xABCD);
var vm = new Dashboard();
Check(vm.Apply([r], now).Count == 1, "alert at threshold");
var d = vm.Devices.Single();
Check(vm.Apply([r], now).Count == 0, "no repeated notification");
Check(vm.Apply([r with { Charging = true }], now).Count == 0, "charging suppresses alerts");
Check(vm.Apply([r with { Level = 19 }], now).Count == 1, "rearm after charge");
d.Hidden = true;
vm.Apply([r with { Level = 99 }], now);
Check(vm.Apply([r], now).Count == 0, "no hidden alerts");
d.Alias = "personal";
string report = vm.Report();
Check(new[] { "personal", "private", "serial", "address" }.All(s => !report.Contains(s)) && report.Contains("ABCD"), "anonymous report");
vm.Apply([], now);
Check(d.Data.Level == null && d.Data.Error == Reason.Offline && d.Percent == "—", "no stale percentage");
vm.Apply([r, r with { Source = Source.Windows, Level = 3 }], now);
Check(vm.Devices.Count == 1 && d.Data.Level == 20 && d.Name == "personal", "deduplicate and reconnect");
vm.Apply([r with { Error = Reason.Offline, Source = Source.Bluetooth }, r with { Source = Source.Windows }], now);
Check(d.Data.Level == null, "offline beats cached property");
Check((r with { Level = 101 }).Checked().Error == Reason.Invalid && (r with { Level = -1 }).Checked().Level == null, "range");
Check((r with { Level = 0 }).Checked().Level == 0, "zero is valid");
Check(Reading.Capacity(null, 42) == null && Reading.Capacity(4, 0) == null && Reading.Capacity(5, 4) == null, "invalid capacity");
Check(Reading.Capacity(2, 3) == 67, "capacity ratio");
Check(Protocols.Charging([0, 33, 0]) == true && Protocols.Charging([0, 65, 0]) == false, "BAS charging and active discharge");
Check(Protocols.Charging([0, 1, 0]) == null && Protocols.Charging([0, 33]) == null && Protocols.Charging([0, 32, 0]) == null, "unknown, truncated and absent");
byte[] caps = new byte[72];
caps[0] = 6; caps[15] = 1; caps[20] = 1; caps[44] = 255; caps[56] = 32;
Check(Protocols.BatteryField(caps, 0, out int max) && max == 255, "battery strength");
caps[0] = 0x85; caps[56] = 0x64; caps[44] = 100;
Check(Protocols.BatteryField(caps, 0, out max) && max == 100, "relative charge");
caps[12] = 1;
Check(!Protocols.BatteryField(caps, 0, out _) && !Protocols.BatteryField([], 0, out _), "reject ranges and short descriptors");
caps[12] = 0; caps[0] = 0xff;
Check(!Protocols.BatteryField(caps, 0, out _), "reject vendor field");
d = new Device { Data = r };
for (int i = 0; i < 6; i++) d.Update(r with { Level = 95 - i }, now.AddMinutes(6 * i));
Check(d.Hours == 9, "remaining hours after sustained discharge");
d.Update(r with { Level = 92 }, now.AddMinutes(32));
Check(d.Hours == null, "reset on increase");
for (int i = 0; i < 1100; i++) d.Update(r, now.AddMinutes(40 + 6 * i));
Check(d.History.Count == 1000 && d.Hours == null, "bounded history");
Check(JsonSerializer.Deserialize<Dashboard>(JsonSerializer.Serialize(vm))!.Devices.Single().Alias == "personal", "settings persistence");

var ids = Receiver.Ids(@"\\?\hid#vid_248a&pid_ff43&mi_01&col02#private#guid");
Check(ids.Vid == 0x248A && ids.Pid == 0xFF43, "HID IDs without opening a device");
Check(Receiver.Ids("VID_248A&PID_FF433").Vid == null, "ignore malformed IDs");
var usb = Receiver.PhysicalUsb(@"USB\VID_248A&PID_FF43\port-a", ids.Vid, ids.Pid);
var usb2 = Receiver.PhysicalUsb(@"USB\VID_248A&PID_FF43\port-b", ids.Vid, ids.Pid);
Check(usb != null && usb2 != null && usb != usb2, "distinguish identical receivers");
Check(Receiver.PhysicalUsb(@"USB\VID_248A&PID_FF43&MI_01\port-a", ids.Vid, ids.Pid) == null, "interface is not physical parent");
Check(Receiver.Container("00000000-0000-0000-ffff-ffffffffffff") == null && Receiver.Container(Guid.Empty.ToString()) == null, "ignore shared host container");
Check(Receiver.Failure(5) == Reason.Denied && Receiver.Failure(32) == Reason.Busy && Receiver.Failure(87) == Reason.Failed && Receiver.Failure(1167) == Reason.Offline, "separate access, busy, failure and removal");
var device = new Reading(usb!, "private-model", Source.Hid, Vid: ids.Vid, Pid: ids.Pid);
var HID = new Dashboard();
var interfaces = new[]{
 device with {LegacyId="private-a",Error=Reason.Denied, Interfaces=[new HidInfo(Win32:5)]},
 device with {LegacyId="private-b",Error=Reason.Busy, Interfaces=[new HidInfo(Win32:32)]},
 device with {LegacyId="private-c",Interfaces=[new HidInfo(0x0C,1,3,0,0)]}};
HID.Apply(interfaces.Select(h => h with { Id = h.LegacyId!, LegacyId = null }), now);
Check(HID.Devices.Count == 3, "simulate older install with three independent rows");
HID.Devices[1].Alias = "desk";
HID.Apply(interfaces, now);
var one = HID.Devices.Single();
Check(one.Alias == "desk" && one.Data.Interfaces.Length == 3, "migrate known legacy rows, keep alias");
Check(one.Data.Error == Reason.NoData && one.Percent == "—", "no blanket denial from a restricted sibling");
HID.Apply(interfaces.Reverse(), now);
Check(HID.Devices.Count == 1 && HID.Devices[0].Data.Interfaces.Length == 3, "stable reversed enumeration");
HID.Apply([.. interfaces, device with { Id = usb2! }], now);
Check(HID.Devices.Count == 2, "two identical receivers remain two rows");
HID.Apply([.. interfaces, new Reading(usb!, "private", Source.Windows, 73)], now);
Check(one.Data.Level == 73 && one.Data.Vid == 0x248A && one.Data.Interfaces.Length == 3, "keep identifiers with Windows battery");
var export = HID.Report();
Check(export.Contains("FF43") && export.Contains("Win32") && !export.Contains("private") && !export.Contains("desk") && !export.Contains(usb!) && !export.Contains("port-a"), "export omits model, alias, paths and identity");
Check(!one.Hidden, "automatically reveal receiver on first successful read");
one.Hidden = true;
HID.Apply([device with { Level = 42 }], now);
Check(one.Hidden, "preserve user-hidden receiver");
