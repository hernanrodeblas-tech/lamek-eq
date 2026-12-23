using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows;
using LamekEQ.App.Localization;
using LamekEQ.App.ViewModels;
using LamekEQ.Core.Profiles;
using Forms = System.Windows.Forms;

namespace LamekEQ.App;

/// <summary>
/// Notification-area icon. Its menu is rebuilt each time it opens: output devices (click to make one the
/// Windows default), profiles of the default device (click to switch), effects on/off, settings, exit.
/// </summary>
public sealed class TrayIcon : IDisposable
{
    private readonly Forms.NotifyIcon _icon;
    private Icon _image;
    private bool _lightTaskbar;
    private readonly Window _window;
    private readonly MainViewModel _vm;
    private readonly Action _exit;
    private readonly Forms.ContextMenuStrip _menu;
    private bool _exiting;

    public TrayIcon(Window window, MainViewModel vm, Action exit)
    {
        _window = window;
        _vm = vm;
        _exit = () => { _exiting = true; exit(); };
        _lightTaskbar = Services.Glyph.TaskbarIsLight();
        _image = TrayImage(_lightTaskbar);

        _menu = new Forms.ContextMenuStrip { Renderer = new ThemedMenuRenderer(), ShowImageMargin = false, ShowCheckMargin = true };

        _menu.Opening += (_, _) => BuildMenu();
        BuildMenu();

        _icon = new Forms.NotifyIcon { Icon = _image, Text = "Lamek EQ", Visible = true, ContextMenuStrip = _menu };
        _icon.MouseClick += (_, e) => { if (e.Button == Forms.MouseButtons.Left) ShowWindow(); };
        // Shortcuts and automatic switches confirm themselves with a short notification.
        vm.Notice += text => _icon.ShowBalloonTip(1500, "Lamek EQ", text, Forms.ToolTipIcon.None);
        // The mark follows the taskbar: black on a light one, white on a dark one, also when the theme changes.
        Microsoft.Win32.SystemEvents.UserPreferenceChanged += OnUserPreferenceChanged;

        window.Closing += (_, e) =>
        {
            if (_exiting) return;
            if (_vm.CloseToTray) { e.Cancel = true; window.Hide(); }
            else { e.Cancel = true; _exit(); }
        };
    }

