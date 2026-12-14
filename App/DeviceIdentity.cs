using System.Runtime.InteropServices;
using System.Text;
using Windows.Devices.Enumeration;

namespace Pulse;

static class DeviceIdentity
{
    // Resolve the devnode through Configuration Manager, even for an inaccessible HID handle.
    // Never parse the opaque instance-specific portion of a device path.
    [StructLayout(LayoutKind.Sequential)]
    struct Key(Guid format, uint property)
    {
        public Guid Format = format;
        public uint Property = property;
    }

    public static string ForHid(DeviceInformation d, ushort? vid, ushort? pid)
    {
        var container = Receiver.Container(d.Value(Properties.Container));
        if (container != null) return container;
        var fallback = Reading.Key(d.Id);
        var instanceKey = new Key(new Guid("78c34fc8-104a-4aca-9ea4-524d52996e57"), 256);
        byte[] bytes = new byte[512];
        uint size = (uint)bytes.Length;
        if (CM_Get_Device_Interface_PropertyW(d.Id, ref instanceKey, out var type, bytes, ref size, 0) != 0 ||
            type != 18 || size < 4 || size > bytes.Length) return fallback;
        var id = Encoding.Unicode.GetString(bytes, 0, (int)size).TrimEnd('\0');
        if (CM_Locate_DevNodeW(out var node, id, 0) != 0) return fallback;
        var containerKey = new Key(new Guid("8c7ed206-3f8a-4827-b3ab-ae9e1faefc6c"), 2);
        for (int i = 0; i < 5; i++)
        {
            size = 16;
            if (CM_Get_DevNode_PropertyW(node, ref containerKey, out type, bytes, ref size, 0) == 0 && type == 13 && size == 16)
            {
                container = Receiver.Container(new Guid(bytes.AsSpan(0, 16)).ToString());
                if (container != null) return container;
            }
            if (Receiver.PhysicalUsb(id, vid, pid) is string physical) return physical;
            if (CM_Get_Parent(out var parent, node, 0) != 0) break;
            var name = new StringBuilder(256);
            if (CM_Get_Device_IDW(parent, name, 256, 0) != 0) break;
            id = name.ToString();
            if (!vid.HasValue || !pid.HasValue || Receiver.Ids(id) != (vid, pid)) break;
            node = parent;
        }
        return fallback;
    }

    [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    static extern uint CM_Get_Device_Interface_PropertyW(string path, ref Key key, out uint type, [Out] byte[] bytes, ref uint size, uint flags);
    [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    static extern uint CM_Locate_DevNodeW(out uint node, string id, uint flags);
    [DllImport("cfgmgr32.dll", ExactSpelling = true)]
    static extern uint CM_Get_Parent(out uint parent, uint node, uint flags);
    [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    static extern uint CM_Get_Device_IDW(uint node, StringBuilder id, uint length, uint flags);
    [DllImport("cfgmgr32.dll", ExactSpelling = true)]
    static extern uint CM_Get_DevNode_PropertyW(uint node, ref Key key, out uint type, [Out] byte[] bytes, ref uint size, uint flags);
}
