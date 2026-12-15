global using System;
global using System.Linq;
global using System.Collections.Generic;
global using System.Threading.Tasks;
using Windows.Devices.Enumeration;
using Windows.Devices.Bluetooth;
using Windows.Devices.Bluetooth.GenericAttributeProfile;
using Windows.Storage.Streams;
using Windows.Gaming.Input;
using Windows.System.Power;

namespace Pulse;

static class Properties
{
    internal const string Battery = "{104EA319-6EE2-4701-BD47-8DDBF425BBE5} 2";
    internal const string Container = "System.Devices.ContainerId";
    internal const string Manufacturer = "System.Devices.Manufacturer";
    internal static string Value(this DeviceInformation d, string key) =>
        d.Properties.TryGetValue(key, out var v) ? v?.ToString() ?? "" : "";
    internal static int? Level(this DeviceInformation d) =>
        byte.TryParse(d.Value(Battery), out var n) && n <= 100 ? n : null;
    internal static string Identity(this DeviceInformation d, string key = Container)
    {
        return Receiver.Container(d.Value(key)) ?? Reading.Key(d.Id);
    }
}

// Read the OS property on present PnP nodes, including Classic Bluetooth children.
sealed class DeviceNodes : IAdapter
{
    public async Task<List<Reading>> Scan()
    {
        var nodes = await DeviceInformation.FindAllAsync("System.Devices.Present:=System.StructuredQueryType.Boolean#True",
            new[] { Properties.Battery, Properties.Container, Properties.Manufacturer }, DeviceInformationKind.Device);
        return nodes.Select(d => new Reading(d.Identity(), d.Name, Source.Windows,
            d.Level() ?? (d.Id.StartsWith("BTH", StringComparison.OrdinalIgnoreCase)
                ? DeviceIdentity.BatteryLevel(d.Id) : null), Maker: d.Value(Properties.Manufacturer)))
            .Where(r => r.Level.HasValue).ToList();
    }
}

sealed class Radio(bool ble) : IAdapter
{
    const string Connected = "System.Devices.Aep.IsConnected";
    const string Container = "System.Devices.Aep.ContainerId";
    public async Task<List<Reading>> Scan()
    {
        var selector = ble ? BluetoothLEDevice.GetDeviceSelectorFromPairingState(true)
            : BluetoothDevice.GetDeviceSelectorFromPairingState(true);
        var found = await DeviceInformation.FindAllAsync(selector,
            new[] { Connected, Container, Properties.Battery, Properties.Manufacturer }, DeviceInformationKind.AssociationEndpoint);
        return (await Task.WhenAll(found.Select(Read))).ToList();
    }
    async Task<Reading> Read(DeviceInformation d)
    {
        bool? connected = d.Properties.TryGetValue(Connected, out var c) ? c as bool? : null;
        var row = new Reading(d.Identity(Container), d.Name, ble ? Source.BLE : Source.Bluetooth,
            d.Level(), Maker: d.Value(Properties.Manufacturer)) { Connected = connected };
        if (connected == false)
            return row with { Error = Reason.Offline, Level = null };
        if (!ble || row.Level.HasValue) return row;
        try { return await Battery(d.Id, row).WaitAsync(TimeSpan.FromSeconds(10)); }
        catch (UnauthorizedAccessException) { return row with { Error = Reason.Denied }; }
        catch (TimeoutException) { return row with { Error = Reason.Timeout }; }
        catch (Exception) { return row with { Error = Reason.Failed }; }
    }
    static async Task<Reading> Battery(string id, Reading row)
    {
        using var peripheral = await BluetoothLEDevice.FromIdAsync(id);
        if (peripheral == null) return row with { Error = Reason.Failed };
        if (peripheral.ConnectionStatus != BluetoothConnectionStatus.Connected)
            return row with { Error = Reason.Offline, Connected = false };
        row = row with { Source = Source.Gatt, Connected = true };
        var result = await peripheral.GetGattServicesForUuidAsync(GattServiceUuids.Battery);
        if (result.Status != GattCommunicationStatus.Success) return Failure(result.Status, row);
        try
        {
            foreach (var service in result.Services)
            {
                var fields = await service.GetCharacteristicsForUuidAsync(GattCharacteristicUuids.BatteryLevel);
                if (fields.Status != GattCommunicationStatus.Success) return Failure(fields.Status, row);
                foreach (var field in fields.Characteristics)
                {
                    if (!field.CharacteristicProperties.HasFlag(GattCharacteristicProperties.Read)) continue;
                    var value = await field.ReadValueAsync(BluetoothCacheMode.Uncached);
                    if (value.Status != GattCommunicationStatus.Success) return Failure(value.Status, row);
                    if (value.Value.Length != 1) return row with { Error = Reason.Invalid };
                    using var reader = DataReader.FromBuffer(value.Value);
                    return row with { Level = reader.ReadByte(), Charging = await ChargeState(service) };
                }
            }
            return row;
        }
        finally { foreach (var s in result.Services) s.Dispose(); }
    }
    static async Task<bool?> ChargeState(GattDeviceService service)
    {
        try
        {
            var fields = await service.GetCharacteristicsForUuidAsync(new Guid("00002bed-0000-1000-8000-00805f9b34fb"));
            var status = fields.Characteristics.FirstOrDefault(c => c.CharacteristicProperties.HasFlag(GattCharacteristicProperties.Read));
            if (status == null) return null;
            var result = await status.ReadValueAsync(BluetoothCacheMode.Uncached).AsTask().WaitAsync(TimeSpan.FromSeconds(2));
            if (result.Status != GattCommunicationStatus.Success || result.Value.Length < 3) return null;
            using var reader = DataReader.FromBuffer(result.Value);
            byte[] data = new byte[3];
            reader.ReadBytes(data);
            return Protocols.Charging(data);
        }
        catch { return null; } // Optional. Keep a successful level read.
    }
    static Reading Failure(GattCommunicationStatus status, Reading row) =>
        row with { Error = status == GattCommunicationStatus.AccessDenied ? Reason.Denied : Reason.Failed };
}

sealed class Controllers : IAdapter
{
    public Task<List<Reading>> Scan()
    {
        List<Reading> rows = [];
        foreach (var pad in RawGameController.RawGameControllers)
        {
            var row = new Reading(Reading.Key(pad.NonRoamableId), pad.DisplayName, Source.GameController,
                Vid: pad.HardwareVendorId, Pid: pad.HardwareProductId);
            try
            {
                var b = pad.TryGetBatteryReport();
                if (b != null && b.Status != BatteryStatus.NotPresent)
                    row = row with
                    {
                        Level = Reading.Capacity(b.RemainingCapacityInMilliwattHours, b.FullChargeCapacityInMilliwattHours),
                        Charging = b.Status switch { BatteryStatus.Charging => true, BatteryStatus.Discharging => false, _ => (bool?)null }
                    };
            }
            catch { row = row with { Error = Reason.Failed }; }
            rows.Add(row);
        }
        return Task.FromResult(rows);
    }
}