    private void BuildMenu()
    {
        _menu.Items.Clear();
        _menu.ForeColor = Services.ThemeManager.ToDrawing(Services.ThemeManager.Current.Text);
        var open = new Forms.ToolStripMenuItem(Loc.T("TrayOpen"), null, (_, _) => ShowWindow())
        { Font = new Font(_menu.Font, System.Drawing.FontStyle.Bold) };
        _menu.Items.Add(open);

        // Sections the user chose (Settings → Tray menu). Compact: each list in a submenu named after its current choice.
        var show = _vm.TrayMenu.ToSettings();
        var outputs = show.Outputs ? _vm.OutputDevices() : [];
        var def = show.Profiles || show.Modes || show.EffectsToggle
            ? _vm.OutputDevices(includeHidden: true).FirstOrDefault(d => d.IsDefault) : null;
        // Compact: the submenus sit together under one separator; otherwise each section gets its own.
        bool compact = show.Compact;
        if (compact) _menu.Items.Add(new Forms.ToolStripSeparator());
        void Separator() { if (!compact) _menu.Items.Add(new Forms.ToolStripSeparator()); }

        if (show.Outputs && outputs.Count > 0)
        {
            var current = outputs.FirstOrDefault(d => d.IsDefault)?.Name;
            AddList(show.Compact, Loc.T("TrayOutputs"), current is null ? Loc.T("TrayOutputs") : $"{Loc.T("TrayOutputs")} · {current}",
                outputs.Select(d => (d.Name, d.IsDefault, (Action)(() => _vm.SetDefaultDevice(d)))));
        }

        if (def is not null)
        {
            var (profiles, activeId) = _vm.ProfilesOf(def);
            var active = profiles.FirstOrDefault(p => p.Id == activeId);
            if (show.Profiles && profiles.Count > 0)
                AddList(show.Compact, Loc.F("TrayProfiles", def.Name), Loc.F("TrayProfiles", active?.Name ?? def.Name),
                    profiles.Select(p => (p.Name, p.Id == activeId, (Action)(() => _vm.ActivateProfile(def, p.Id)))));
            if (show.Modes)
                AddList(show.Compact, Loc.F("TrayModes", active?.Name ?? def.Name),
                    Loc.F("TrayModes", active is null ? def.Name : Loc.T("Mode" + active.Mode)),
                    SoundModes.For(active).Select(m => (Loc.T("Mode" + m), active?.Mode == m, (Action)(() => _vm.SetMode(def, m)))));
            if (show.EffectsToggle)
            {
                Separator();
                var on = active?.Enabled ?? true;
                _menu.Items.Add(new Forms.ToolStripMenuItem(Loc.T("TrayToggle"), null, (_, _) => _vm.ToggleDefaultDevice()) { Checked = on });
            }
        }

        // Mute any program on the default output (the mixer card has the volumes). Always a submenu.
        var apps = show.MuteApps ? Services.AppAudioSessions.List(Loc.T("MixerSystemSounds")) : [];
        if (apps.Count > 0)
        {
            var mute = Submenu(Loc.T("TrayMuteApps"));
            foreach (var a in apps)
            {
                var app = a;
                mute.DropDownItems.Add(new Forms.ToolStripMenuItem(a.Name, null, (_, _) => { app.SetMuted(!app.Muted); _vm.Mixer.Refresh(); })
                { Checked = a.Muted });
            }
            Separator();
            _menu.Items.Add(mute);
        }

        _menu.Items.Add(new Forms.ToolStripSeparator());
        _menu.Items.Add(new Forms.ToolStripMenuItem(Loc.T("TraySettings"), null, (_, _) => { ShowWindow(); _vm.OpenSettingsCommand.Execute(null); }));
        _menu.Items.Add(new Forms.ToolStripMenuItem(Loc.T("TrayExit"), null, (_, _) => _exit()));
        // Sections that came out empty (no apps playing, nothing chosen) can leave two separators in a row.
        for (int i = _menu.Items.Count - 1; i > 0; i--)
            if (_menu.Items[i] is Forms.ToolStripSeparator && _menu.Items[i - 1] is Forms.ToolStripSeparator) _menu.Items.RemoveAt(i);
    }

    /// <summary>
    /// One choice list: inline under a grey header, or (compact) as a submenu whose title already says the current
    /// choice. Inline lists get a separator before them; submenus sit together.
    /// </summary>
    private void AddList(bool compact, string header, string compactTitle, IEnumerable<(string Text, bool Checked, Action Click)> items)
    {
        if (!compact) _menu.Items.Add(new Forms.ToolStripSeparator());
        Forms.ToolStripItemCollection target;
        if (compact)
        {
            var sub = Submenu(compactTitle);
            _menu.Items.Add(sub);
            target = sub.DropDownItems;
        }
        else
        {
            _menu.Items.Add(Header(header));
            target = _menu.Items;
        }
        foreach (var (text, isChecked, click) in items)
            target.Add(new Forms.ToolStripMenuItem(text, null, (_, _) => click()) { Checked = isChecked });
    }

    /// <summary>A submenu drawn in the app's theme like the main menu.</summary>
    private Forms.ToolStripMenuItem Submenu(string text)
    {
        var item = new Forms.ToolStripMenuItem(text);
        item.DropDown.Renderer = _menu.Renderer;
        item.DropDown.BackColor = _menu.BackColor;
        item.DropDown.ForeColor = _menu.ForeColor;
        if (item.DropDown is Forms.ToolStripDropDownMenu menu) { menu.ShowImageMargin = false; menu.ShowCheckMargin = true; }
        return item;
    }

    private static Forms.ToolStripLabel Header(string text) => new(text)
    {
        ForeColor = Services.ThemeManager.ToDrawing(Services.ThemeManager.Current.SubText),
        Font = new Font("Segoe UI", 8.25f, System.Drawing.FontStyle.Regular),
        Margin = new Forms.Padding(18, 4, 0, 2),
    };

    public void ShowWindow()
    {
        _window.Show();
        if (_window.WindowState == WindowState.Minimized) _window.WindowState = WindowState.Normal;
        _window.Activate();
    }

    /// <summary>The Lamek EQ mark at the size Windows uses for notification icons (it grows with the display scale).</summary>
    private static Icon TrayImage(bool lightTaskbar) => Services.Glyph.TrayIcon(Forms.SystemInformation.SmallIconSize.Width, lightTaskbar);

