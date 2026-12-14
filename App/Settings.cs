using Microsoft.Win32;
using System.IO;
using System.Windows.Controls.Primitives;
using System.Windows.Shapes;

namespace Pulse;

public partial class Widget
{
    const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    void Settings()
    {
        if (options != null) { options.WindowState = WindowState.Normal; options.Activate(); return; }
        options = new Window
        {
            Title = T("PULSE   /   Preferences", "PULSE   /   Настройки"),
            Width = 540,
            Height = 675,
            MinWidth = 440,
            MinHeight = 400,
            WindowStartupLocation = WindowStartupLocation.CenterScreen,
            Background = Paint(Light ? "#F4F7F6" : "#181E20"),
            Foreground = Foreground,
            FontFamily = new("Segoe UI"),
            FontSize = 14,
            Topmost = Topmost
        };
        options.Closed += (_, _) => { options = null; Save(); };
        PanelPage(0);
        options.Show();
    }
    void PanelPage(int page)
    {
        if (options == null) return;
        var panel = new StackPanel { Margin = new(24, 12, 24, 24) };
        var root = new DockPanel();
        var nav = new UniformGrid { Rows = 1, Margin = new(18, 18, 18, 8) };
        DockPanel.SetDock(nav, Dock.Top); root.Children.Add(nav);
        root.Children.Add(new ScrollViewer { Content = panel, VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
        options.Content = root;
        Button ButtonOf(string label, Action action, bool on = false)
        {
            var b = new Button
            {
                Content = label,
                Padding = new(10, 7, 10, 7),
                Margin = new(3),
                BorderThickness = new(0),
                Foreground = on ? Paint("#111919") : Foreground,
                Background = on ? Paint(State.Accent) : Paint(Light ? "#DEE8E7" : "#30393B"),
                Cursor = System.Windows.Input.Cursors.Hand
            };
            b.Click += (_, _) => action();
            return b;
        }
        var tabs = new[] { T("Widget", "Виджет"), T("Devices", "Устройства"), T("Diagnostics", "Диагностика") };
        for (int i = 0; i < tabs.Length; i++) { var index = i; nav.Children.Add(ButtonOf(tabs[i], () => PanelPage(index), index == page)); }
        void Add(UIElement el) => panel.Children.Add(el);
        void Label(string s, bool header = false) => Add(new TextBlock
        {
            Text = s,
            TextWrapping = TextWrapping.Wrap,
            FontSize = header ? 17 : 13,
            FontWeight = header ? FontWeights.SemiBold : FontWeights.Normal,
            Foreground = header ? Foreground : Muted,
            Margin = new(4, header ? 15 : 6, 4, 5)
        });
        void Change() { Render(); Save(); }
        void Select(string[] choices, int current, Action<int> set, int columns = 3)
        {
            var row = new UniformGrid { Columns = columns };
            for (int i = 0; i < choices.Length; i++)
            {
                int k = i;
                row.Children.Add(ButtonOf(choices[i], () => { set(k); Change(); PanelPage(page); }, i == current));
            }
            Add(row);
        }
        void Toggle(string name, bool value, Action<bool> set)
        {
            var box = new CheckBox { Content = name, IsChecked = value, Foreground = Foreground, Margin = new(4, 8, 4, 6) };
            box.Click += (_, _) => { set(box.IsChecked == true); Change(); }; Add(box);
        }
        void Range(string label, double min, double max, double value, Action<double> set)
        {
            var caption = new TextBlock { Text = $"{label}    {value:0}%", Margin = new(4, 10, 4, 4) };
            var slider = new Slider { Minimum = min, Maximum = max, Value = value, IsSnapToTickEnabled = true, TickFrequency = 1, Margin = new(4) };
            slider.ValueChanged += (_, _) => { caption.Text = $"{label}    {slider.Value:0}%"; set(slider.Value); Render(); };
            Add(caption); Add(slider);
        }
        if (page == 0)
        {
            Label(T("Layout", "Вид"), true);
            Select(Modes, (int)State.Mode, k => State.Mode = (Mode)k, 2);
            Label(T("Theme", "Тема"), true);
            Select([T("System", "Системная"), T("Light", "Светлая"), T("Dark", "Тёмная")], State.Theme, k =>
            {
                State.Theme = k; Render(); options.Background = Paint(Light ? "#F4F7F6" : "#181E20"); options.Foreground = Foreground;
            });
            var colors = new StackPanel { Orientation = Orientation.Horizontal, Margin = new(0, 8, 0, 4) };
            foreach (string hex in new[] { "#70EDBD", "#70C5FF", "#C4A5FF", "#FFD082", "#FF998E", "#99DC69" })
            {
                var swatch = ButtonOf(State.Accent == hex ? "✓" : " ", () => { State.Accent = hex; Change(); PanelPage(0); });
                swatch.Width = 46; swatch.Background = Paint(hex); swatch.Foreground = Brushes.Black; colors.Children.Add(swatch);
            }
            Add(colors);
            Range(T("Opacity", "Непрозрачность"), 35, 100, State.Opacity * 100, v => State.Opacity = v / 100);
            Range(T("Scale", "Масштаб"), 70, 180, State.Scale * 100, v => State.Scale = v / 100);
            Label(T("Window", "Окно"), true);
            Select([T("Normal", "Обычное"), T("Always on top", "Поверх окон"), T("Desktop", "Рабочий стол")], State.Layer, k => State.Layer = k);
            Toggle(T("Lock position", "Закрепить позицию"), State.Locked, v => State.Locked = v);
#if !RECEIVER_PREVIEW
            using var run = Registry.CurrentUser.OpenSubKey(RunKey);
            Toggle(T("Launch at sign-in", "Запуск при входе в Windows"), run?.GetValue("PULSE") != null, enabled =>
            {
                try
                {
                    using var key = Registry.CurrentUser.CreateSubKey(RunKey);
                    if (enabled) key.SetValue("PULSE", $"\"{Environment.ProcessPath}\"");
                    else key.DeleteValue("PULSE", false);
                }
                catch { MessageBox.Show(T("Cannot update startup", "Не удалось изменить автозапуск")); PanelPage(0); }
            });
#endif
            Select(["English", "Русский"], State.Russian ? 1 : 0, k => { State.Russian = k == 1; options.Title = T("PULSE   /   Preferences", "PULSE   /   Настройки"); }, 2);
            Add(ButtonOf(T("Quit PULSE", "Закрыть PULSE"), () => Application.Current.Shutdown()));
            return;
        }
        Add(ButtonOf(T("Refresh devices", "Обновить список"), async () => { await Refresh(); PanelPage(page); }));
        if (page == 2)
        {
            Add(ButtonOf(T("Save anonymous JSON", "Сохранить обезличенный JSON"), () =>
            {
                var file = new SaveFileDialog { FileName = "pulse-report.json", Filter = "JSON|*.json" };
                if (file.ShowDialog(options) == true)
                    try { File.WriteAllText(file.FileName, State.Report()); }
                    catch { MessageBox.Show(T("Cannot save report", "Ошибка сохранения отчёта")); }
            }));
            Label(T("Export includes source, status, VID/PID, HID capabilities and error codes.", "В отчёте источник, статус, VID/PID, параметры HID и коды ошибок."));
            if (failures.Count > 0) Label(T("Unavailable adapters · ", "Недоступные адаптеры · ") + string.Join(", ", failures));
        }
        else Label(T("A threshold of 0 disables alerts. Drag the widget to move it.", "Порог 0 отключает уведомления. Перетаскивайте виджет мышью."));
        foreach (var d in State.Devices)
        {
            Label(d.Name + "   " + d.Percent, true);
            var r = d.Data;
            if (page == 2)
            {
                Label($"{r.Maker}  ·  {r.Model}\nVID {r.Vid?.ToString("X4") ?? "—"}   PID {r.Pid?.ToString("X4") ?? "—"}\n{Status(d)}\n" +
                    T("Last seen   ", "Последнее обновление   ") + (d.Seen == default ? "—" : d.Seen.ToLocalTime().ToString("g")));
                if (r.Interfaces.Length > 0)
                {
                    var lines = r.Interfaces.Select(h => h.Page.HasValue ?
                        $"{h.Page:X4}:{h.Usage:X4}   ·   {h.Input}/{h.Output}/{h.Feature}" : "—")
                        .Zip(r.Interfaces, (s, h) => h.Win32.HasValue ? s + $"   ·   Win32 {h.Win32}" : s);
                    Add(new Expander
                    {
                        Foreground = Foreground,
                        Header = T("HID interfaces", "Интерфейсы HID") + $" ({r.Interfaces.Length})",
                        Content = new TextBlock { Text = string.Join(Environment.NewLine, lines), Foreground = Muted, Margin = new(8) }
                    });
                }
                continue;
            }
            var name = new TextBox { Text = d.Alias, MaxLength = 52, Margin = new(4), Padding = new(6), ToolTip = T("Display name", "Новое имя") };
            name.TextChanged += (_, _) => { d.Alias = name.Text; Render(); };
            Add(name);
            var buttons = new StackPanel { Orientation = Orientation.Horizontal };
            void Move(int delta)
            {
                var list = State.Devices;
                int from = list.IndexOf(d), to = from + delta;
                if (to < 0 || to >= list.Count) return;
                (list[from], list[to]) = (list[to], list[from]); Change(); PanelPage(page);
            }
            buttons.Children.Add(ButtonOf("↑", () => Move(-1)));
            buttons.Children.Add(ButtonOf("↓", () => Move(1)));
            buttons.Children.Add(ButtonOf(d.Hidden ? T("Show", "Показать") : T("Hide", "Скрыть"), () => { d.AutoHidden = false; d.Hidden = !d.Hidden; Change(); PanelPage(page); }));
            Add(buttons);
            Range(T("Alert below or at", "Предупреждать при"), 0, 100, d.Threshold, v => d.Threshold = (int)v);
            if (d.History.Count > 0)
            {
                var samples = d.History.TakeLast(96).ToArray();
                var graph = new Canvas { Width = 350, Height = 48, HorizontalAlignment = HorizontalAlignment.Left, Margin = new(6, 5, 0, 0) };
                var line = new Polyline { Stroke = Accent, StrokeThickness = 2 };
                double seconds = Math.Max(1, (samples[^1].Time - samples[0].Time).TotalSeconds);
                foreach (var sample in samples)
                    line.Points.Add(new(348 * (sample.Time - samples[0].Time).TotalSeconds / seconds, 46 - .44 * sample.Level));
                graph.Children.Add(line); Add(graph);
                Label($"{samples[0].Time.ToLocalTime():g}   →   {samples[^1].Time.ToLocalTime():g}");
                Add(new Expander
                {
                    Header = T("History", "История"),
                    Foreground = Foreground,
                    Content = new ListBox { MaxHeight = 160, ItemsSource = d.History.AsEnumerable().Reverse().Select(s => $"{s.Time.ToLocalTime():g}     {s.Level}%").ToList() }
                });
            }
        }
    }
}
