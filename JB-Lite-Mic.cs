using System;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using System.Reflection;
using Microsoft.Win32;

[assembly: AssemblyTitle("JB-Lite Mic")]
[assembly: AssemblyProduct("JB-Lite Mic")]
[assembly: AssemblyCompany("dEVAYTIS")]
[assembly: AssemblyCopyright("Copyright (c) 2027 dEVAYTIS")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyInformationalVersion("1.0")]
[assembly: AssemblyFileVersion("1.0.0.0")]

// Windows Core Audio. Keep the method order; Skip = unused.
[ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
class DeviceEnumeratorCom { }

[ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IMMDeviceEnumerator {
    [PreserveSig] int EnumAudioEndpoints(int flow, int state, out IMMDeviceCollection list);
}
[ComImport, Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IMMDeviceCollection {
    [PreserveSig] int GetCount(out int count);
    [PreserveSig] int Item(int index, out IMMDevice device);
}
[ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IMMDevice {
    [PreserveSig] int Activate(ref Guid iid, int ctx, IntPtr args, [MarshalAs(UnmanagedType.IUnknown)] out object obj);
    [PreserveSig] int OpenPropertyStore(int access, out IPropertyStore store);
}
[ComImport, Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IPropertyStore {
    [PreserveSig] int Skip1();
    [PreserveSig] int Skip2();
    [PreserveSig] int GetValue(ref PropertyKey key, out PropVariant value);
}
[Guid("657804FA-D6AD-4496-8A60-352752AF4F89"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface IVolumeCallback {
    [PreserveSig] int OnNotify(IntPtr data);
}
public class Notify : IVolumeCallback {
    readonly Action action;
    public Notify(Action a) { action = a; }
    public int OnNotify(IntPtr data) { action(); return 0; }
}
[ComImport, Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IVolume {
    [PreserveSig] int Register(IVolumeCallback cb);
    [PreserveSig] int Unregister(IVolumeCallback cb);
    [PreserveSig] int Skip3();
    [PreserveSig] int Skip4();
    [PreserveSig] int SetLevel(float level, IntPtr ctx);
    [PreserveSig] int Skip6();
    [PreserveSig] int GetLevel(out float level);
    [PreserveSig] int Skip8();
    [PreserveSig] int Skip9();
    [PreserveSig] int Skip10();
    [PreserveSig] int Skip11();
    [PreserveSig] int SetMute([MarshalAs(UnmanagedType.Bool)] bool mute, IntPtr ctx);
    [PreserveSig] int GetMute([MarshalAs(UnmanagedType.Bool)] out bool mute);
}
[StructLayout(LayoutKind.Sequential)]
struct PropertyKey { public Guid fmtid; public int pid; }
[StructLayout(LayoutKind.Sequential)]
struct PropVariant { public ushort vt, r1, r2, r3; public IntPtr p, p2; }

static class Audio {
    [DllImport("ole32.dll")] static extern int PropVariantClear(ref PropVariant v);

    // flow: 1 = capture (microphone)
    public static IVolume Find(int flow) {
        IMMDeviceEnumerator en = (IMMDeviceEnumerator)new DeviceEnumeratorCom();
        IMMDeviceCollection list;
        if (en.EnumAudioEndpoints(flow, 1, out list) != 0) return null;
        int count;
        list.GetCount(out count);
        IVolume found = null;
        for (int i = 0; i < count && found == null; i++) {
            IMMDevice dev;
            if (list.Item(i, out dev) != 0) continue;
            if (IsOurs(dev)) {
                Guid iid = typeof(IVolume).GUID;
                object obj;
                if (dev.Activate(ref iid, 23, IntPtr.Zero, out obj) == 0) found = (IVolume)obj;
            }
            Marshal.ReleaseComObject(dev);
        }
        Marshal.ReleaseComObject(list);
        Marshal.ReleaseComObject(en);
        return found;
    }

    static bool IsOurs(IMMDevice dev) {
        IPropertyStore store;
        if (dev.OpenPropertyStore(0, out store) != 0) return false;
        PropertyKey key = new PropertyKey();
        key.fmtid = new Guid("A45C254E-DF1C-4EFD-8020-67D146A850E0");
        key.pid = 14; // friendly name
        PropVariant v;
        string name = "";
        if (store.GetValue(ref key, out v) == 0) {
            name = Marshal.PtrToStringUni(v.p) ?? "";
            PropVariantClear(ref v);
        }
        Marshal.ReleaseComObject(store);
        return name.IndexOf("Quantum Stream", StringComparison.OrdinalIgnoreCase) >= 0;
    }
}

static class Theme {
    public static readonly Color Back = Color.FromArgb(24, 24, 27), Track = Color.FromArgb(58, 58, 64),
        Text = Color.FromArgb(230, 230, 233), Dim = Color.FromArgb(140, 140, 148), Accent = Color.FromArgb(178, 136, 255);
}

class Slider : Control {
    int val;
    public event Action Moved;
    public int Value {
        get { return val; }
        set { int v = Math.Max(0, Math.Min(100, value)); if (v != val) { val = v; Invalidate(); } }
    }
    public Slider() { DoubleBuffered = true; SetStyle(ControlStyles.ResizeRedraw, true); }
    protected override void OnEnabledChanged(EventArgs e) { base.OnEnabledChanged(e); Invalidate(); }
    void User(int v) { Value = v; if (Moved != null) Moved(); }
    void FromX(int x) { int r = Height / 2; User((int)Math.Round((x - r) * 100.0 / (Width - 2 * r))); }
    protected override void OnMouseDown(MouseEventArgs e) { Focus(); if (e.Button == MouseButtons.Left) FromX(e.X); }
    protected override void OnMouseMove(MouseEventArgs e) { if (e.Button == MouseButtons.Left) FromX(e.X); }
    protected override void OnMouseWheel(MouseEventArgs e) { User(val + Math.Sign(e.Delta) * 2); base.OnMouseWheel(e); }
    protected override void OnPaint(PaintEventArgs e) {
        e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        int r = Height / 2, x = r + (Width - 2 * r) * val / 100, h = Math.Max(4, Height / 6);
        using (Brush back = new SolidBrush(Theme.Track)) e.Graphics.FillRectangle(back, r, r - h / 2, Width - 2 * r, h);
        using (Brush acc = new SolidBrush(Enabled ? Theme.Accent : Theme.Dim)) {
            e.Graphics.FillRectangle(acc, r, r - h / 2, x - r, h);
            e.Graphics.FillEllipse(acc, x - r, 0, 2 * r - 1, 2 * r - 1);
        }
    }
}

// checkbox drawn by hand: the standard one always uses the Windows accent color
class Check : CheckBox {
    public Check() { SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true); }
    int Box { get { return Font.Height - 3; } }
    // clickable area = box and text with equal padding
    public void Fit() { Width = Height - Box + Box + 4 + TextRenderer.MeasureText(Text, Font).Width; }
    protected override void OnPaint(PaintEventArgs e) {
        Graphics g = e.Graphics;
        g.Clear(Theme.Back);
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        int n = Box, y = (Height - n) / 2, x = y, d = Height / 2, w = Width - 1, h = Height - 1;
        using (var path = new System.Drawing.Drawing2D.GraphicsPath())
        using (Brush back = new SolidBrush(Theme.Track)) {
            path.AddArc(0, 0, d, d, 180, 90);
            path.AddArc(w - d, 0, d, d, 270, 90);
            path.AddArc(w - d, h - d, d, d, 0, 90);
            path.AddArc(0, h - d, d, d, 90, 90);
            path.CloseFigure();
            g.FillPath(back, path);
        }
        Color accent = Enabled ? Theme.Accent : Theme.Dim;
        if (Checked) {
            using (Brush b = new SolidBrush(accent)) g.FillRectangle(b, x, y, n, n);
            using (Pen tick = new Pen(Theme.Back, n / 7f))
                g.DrawLines(tick, new PointF[] { new PointF(x + n * .2f, y + n * .52f),
                    new PointF(x + n * .42f, y + n * .73f), new PointF(x + n * .82f, y + n * .28f) });
        } else {
            using (Brush inner = new SolidBrush(Theme.Back)) g.FillRectangle(inner, x, y, n, n);
            using (Pen border = new Pen(accent, 1.5f)) g.DrawRectangle(border, x, y, n, n);
        }
        TextRenderer.DrawText(g, Text, Font, new Rectangle(x + n + 5, 0, Width - x - n - 5, Height),
            Enabled ? Theme.Text : Theme.Dim, TextFormatFlags.VerticalCenter | TextFormatFlags.Left);
    }
}

// own tray menu: a single button with the same margin on all four sides
class TrayMenu : Form {
    readonly Action exit;
    public bool Hot;
    public TrayMenu(Action exit) {
        this.exit = exit;
        FormBorderStyle = FormBorderStyle.None; StartPosition = FormStartPosition.Manual;
        ShowInTaskbar = false; TopMost = true; DoubleBuffered = true;
        BackColor = Theme.Back; Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
    }
    public void Popup() {
        float k;
        using (Graphics g = CreateGraphics()) k = g.DpiX / 96f;
        Size = new Size((int)(66 * k), (int)(40 * k));
        Point p = Cursor.Position;
        Rectangle area = Screen.FromPoint(p).WorkingArea;
        Location = new Point(Math.Max(area.Left, Math.Min(p.X - Width / 2, area.Right - Width)),
            Math.Min(p.Y - Height, area.Bottom - Height - 4));
        Hot = false;
        Show(); Activate();
    }
    protected override void OnHandleCreated(EventArgs e) {
        base.OnHandleCreated(e);
        int round = 2; // rounded corners on Windows 11
        MainForm.DwmSetWindowAttribute(Handle, 33, ref round, 4);
    }
    protected override void OnPaint(PaintEventArgs e) {
        Graphics g = e.Graphics;
        g.Clear(Theme.Back);
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        g.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.HighQuality;
        // inner radius = window radius (1/5 of height) minus the margin, so the curves run parallel
        int m = Height / 10, d = m * 2, w = Width - 2 * m, h = Height - 2 * m;
        if (Hot)
            using (var path = new System.Drawing.Drawing2D.GraphicsPath())
            using (Brush b = new SolidBrush(Theme.Accent)) {
                path.AddArc(m, m, d, d, 180, 90);
                path.AddArc(m + w - d, m, d, d, 270, 90);
                path.AddArc(m + w - d, m + h - d, d, d, 0, 90);
                path.AddArc(m, m + h - d, d, d, 90, 90);
                path.CloseFigure();
                g.FillPath(b, path);
            }
        TextRenderer.DrawText(g, "Exit", Font, ClientRectangle, Hot ? Theme.Back : Theme.Text,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
    }
    protected override void OnMouseEnter(EventArgs e) { Hot = true; Invalidate(); }
    protected override void OnMouseLeave(EventArgs e) { Hot = false; Invalidate(); }
    protected override void OnMouseClick(MouseEventArgs e) { Hide(); exit(); }
    protected override void OnDeactivate(EventArgs e) { base.OnDeactivate(e); Hide(); }
}

// wide close button in the app's style
class CloseButton : Control {
    bool hot;
    public CloseButton() { DoubleBuffered = true; }
    protected override void OnMouseEnter(EventArgs e) { hot = true; Invalidate(); }
    protected override void OnMouseLeave(EventArgs e) { hot = false; Invalidate(); }
    protected override void OnVisibleChanged(EventArgs e) { hot = false; base.OnVisibleChanged(e); }
    protected override void OnPaint(PaintEventArgs e) {
        Graphics g = e.Graphics;
        g.Clear(Theme.Back);
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        int d = Height / 2, w = Width - 1, h = Height - 1;
        using (var path = new System.Drawing.Drawing2D.GraphicsPath())
        using (Brush b = new SolidBrush(hot ? Theme.Accent : Theme.Track)) {
            path.AddArc(0, 0, d, d, 180, 90);
            path.AddArc(w - d, 0, d, d, 270, 90);
            path.AddArc(w - d, h - d, d, d, 0, 90);
            path.AddArc(0, h - d, d, d, 90, 90);
            path.CloseFigure();
            g.FillPath(b, path);
        }
        float c = Width / 2f, m = Height / 2f, r = Height / 6f;
        using (Pen pen = new Pen(hot ? Theme.Back : Theme.Text, Height / 14f)) {
            g.DrawLine(pen, c - r, m - r, c + r, m + r);
            g.DrawLine(pen, c - r, m + r, c + r, m - r);
        }
    }
}

// huge condensed percentage: the text outline is stretched to fill the box
class BigText : Control {
    public BigText() { DoubleBuffered = true; }
    protected override void OnTextChanged(EventArgs e) { base.OnTextChanged(e); Invalidate(); }
    System.Drawing.Drawing2D.GraphicsPath Shape(string text) {
        var path = new System.Drawing.Drawing2D.GraphicsPath();
        // Segoe UI Black ships with Windows; otherwise use the window font in bold
        using (var black = new Font("Segoe UI Black", 10f)) {
            bool found = black.Name == "Segoe UI Black";
            path.AddString(text, found ? black.FontFamily : Font.FontFamily,
                (int)(found ? FontStyle.Regular : FontStyle.Bold), 100f, PointF.Empty, StringFormat.GenericTypographic);
        }
        return path;
    }
    protected override void OnPaint(PaintEventArgs e) {
        e.Graphics.Clear(Theme.Back);
        e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        using (var widest = Shape("100%"))
        using (var now = Shape(Text))
        using (Brush brush = new SolidBrush(ForeColor)) {
            RectangleF a = widest.GetBounds(), b = now.GetBounds();
            float extra = 2.2f * Width / 111f; // thickens the upright strokes
            float sx = (Width - 2 - extra) / a.Width, sy = (Height - 4) / a.Height;
            // shorter values keep the same letter shape and stay right-aligned
            using (var m = new System.Drawing.Drawing2D.Matrix(sx, 0, 0, sy, Width - 1 - extra / 2 - b.Right * sx, 2 - a.Top * sy))
                now.Transform(m);
            e.Graphics.FillPath(brush, now);
            using (var pen = new Pen(ForeColor, extra)) {
                pen.LineJoin = System.Drawing.Drawing2D.LineJoin.Round;
                pen.ScaleTransform(1f, 0.3f); // wider sideways, almost no change in height
                e.Graphics.DrawPath(pen, now);
            }
        }
    }
}

class MainForm : Form {
    const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    readonly string cfg = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "JB-Lite Mic.txt");
    readonly BigText percent = new BigText();
    readonly Slider slider = new Slider();
    readonly Check mute = new Check(), auto = new Check();
    readonly Font titleFont = new Font("Segoe UI", 13f, FontStyle.Bold);
    Size wanted;
    bool restore = true;
    readonly NotifyIcon tray = new NotifyIcon();
    // runs once after a USB change, then stops
    readonly System.Windows.Forms.Timer replug = new System.Windows.Forms.Timer();
    Notify notify;
    IVolume vol;
    int level = -1;
    bool hidden, exiting, placed;
    int retries;

    [DllImport("dwmapi.dll")] internal static extern int DwmSetWindowAttribute(IntPtr h, int attr, ref int value, int size);
    [DllImport("user32.dll")] static extern bool SetProcessDPIAware();

    // lilac circle with a white dot, drawn at runtime so no .ico file is needed
    static Icon MakeIcon() {
        using (Bitmap b = new Bitmap(32, 32))
        using (Graphics g = Graphics.FromImage(b))
        using (Brush back = new SolidBrush(Theme.Accent)) {
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            g.FillEllipse(back, 0, 0, 31, 31);
            g.FillEllipse(Brushes.White, 6.5f, 6.5f, 18, 18);
            return Icon.FromHandle(b.GetHicon());
        }
    }

    public MainForm(bool startHidden) {
        hidden = startHidden;
        SuspendLayout();
        Text = "JB-Lite Mic";
        BackColor = Theme.Back; ForeColor = Theme.Text;
        Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(302, 142);
        DoubleBuffered = true;
        Icon = MakeIcon();
        FormBorderStyle = FormBorderStyle.FixedSingle; // its title bar is removed in WndProc
        MaximizeBox = false;
        StartPosition = FormStartPosition.Manual;

        mute.SetBounds(12, 42, 100, 28); mute.Text = "Mute";
        auto.SetBounds(12, 76, 200, 28); auto.Text = "Start with Windows";
        percent.SetBounds(181, 43, 111, 60); percent.ForeColor = Theme.Text;
        slider.SetBounds(9, 110, 284, 22); // the line itself runs from 20 to 282
        Controls.AddRange(new Control[] { percent, slider, mute, auto });
        CloseButton close = new CloseButton();
        close.SetBounds(226, 5, 66, 27); // same width as the Exit button
        close.Click += delegate { Close(); }; // hides to the tray
        Controls.Add(close);
        ResumeLayout(false);

        try {
            string[] s = File.ReadAllLines(cfg);
            level = Math.Max(-1, Math.Min(100, int.Parse(s[0])));
        } catch { } // no settings file on first run
        using (RegistryKey k = Registry.CurrentUser.OpenSubKey(RunKey))
            auto.Checked = k != null && k.GetValue("JB-Lite Mic") != null;
        if (auto.Checked)
            using (RegistryKey k = Registry.CurrentUser.CreateSubKey(RunKey))
                k.SetValue("JB-Lite Mic", "\"" + Application.ExecutablePath + "\" /tray");

        slider.Moved += delegate {
            level = slider.Value; percent.Text = level + "%";
            if (vol != null) vol.SetLevel(level / 100f, IntPtr.Zero);
        };
        slider.MouseUp += delegate { Save(); };
        slider.MouseWheel += delegate { Save(); };
        mute.Click += delegate { if (vol != null) vol.SetMute(mute.Checked, IntPtr.Zero); };
        auto.Click += delegate {
            using (RegistryKey k = Registry.CurrentUser.CreateSubKey(RunKey)) {
                if (auto.Checked) k.SetValue("JB-Lite Mic", "\"" + Application.ExecutablePath + "\" /tray");
                else k.DeleteValue("JB-Lite Mic", false);
            }
        };

        TrayMenu menu = new TrayMenu(delegate { exiting = true; Close(); });
        tray.Icon = Icon;
        tray.Text = "JB-Lite Mic";
        tray.MouseUp += delegate(object o, MouseEventArgs e) { if (e.Button == MouseButtons.Right) menu.Popup(); };
        tray.MouseDoubleClick += delegate(object o, MouseEventArgs e) {
            if (e.Button != MouseButtons.Left) return;
            if (Visible && WindowState == FormWindowState.Normal) Hide(); else Open();
        };
        tray.Visible = true;

        notify = new Notify(delegate {
            // called on a Windows audio thread, so hand over to the UI thread
            try { if (IsHandleCreated) BeginInvoke((Action)Poll); } catch (InvalidOperationException) { } // closing
        });
        IntPtr handle = Handle; // needed to receive messages while hidden in the tray
        replug.Interval = 1500;
        replug.Tick += delegate {
            Release();
            Poll();
            if (vol != null || --retries <= 0) replug.Stop();
        };
        Poll();
        if (vol == null) Watch(); // e.g. autostart before USB audio is ready
    }

    void Watch() { retries = 10; replug.Stop(); replug.Start(); }

    void Release() {
        if (vol != null) {
            vol.Unregister(notify);
            if (Marshal.IsComObject(vol)) Marshal.ReleaseComObject(vol);
        }
        vol = null;
    }

    protected override void WndProc(ref Message m) {
        // 0x83 = WM_NCCALCSIZE: no system title bar, yet Windows still sees a normal window
        // and plays its own open/close animation (only when animations are enabled)
        if (m.Msg == 0x83) { m.Result = IntPtr.Zero; return; }
        if (m.Msg == 0x86) m.LParam = (IntPtr)(-1); // WM_NCACTIVATE: don't repaint a system frame
        if (m.Msg == 0x84) { // WM_NCHITTEST: drag by the top strip
            int y = PointToClient(new Point(unchecked((int)(long)m.LParam))).Y;
            m.Result = (IntPtr)(y < Bar * Width / 302 ? 2 : 1);
            return;
        }
        // 0x219: device plugged in or removed, 0x218: sleep or wake
        if (m.Msg == 0x219 || m.Msg == 0x218) Watch();
        base.WndProc(ref m);
    }

    void Poll() {
        float v = 0;
        bool muted;
        bool fresh = vol == null;
        if (fresh) {
            vol = Audio.Find(1);
            if (vol != null) vol.Register(notify);
        }
        if (vol == null || vol.GetLevel(out v) != 0 || vol.GetMute(out muted) != 0) {
            vol = null;
            slider.Enabled = mute.Enabled = false;
            percent.Text = "--";
            return;
        }
        slider.Enabled = mute.Enabled = true;
        int now = (int)Math.Round(v * 100);
        // once per start: if the level came up as 0%, put the last one back
        if (restore && now == 0 && level > 0 && vol.SetLevel(level / 100f, IntPtr.Zero) == 0) now = level;
        restore = false;
        if (now > 0) level = now;
        if (!slider.Capture) slider.Value = now; // don't fight the mouse while dragging
        percent.Text = slider.Value + "%";
        mute.Checked = muted;
    }

    void Save() {
        try { File.WriteAllText(cfg, level.ToString()); } catch { }
    }

    void Open() { Release(); Poll(); Show(); WindowState = FormWindowState.Normal; TopMost = true; TopMost = false; Activate(); }

    protected override void OnHandleCreated(EventArgs e) {
        base.OnHandleCreated(e);
        int round = 2; // rounded corners on Windows 11
        DwmSetWindowAttribute(Handle, 33, ref round, 4);
    }

    const int Bar = 36; // title bar height at 100% scale

    protected override void OnPaint(PaintEventArgs e) {
        base.OnPaint(e);
        Graphics g = e.Graphics;
        float k = Width / 302f;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        using (Brush b = new SolidBrush(Theme.Accent)) g.FillEllipse(b, 9 * k, 8 * k, 22 * k, 22 * k);
        g.FillEllipse(Brushes.White, 13.5f * k, 12.5f * k, 13 * k, 13 * k);
        TextFormatFlags flags = TextFormatFlags.NoPadding | TextFormatFlags.Left | TextFormatFlags.Bottom;
        int x = (int)(36 * k), name = TextRenderer.MeasureText(g, Text, titleFont, Size, flags).Width;
        TextRenderer.DrawText(g, Text, titleFont, new Rectangle(x, 0, name + 4, (int)(31 * k)), Theme.Text, flags);
        // version sits right after the name, on the same baseline
        TextRenderer.DrawText(g, "v1.0", Font, new Rectangle(x + name + (int)(6 * k), 0, (int)(50 * k), (int)(29 * k)), Theme.Dim, flags);
    }

    protected override void OnResize(EventArgs e) { // keep the size after minimize and restore
        base.OnResize(e);
        if (!wanted.IsEmpty && WindowState == FormWindowState.Normal && Size != wanted) Size = wanted;
    }

    // window position lives in its own file next to the settings
    string PosFile { get { return cfg + ".pos"; } }

    void Place() {
        float k;
        using (Graphics g = CreateGraphics()) k = g.DpiX / 96f;
        wanted = new Size((int)Math.Round(302 * k), (int)Math.Round(142 * k));
        Size = wanted;
        mute.Fit(); auto.Fit();
        Rectangle area = Screen.PrimaryScreen.WorkingArea;
        Point p = new Point(area.Right - Width - 12, area.Bottom - Height - 12);
        try {
            string[] s = File.ReadAllLines(PosFile);
            Point saved = new Point(int.Parse(s[0]), int.Parse(s[1]));
            // ignore a position on a monitor that is no longer there
            foreach (Screen sc in Screen.AllScreens)
                if (sc.WorkingArea.Contains(saved.X + Width / 2, saved.Y + 10)) p = saved;
        } catch { } // not saved yet
        Location = p;
        placed = true;
    }

    protected override void OnResizeEnd(EventArgs e) { // fires after the window is dragged
        base.OnResizeEnd(e);
        SavePosition();
    }

    void SavePosition() {
        if (!placed || WindowState != FormWindowState.Normal) return; // never shown: keep what is on disk
        try { File.WriteAllLines(PosFile, new string[] { Left.ToString(), Top.ToString() }); } catch { }
    }

    protected override void SetVisibleCore(bool value) {
        if (hidden) { hidden = false; if (!IsHandleCreated) CreateHandle(); value = false; }
        if (value && !Visible) Place();
        base.SetVisibleCore(value);
    }

    protected override void OnFormClosing(FormClosingEventArgs e) {
        if (!exiting && e.CloseReason == CloseReason.UserClosing) { e.Cancel = true; Hide(); return; }
        Save();
        SavePosition();
        Release();
        tray.Visible = false;
        base.OnFormClosing(e);
    }

    [STAThread]
    static void Main(string[] args) {
        bool first;
        using (Mutex m = new Mutex(true, "JB-Lite-Mic-Single", out first))
        using (EventWaitHandle show = new EventWaitHandle(false, EventResetMode.AutoReset, "JB-Lite-Mic-Show")) {
            // a second start asks the running copy to open its window
            if (!first) { if (args.Length == 0) show.Set(); return; }
            SetProcessDPIAware();
            Application.EnableVisualStyles();
            MainForm form = new MainForm(args.Length > 0 && args[0] == "/tray");
            // sleeps until signalled: no polling
            ThreadPool.RegisterWaitForSingleObject(show, delegate {
                try { form.BeginInvoke((Action)form.Open); } catch (InvalidOperationException) { }
            }, null, -1, false);
            Application.Run(form);
        }
    }
}
