namespace Pulse;

public static class Protocols
{
    // Bluetooth SIG BAS 1.1, Battery Level Status (2BED), Flags + little-endian Power State.
    public static bool? Charging(ReadOnlySpan<byte> payload)
    {
        if (payload.Length < 3 || (payload[1] & 1) == 0) return null;
        return ((payload[1] >> 5) & 3) switch { 1 => true, 2 or 3 => false, _ => null };
    }

    // HIDP_VALUE_CAPS has a 56-byte fixed prefix and a 16-byte usage union.
    public static bool BatteryField(byte[] values, int i, out int max)
    {
        max = 0;
        if (i < 0 || values.Length - i < 72) return false;
        ushort Word(int offset) => BitConverter.ToUInt16(values, i + offset);
        var page = Word(0);
        var usage = Word(56);
        if (values[i + 12] != 0 || Word(20) != 1 || values[i + 15] == 0 ||
            !((page == 6 && usage == 0x20) || (page == 0x85 && usage == 0x64))) return false;
        max = BitConverter.ToInt32(values, i + 44);
        return BitConverter.ToInt32(values, i + 40) == 0 && max > 0 && (page != 0x85 || max == 100);
    }
}
