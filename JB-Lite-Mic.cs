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
        using (Brush back = new SolidBrush(Theme.Track)) e.Graphics.FillRectangle(back, 0, r - h / 2, Width, h);
        using (Brush acc = new SolidBrush(Enabled ? Theme.Accent : Theme.Dim)) {
            e.Graphics.FillRectangle(acc, 0, r - h / 2, x, h);
            e.Graphics.FillEllipse(acc, x - r, 0, 2 * r - 1, 2 * r - 1);
        }
    }
}

// checkbox drawn by hand: the standard one always uses the Windows accent color
class Check : CheckBox {
    public Check() { SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true); }
    protected override void OnPaint(PaintEventArgs e) {
        Graphics g = e.Graphics;
        g.Clear(Theme.Back);
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        int n = Font.Height - 3, y = (Height - n) / 2;
        Color accent = Enabled ? Theme.Accent : Theme.Track;
        if (Checked) {
            using (Brush b = new SolidBrush(accent)) g.FillRectangle(b, 1, y, n, n);
            using (Pen tick = new Pen(Theme.Back, n / 7f))
                g.DrawLines(tick, new PointF[] { new PointF(1 + n * .2f, y + n * .52f),
                    new PointF(1 + n * .42f, y + n * .73f), new PointF(1 + n * .82f, y + n * .28f) });
        } else {
            using (Pen border = new Pen(accent, 1.5f)) g.DrawRectangle(border, 1, y, n, n);
        }
        TextRenderer.DrawText(g, Text, Font, new Rectangle(n + 8, 0, Width - n - 8, Height),
            Enabled ? Theme.Text : Theme.Dim, TextFormatFlags.VerticalCenter | TextFormatFlags.Left);
    }
}

// tray menu in the app's colors
class MenuRenderer : ToolStripProfessionalRenderer {
    protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e) { e.Graphics.Clear(Theme.Back); }
    protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e) { }
    protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e) {
        if (!e.Item.Selected) return;
        int w = e.Item.Width - 5, h = e.Item.Height - 1, d = 10;
        using (var path = new System.Drawing.Drawing2D.GraphicsPath())
        using (Brush b = new SolidBrush(Theme.Accent)) {
            path.AddArc(2, 0, d, d, 180, 90);
            path.AddArc(2 + w - d, 0, d, d, 270, 90);
            path.AddArc(2 + w - d, h - d, d, d, 0, 90);
            path.AddArc(2, h - d, d, d, 90, 90);
            path.CloseFigure();
            e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            e.Graphics.FillPath(b, path);
        }
    }
    protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e) {
        e.TextColor = e.Item.Selected ? Theme.Back : Theme.Text;
        base.OnRenderItemText(e);
    }
}