    private void OnUserPreferenceChanged(object? sender, Microsoft.Win32.UserPreferenceChangedEventArgs e) =>
        _window.Dispatcher.BeginInvoke(UpdateTheme);

    private void UpdateTheme()
    {
        bool light = Services.Glyph.TaskbarIsLight();
        if (light == _lightTaskbar) return;
        _lightTaskbar = light;
        var old = _image;
        _image = TrayImage(light);
        _icon.Icon = _image;
        old.Dispose();
    }

    /// <summary>
    /// Draws the whole context menu in the app's theme colours. A colour table alone is not enough: for hovered
    /// items WinForms falls back to the system highlight (light blue), which made the light text unreadable.
    /// </summary>
    private sealed class ThemedMenuRenderer : Forms.ToolStripRenderer
    {
        // Colours of the current theme: the menu is drawn anew each time it opens.
        private static Services.Palette P => Services.ThemeManager.Current;
        private static System.Drawing.Color Bg => Services.ThemeManager.ToDrawing(P.Card);
        private static System.Drawing.Color Hover => Services.ThemeManager.ToDrawing(P.CardHover);
        private static System.Drawing.Color Line => Services.ThemeManager.ToDrawing(P.Stroke);
        private static System.Drawing.Color Text => Services.ThemeManager.ToDrawing(P.Text);
        private static System.Drawing.Color SubText => Services.ThemeManager.ToDrawing(P.SubText);
        private static System.Drawing.Color Accent => Services.ThemeManager.ToDrawing(P.Accent);

        protected override void OnRenderToolStripBackground(Forms.ToolStripRenderEventArgs e)
        {
            using var b = new SolidBrush(Bg);
            e.Graphics.FillRectangle(b, e.AffectedBounds);
        }

        protected override void OnRenderToolStripBorder(Forms.ToolStripRenderEventArgs e)
        {
            using var p = new System.Drawing.Pen(Line);
            e.Graphics.DrawRectangle(p, 0, 0, e.ToolStrip.Width - 1, e.ToolStrip.Height - 1);
        }

        protected override void OnRenderImageMargin(Forms.ToolStripRenderEventArgs e) { }

        protected override void OnRenderMenuItemBackground(Forms.ToolStripItemRenderEventArgs e)
        {
            if (!e.Item.Selected || !e.Item.Enabled) return;
            var r = new Rectangle(2, 0, e.Item.Width - 4, e.Item.Height);
            using var b = new SolidBrush(Hover);
            e.Graphics.FillRectangle(b, r);
            using var bar = new SolidBrush(Accent);
            e.Graphics.FillRectangle(bar, r.X, r.Y + 3, 3, r.Height - 6);
        }

        protected override void OnRenderItemText(Forms.ToolStripItemTextRenderEventArgs e)
        {
            e.TextColor = e.Item is Forms.ToolStripLabel || !e.Item.Enabled ? SubText : Text;
            base.OnRenderItemText(e);
        }

        protected override void OnRenderItemCheck(Forms.ToolStripItemImageRenderEventArgs e)
        {
            var r = e.ImageRectangle;
            var g = e.Graphics;
            var old = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using var p = new System.Drawing.Pen(Accent, 2f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
            float x = r.X + r.Width * 0.2f, y = r.Y + r.Height * 0.5f;
            g.DrawLines(p, [new PointF(x, y), new PointF(r.X + r.Width * 0.42f, r.Y + r.Height * 0.72f), new PointF(r.X + r.Width * 0.82f, r.Y + r.Height * 0.28f)]);
            g.SmoothingMode = old;
        }

        protected override void OnRenderSeparator(Forms.ToolStripSeparatorRenderEventArgs e)
        {
            using var p = new System.Drawing.Pen(Line);
            int y = e.Item.Height / 2;
            e.Graphics.DrawLine(p, 8, y, e.Item.Width - 8, y);
        }

        protected override void OnRenderArrow(Forms.ToolStripArrowRenderEventArgs e)
        {
            e.ArrowColor = Text;
            base.OnRenderArrow(e);
        }
    }

    public void Dispose()
    {
        Microsoft.Win32.SystemEvents.UserPreferenceChanged -= OnUserPreferenceChanged;
        _icon.Visible = false;
        _icon.Dispose();
        _image.Dispose();
        _menu.Dispose();
    }
}
