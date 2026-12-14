using System.IO;
using System.Text.Json;
using System.Windows.Interop;
using System.Windows.Threading;
using System.Runtime.InteropServices;
using Microsoft.Win32;
using Forms = System.Windows.Forms;

namespace Pulse;

public partial class Widget : Window
{
    static readonly string Folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PULSE");
#if RECEIVER_PREVIEW
    static readonly string FileName = Path.Combine(Folder, "receiver-preview.json");
#else
    static readonly string FileName = Path.Combine(Folder, "state.json");
#endif
    public Dashboard State { get; }
    public bool Light => State.Theme == 1 || State.Theme == 0 && Registry.GetValue(
        @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "AppsUseLightTheme", 1) is 1;
    public Brush Accent { get; private set; } = Brushes.SpringGreen;
    public Brush Muted { get; private set; } = Brushes.Gray;
    readonly Forms.NotifyIcon tray = new() { Text = "PULSE", Icon = System.Drawing.Icon.ExtractAssociatedIcon(Environment.ProcessPath!) };
    readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromMinutes(2) };
    readonly IAdapter[] sources = [new Radio(false), new Radio(true), new DeviceNodes(), new Controllers(), new Hid()];
    readonly Dictionary<IAdapter, Task<List<Reading>>> pending = [];
    readonly List<string> failures = [];
    bool scanning, done;
    Window? options;
    public string T(string en, string ru) => State.Russian ? ru : en;
    [STAThread]
    public static void Main(string[] args)
    {
        using var mutex = new System.Threading.Mutex(true, @"Local\PulseWidget_04DA742B", out bool first);
        if (!first) { Environment.ExitCode = args.Contains("--smoke") ? 1 : 0; return; }
        var app = new Application();
        var widget = new Widget(args.Contains("--smoke"));
        if (args.Contains("--smoke"))
            widget.Loaded += async (_, _) => await widget.Smoke();
        app.Run(widget);
    }
    static Dashboard LoadState()
    {
        try
        {
            var state = JsonSerializer.Deserialize<Dashboard>(File.ReadAllText(FileName)) ?? new();
            if (!Enum.IsDefined(state.Mode) || state.Scale is < .7 or > 1.8 || state.Opacity is < .35 or > 1)
                return new();
            _ = Paint(state.Accent);
            foreach (var d in state.Devices) d.Disconnect();
            return state;
        }
        catch { return new(); }
    }
    void Save()
    {
        try
        {
            Directory.CreateDirectory(Folder);
            var json = JsonSerializer.Serialize(State);
            if (File.Exists(FileName) && File.ReadAllText(FileName) == json) return;
            File.WriteAllText(FileName + ".tmp", json);
            File.Move(FileName + ".tmp", FileName, true);
        }
        catch { tray.Text = T("PULSE • Save failed", "PULSE • Ошибка сохранения"); }
    }
    public Widget(bool smoke = false)
    {
        State = smoke ? new Dashboard() : LoadState();
        InitializeComponent();
        ConfigureGlass();
        if (smoke) { Render(); return; }
        Left = State.X ?? SystemParameters.WorkArea.Left + 40;
        Top = State.Y ?? SystemParameters.WorkArea.Top + 40;
        More.MouseLeftButtonUp += (_, _) => Settings();
        MouseRightButtonUp += (_, _) => Menu().IsOpen = true;
        MouseLeftButtonDown += (_, e) =>
        {
            if (More.IsMouseOver) return;
            if (e.ClickCount == 2) { Settings(); return; }
            if (!State.Locked && e.LeftButton == System.Windows.Input.MouseButtonState.Pressed)
            {
                DragMove(); State.X = Left; State.Y = Top; Save(); Layer();
            }
        };
        tray.MouseClick += (_, e) =>
        {
            if (e.Button == Forms.MouseButtons.Left) { if (IsVisible) Hide(); else { Show(); Recover(); Layer(); } }
            else Settings();
        };
#if RECEIVER_PREVIEW
        tray.Text = "PULSE 0.1.1 • HID preview";
#endif
        tray.Visible = true;
        timer.Tick += async (_, _) => await Refresh();
        Loaded += async (_, _) => { Recover(); Layer(); timer.Start(); await Refresh(); };
        Activated += (_, _) => Layer();
        Closed += (_, _) => { timer.Stop(); tray.Dispose(); Save(); SystemEvents.UserPreferenceChanged -= Preferences; SystemEvents.DisplaySettingsChanged -= Displays; };
        SystemEvents.UserPreferenceChanged += Preferences;
        SystemEvents.DisplaySettingsChanged += Displays;
        Render();
    }
    void Displays(object? s, EventArgs e) => Dispatcher.InvokeAsync(() => { Render(); Recover(); });
    void Preferences(object s, UserPreferenceChangedEventArgs e) => Dispatcher.InvokeAsync(Render);
    void Recover()
    {
        if (!IsVisible) return;
        var p = PointToScreen(new(32, 32));
        if (!Forms.Screen.AllScreens.Any(s => s.WorkingArea.Contains((int)p.X, (int)p.Y)))
        { Left = SystemParameters.WorkArea.Left + 24; Top = SystemParameters.WorkArea.Top + 24; }
    }
    [DllImport("user32")] static extern bool SetWindowPos(nint h, nint after, int x, int y, int cx, int cy, uint flags);
    void Layer()
    {
        Topmost = State.Layer == 1;
        if (State.Layer == 2 && IsLoaded) SetWindowPos(new WindowInteropHelper(this).Handle, 1, 0, 0, 0, 0, 0x13);
    }
    async Task<List<Reading>> Query(IAdapter adapter)
    {
        try
        {
            if (!pending.TryGetValue(adapter, out var work) || work.IsCompleted)
                pending[adapter] = work = adapter is Hid ? Task.Run(adapter.Scan) : adapter.Scan();
            return await work.WaitAsync(TimeSpan.FromSeconds(15));
        }
        catch { failures.Add(adapter.GetType().Name); return []; }
    }
    async Task Refresh()
    {
        if (scanning) return;
        scanning = true;
        try
        {
            failures.Clear();
            var all = await Task.WhenAll(sources.Select(Query));
            var alerts = State.Apply(all.SelectMany(x => x), DateTimeOffset.UtcNow);
            if (!timer.IsEnabled) return;
            if (alerts.Count > 0) tray.ShowBalloonTip(7000, T("Low battery", "Низкий заряд"),
                string.Join(", ", alerts.Select(d => d.Name + " " + d.Percent)), Forms.ToolTipIcon.Warning);
            done = true;
            Render(); Save();
        }
        finally { scanning = false; }
    }
    public static SolidColorBrush Paint(string hex) => new((Color)ColorConverter.ConvertFromString(hex));
    void Render()
    {
        UpdateGlass();
        bool light = Light;
        Foreground = Paint(light ? "#162522" : "#F3F8F6");
        Muted = Paint(light ? "#536561" : "#ABBAB6");
        Accent = Mark.Stroke = Paint(light && State.Accent == "#70EDBD" ? "#007957" : State.Accent);
        Surface.BorderBrush = Paint(light ? "#EFFFFFFF" : "#34FFFFFF");
        Surface.Background = new LinearGradientBrush(Paint(light ? "#FAFEFD" : "#242C2C").Color,
            Paint(light ? "#E3ECEA" : "#111617").Color, 70)
        { Opacity = State.Opacity };
        Surface.LayoutTransform = new ScaleTransform(State.Scale, State.Scale);
        var visible = State.Devices.Where(d => !d.Hidden).ToArray();
        bool vertical = State.Mode is Mode.Compact or Mode.Detailed or Mode.Vertical;
        DataContext = new Layout(visible, vertical ? Orientation.Vertical : Orientation.Horizontal,
            State.Mode == Mode.Rings ? 400 : double.PositiveInfinity);
        Empty.Visibility = visible.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
        Empty.Text = !done ? T("Looking for devices…", "Поиск устройств…") :
            T("No visible devices. Open ••• to check diagnostics.", "Нет видимых устройств. Откройте диагностику через •••.");
        Head.Visibility = visible.Length > 0 && State.Mode is Mode.Minimal or Mode.Vertical or Mode.Horizontal ?
            Visibility.Collapsed : Visibility.Visible;
        More.ToolTip = T("Settings", "Настройки");
        Viewport.MaxWidth = (SystemParameters.WorkArea.Width - 72) / State.Scale;
        Viewport.MaxHeight = (SystemParameters.WorkArea.Height - 125) / State.Scale;
        Layer();
    }
    string[] Modes => State.Russian ? ["Минимум", "Компактный", "Подробный", "Кольца", "Горизонтальный", "Вертикальный"] : Enum.GetNames<Mode>();
    public string Status(Device d)
    {
        var r = d.Data;
        string status = r.Error switch
        {
            Reason.Offline => T("Disconnected", "Отключено"),
            Reason.Denied => T("Access denied", "Нет доступа"),
            Reason.Busy => T("Interface busy", "Интерфейс занят"),
            Reason.NoData when r.Source == Source.Hid => T("No standard HID level", "Нет стандартного заряда HID"),
            Reason.Invalid => T("Invalid value", "Ошибка значения"),
            Reason.Failed => T("Read failed", "Ошибка чтения"),
            Reason.Timeout => T("Timed out", "Нет ответа"),
            Reason.NoData => T("No battery data", "Нет данных"),
            _ => r.Charging == true ? T("Charging", "Зарядка") : T("Connected", "Подключено")
        };
        string link = r.Source switch { Source.Gatt => "BLE · GATT", Source.Hid => "HID", Source.GameController => "GameInput", _ => r.Source.ToString() };
        return link + "  ·  " + status + (d.Hours is double h ? $"  ·  ≈{h:0.#} " + T("h", "ч") : "");
    }
    ContextMenu Menu()
    {
        ContextMenu menu = new() { Placement = System.Windows.Controls.Primitives.PlacementMode.MousePoint };
        void Add(string name, Action action, bool selected = false)
        {
            MenuItem item = new() { Header = name, IsChecked = selected };
            item.Click += (_, _) => action(); menu.Items.Add(item);
        }
        foreach (var m in Enum.GetValues<Mode>())
            Add(Modes[(int)m], () => { State.Mode = m; Render(); Save(); }, m == State.Mode);
        menu.Items.Add(new Separator());
        Add(T("Refresh", "Обновить"), async () => await Refresh());
        Add(T("Settings & diagnostics", "Настройки и диагностика"), Settings);
        Add(T("Hide", "Скрыть"), Hide);
        Add(T("Quit", "Выход"), () => Application.Current.Shutdown());
        return menu;
    }
}