class MainForm : Form {
    const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    readonly string cfg = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "JB-Lite Mic.txt");
    readonly Label percent = new Label();
    readonly Slider slider = new Slider();
    readonly CheckBox mute = new Check(), hold = new Check(), auto = new Check();
    readonly NotifyIcon tray = new NotifyIcon();
    // runs once after a USB change, then stops
    readonly System.Windows.Forms.Timer replug = new System.Windows.Forms.Timer();
    Notify notify;
    IVolume vol;
    int target = -1, applied;
    bool hidden, exiting, placed;
    int retries;

    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int attr, ref int value, int size);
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
        ClientSize = new Size(320, 170);
        Icon = MakeIcon();
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.Manual;

        mute.SetBounds(22, 16, 278, 24); mute.Text = "Mute";
        hold.SetBounds(22, 42, 278, 24); hold.Text = "Lock this level"; hold.Checked = true;
        auto.SetBounds(22, 68, 278, 24); auto.Text = "Start with Windows";
        percent.SetBounds(220, 102, 80, 24); percent.TextAlign = ContentAlignment.TopRight;
        percent.ForeColor = Theme.Text;
        slider.SetBounds(23, 128, 274, 22);
        Label version = new Label();
        version.SetBounds(20, 102, 80, 24);
        version.ForeColor = Theme.Dim; version.Text = "v1.0";
        Controls.Add(version);
        Controls.AddRange(new Control[] { percent, slider, mute, hold, auto });
        ResumeLayout(false);

        try {
            string[] s = File.ReadAllLines(cfg);
            target = Math.Max(-1, Math.Min(100, int.Parse(s[0]))); hold.Checked = bool.Parse(s[1]);
        } catch { } // no settings file on first run
        using (RegistryKey k = Registry.CurrentUser.OpenSubKey(RunKey))
            auto.Checked = k != null && k.GetValue("JB-Lite Mic") != null;
        if (auto.Checked)
            using (RegistryKey k = Registry.CurrentUser.CreateSubKey(RunKey))
                k.SetValue("JB-Lite Mic", "\"" + Application.ExecutablePath + "\" /tray");

        slider.Moved += delegate { target = slider.Value; percent.Text = target + "%"; Apply(); };
        slider.MouseUp += delegate { Save(); };
        slider.MouseWheel += delegate { Save(); };
        hold.Click += delegate { target = slider.Value; Apply(); Save(); };
        mute.Click += delegate { if (vol != null) vol.SetMute(mute.Checked, IntPtr.Zero); };
        auto.Click += delegate {
            using (RegistryKey k = Registry.CurrentUser.CreateSubKey(RunKey)) {
                if (auto.Checked) k.SetValue("JB-Lite Mic", "\"" + Application.ExecutablePath + "\" /tray");
                else k.DeleteValue("JB-Lite Mic", false);
            }
        };

        ContextMenuStrip menu = new ContextMenuStrip();
        menu.Items.Add("Open", null, delegate { Open(); });
        menu.Items.Add("Exit", null, delegate { exiting = true; Close(); });
        menu.Renderer = new MenuRenderer();
        menu.ShowImageMargin = false;
        menu.Font = Font;
        menu.BackColor = Theme.Back;
        menu.Padding = new Padding(3, 5, 3, 5);
        foreach (ToolStripItem item in menu.Items) item.Padding = new Padding(8, 4, 24, 4);
        menu.Opened += delegate {
            int round = 2; // rounded corners on Windows 11
            DwmSetWindowAttribute(menu.Handle, 33, ref round, 4);
        };
        tray.Icon = Icon;
        tray.Text = "JB-Lite Mic";
        tray.ContextMenuStrip = menu;
        tray.DoubleClick += delegate { Open(); };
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
        // 0x219: device plugged in or removed, 0x218: sleep or wake
        if (m.Msg == 0x219 || m.Msg == 0x218) Watch();
        base.WndProc(ref m);
    }

    void Apply() {
        if (vol == null) return;
        vol.SetLevel(target / 100f, IntPtr.Zero);
        float v;
        // the device may round the level, so remember the real one
        applied = vol.GetLevel(out v) == 0 ? (int)Math.Round(v * 100) : target;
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
            slider.Enabled = mute.Enabled = hold.Enabled = false;
            percent.Text = "--";
            return;
        }
        slider.Enabled = mute.Enabled = hold.Enabled = true;
        int now = (int)Math.Round(v * 100);
        if (target < 0) { target = now < 5 ? 80 : now; fresh = true; }
        if (hold.Checked) {
            if (fresh || Math.Abs(now - applied) > 1) Apply();
            slider.Value = target;
        } else if (!slider.Capture) { // don't fight the mouse while dragging
            slider.Value = target = now;
        }
        percent.Text = slider.Value + "%";
        mute.Checked = muted;
    }

    void Save() {
        try { File.WriteAllLines(cfg, new string[] { target.ToString(), hold.Checked.ToString() }); } catch { }
    }

    void Open() { Release(); Poll(); Show(); WindowState = FormWindowState.Normal; Activate(); }

    protected override void OnHandleCreated(EventArgs e) {
        base.OnHandleCreated(e);
        int on = 1;
        DwmSetWindowAttribute(Handle, 20, ref on, 4); // dark title bar
    }

    // window position lives in its own file next to the settings
    string PosFile { get { return cfg + ".pos"; } }

    void Place() {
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
        if (!placed) return; // never shown: keep what is on disk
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
        using (Mutex m = new Mutex(true, "JB-Lite-Mic-Single", out first)) {
            if (!first) return;
            SetProcessDPIAware();
            Application.EnableVisualStyles();
            MainForm form = new MainForm(args.Length > 0 && args[0] == "/tray");
            Application.Run(form);
        }
    }
}
