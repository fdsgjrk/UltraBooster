using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Management;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("UltraBooster")]
[assembly: AssemblyDescription("Pro Gaming Optimizer & System Utility v2.2")]
[assembly: AssemblyCompany("fdsgjrk")]
[assembly: AssemblyProduct("UltraBooster")]
[assembly: AssemblyCopyright("Copyright © 2026-2027 fdsgjrk")]
[assembly: AssemblyVersion("2.2.0.0")]
[assembly: AssemblyFileVersion("2.2.0.0")]

namespace UltraBooster
{
    public enum Risk { Safe, Experimental, Dangerous }

    static class Program
    {
        [STAThread]
        static void Main()
        {
            using (WindowsIdentity id = WindowsIdentity.GetCurrent())
            {
                if (!new WindowsPrincipal(id).IsInRole(WindowsBuiltInRole.Administrator))
                {
                    try { Process.Start(new ProcessStartInfo { FileName = Application.ExecutablePath, UseShellExecute = true, Verb = "runas" }); } catch { }
                    return;
                }
            }
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }

    public static class Anim
    {
        public static Color Lerp(Color a, Color b, float t)
        {
            if (t < 0f) t = 0f;
            if (t > 1f) t = 1f;
            return Color.FromArgb(
                (int)(a.A + (b.A - a.A) * t),
                (int)(a.R + (b.R - a.R) * t),
                (int)(a.G + (b.G - a.G) * t),
                (int)(a.B + (b.B - a.B) * t));
        }
    }

    public class SmoothPanel : Panel
    {
        public int Radius = 0;
        public Color BorderColor = Color.Transparent;
        public Color RiskStrip = Color.Transparent;
        public int RiskStripWidth = 5;

        public SmoothPanel() { DoubleBuffered = true; ResizeRedraw = true; }

        protected override void OnResize(EventArgs eventargs)
        {
            base.OnResize(eventargs);
            if (Radius > 0 && Width > 0 && Height > 0)
            {
                using (GraphicsPath path = GetPath(new Rectangle(0, 0, Width - 1, Height - 1), Radius))
                {
                    if (Region != null) Region.Dispose();
                    Region = new Region(path);
                }
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            e.Graphics.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            if (Radius > 0)
            {
                Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
                using (GraphicsPath path = GetPath(r, Radius))
                {
                    using (SolidBrush br = new SolidBrush(BackColor)) e.Graphics.FillPath(br, path);
                    if (BorderColor != Color.Transparent) using (Pen p = new Pen(BorderColor, 1)) e.Graphics.DrawPath(p, path);
                }
                if (RiskStrip != Color.Transparent)
                {
                    using (GraphicsPath path2 = GetPath(r, Radius))
                    {
                        GraphicsState st = e.Graphics.Save();
                        e.Graphics.SetClip(path2);
                        using (SolidBrush sb = new SolidBrush(RiskStrip)) e.Graphics.FillRectangle(sb, 0, 0, RiskStripWidth, Height);
                        e.Graphics.Restore(st);
                    }
                }
            }
            else base.OnPaint(e);
        }

        public static GraphicsPath GetPath(Rectangle r, int rad)
        {
            int d = rad * 2;
            GraphicsPath p = new GraphicsPath();
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }
    }

    public class GradientPanel : SmoothPanel
    {
        public Color GradientStart = Color.Black;
        public Color GradientEnd = Color.Black;
        public LinearGradientMode GradientMode = LinearGradientMode.Horizontal;
        public Color BottomLine = Color.Transparent;

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            if (Width > 0 && Height > 0)
            {
                using (LinearGradientBrush br = new LinearGradientBrush(
                    new Rectangle(0, 0, Width, Height), GradientStart, GradientEnd, GradientMode))
                {
                    e.Graphics.FillRectangle(br, ClientRectangle);
                }
            }
            if (BottomLine != Color.Transparent)
            {
                using (Pen p = new Pen(BottomLine, 1))
                    e.Graphics.DrawLine(p, 0, Height - 1, Width, Height - 1);
            }
        }
    }

    public class ModernButton : Button
    {
        public int Radius = 7;
        public Color HoverBack = Color.Transparent;
        public Color BorderCol = Color.Transparent;

        float hoverT = 0f;
        float hoverTarget = 0f;
        Timer timer;
        bool pressed = false;

        public ModernButton()
        {
            DoubleBuffered = true;
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            MouseEnter += (s, e) => { hoverTarget = 1f; EnsureTimer(); };
            MouseLeave += (s, e) => { hoverTarget = 0f; pressed = false; EnsureTimer(); };
            MouseDown += (s, e) => { if (e.Button == MouseButtons.Left) pressed = true; };
            MouseUp += (s, e) => { pressed = false; };
        }

        void EnsureTimer()
        {
            if (timer == null)
            {
                timer = new Timer { Interval = 16 };
                timer.Tick += (s, e) =>
                {
                    hoverT += (hoverTarget - hoverT) * 0.28f;
                    if (Math.Abs(hoverTarget - hoverT) < 0.005f) { hoverT = hoverTarget; timer.Stop(); }
                    Invalidate();
                };
            }
            if (!timer.Enabled) timer.Start();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            e.Graphics.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            Color baseCol = BackColor;
            Color curBg = baseCol;
            if (HoverBack != Color.Transparent) curBg = Anim.Lerp(baseCol, HoverBack, hoverT);
            else curBg = ControlPaint.Light(baseCol, 0.14f * hoverT);
            if (pressed) curBg = ControlPaint.Dark(curBg, 0.08f);

            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            using (GraphicsPath path = SmoothPanel.GetPath(r, Radius))
            {
                using (SolidBrush br = new SolidBrush(curBg)) e.Graphics.FillPath(br, path);
                if (BorderCol != Color.Transparent) using (Pen p = new Pen(BorderCol, 1)) e.Graphics.DrawPath(p, path);
            }
            TextRenderer.DrawText(e.Graphics, Text, Font, r, ForeColor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }
    }

    public class RiskBadge : SmoothPanel
    {
        public string LabelText = "✓ SAFE";
        public Color TextColor = Color.Black;

        public RiskBadge()
        {
            Radius = 9;
            DoubleBuffered = true;
            Size = new Size(100, 18);
            Font = new Font("Segoe UI", 7f, FontStyle.Bold);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            e.Graphics.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            TextRenderer.DrawText(e.Graphics, LabelText, Font, r, TextColor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }
    }

    public class NavItem : Control
    {
        public string Icon = "";
        public Color AccentColor = Color.FromArgb(163, 230, 53);
        public Color NormalBg = Color.FromArgb(7, 9, 8);
        public Color HoverBg = Color.FromArgb(16, 20, 18);
        public Color TextColor = Color.FromArgb(139, 153, 149);

        bool active = false;
        float hoverT = 0f, hoverTarget = 0f;
        float activeT = 0f, activeTarget = 0f;
        Timer timer;
        Font iconFont;
        Font textFontNormal;
        Font textFontBold;

        public bool Active
        {
            get { return active; }
            set { active = value; activeTarget = value ? 1f : 0f; EnsureTimer(); Invalidate(); }
        }

        public NavItem()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
                   | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            Cursor = Cursors.Hand;
            iconFont = new Font("Segoe UI Emoji", 11f);
            textFontNormal = new Font("Segoe UI", 9.5f, FontStyle.Regular);
            textFontBold = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            MouseEnter += (s, e) => { hoverTarget = 1f; EnsureTimer(); };
            MouseLeave += (s, e) => { hoverTarget = 0f; EnsureTimer(); };
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (iconFont != null) iconFont.Dispose();
                if (textFontNormal != null) textFontNormal.Dispose();
                if (textFontBold != null) textFontBold.Dispose();
                if (timer != null) timer.Dispose();
            }
            base.Dispose(disposing);
        }

        void EnsureTimer()
        {
            if (timer == null)
            {
                timer = new Timer { Interval = 16 };
                timer.Tick += (s, e) =>
                {
                    hoverT += (hoverTarget - hoverT) * 0.28f;
                    activeT += (activeTarget - activeT) * 0.28f;
                    bool done = Math.Abs(hoverTarget - hoverT) < 0.005f && Math.Abs(activeTarget - activeT) < 0.005f;
                    if (Math.Abs(hoverTarget - hoverT) < 0.005f) hoverT = hoverTarget;
                    if (Math.Abs(activeTarget - activeT) < 0.005f) activeT = activeTarget;
                    if (done) timer.Stop();
                    Invalidate();
                };
            }
            if (!timer.Enabled) timer.Start();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            e.Graphics.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            Color bg = Anim.Lerp(NormalBg, HoverBg, hoverT);
            using (var br = new SolidBrush(bg)) e.Graphics.FillRectangle(br, ClientRectangle);

            if (activeT > 0.01f)
            {
                int sw = (int)(4 * activeT);
                using (var sb = new SolidBrush(AccentColor)) e.Graphics.FillRectangle(sb, 0, 6, sw, Height - 12);
            }

            Color tc = Anim.Lerp(TextColor, AccentColor, activeT);
            Color ic = Anim.Lerp(TextColor, AccentColor, activeT);

            int iconX = 16;
            int iconW = 26;
            using (var ibr = new SolidBrush(ic))
            {
                e.Graphics.DrawString(Icon, iconFont, ibr, iconX, (Height - 20) / 2f);
            }
            TextRenderer.DrawText(e.Graphics, Text,
                active ? textFontBold : textFontNormal,
                new Rectangle(iconX + iconW, 0, Width - iconW - iconX, Height), tc,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
        }
    }

    public partial class MainForm : Form
    {
        Color bgMain = Color.FromArgb(10, 13, 12), bgSide = Color.FromArgb(7, 9, 8), bgCard = Color.FromArgb(20, 26, 24), borderCol = Color.FromArgb(35, 43, 39);
        Color accent = Color.FromArgb(163, 230, 53), accent2 = Color.FromArgb(56, 189, 248);
        Color textMain = Color.FromArgb(238, 242, 240), textDim = Color.FromArgb(139, 153, 149);

        GradientPanel topBar, side;
        Panel content;
        Label status, logoLbl, verLbl, themeLbl, titleLbl;
        List<NavItem> nav = new List<NavItem>();
        string lang = "RU"; int curTab = 0; bool snowOn = true;

        Timer busyTimer;
        bool busyActive = false;
        string busyMessage = "";
        int busyDot = 0;

        float[] sx = new float[32], sy = new float[32], ssp = new float[32], ssz = new float[32], sph = new float[32];
        float snowTime = 0f;

        [DllImport("psapi.dll")] static extern bool EmptyWorkingSet(IntPtr hwProc);
        [DllImport("user32.dll")] static extern int SendMessage(IntPtr hWnd, int Msg, int wParam, int lParam);
        [DllImport("user32.dll")] static extern bool ReleaseCapture();
        [DllImport("ntdll.dll")] static extern int NtSetTimerResolution(uint DesiredResolution, bool SetResolution, out uint CurrentResolution);

        string T(string ru, string ua, string en) { return lang == "UA" ? ua : (lang == "EN" ? en : ru); }

        public MainForm()
        {
            DoubleBuffered = true;
            Text = "UltraBooster v2.2";
            Size = new Size(1240, 740);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = bgMain;
            ForeColor = textMain;
            FormBorderStyle = FormBorderStyle.None;
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            topBar = new GradientPanel
            {
                Dock = DockStyle.Top,
                Height = 44,
                GradientStart = Color.FromArgb(11, 13, 12),
                GradientEnd = Color.FromArgb(18, 24, 22),
                GradientMode = LinearGradientMode.Horizontal,
                BottomLine = borderCol
            };
            titleLbl = new Label
            {
                Text = "UltraBooster  v2.2  —  Tweaks Pack (CS2 / Roblox / Input Lag)",
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                ForeColor = textDim,
                Location = new Point(245, 15),
                AutoSize = true,
                BackColor = Color.Transparent
            };
            Button snowBtn = new ModernButton { Text = "❄", Size = new Size(40, 30), Location = new Point(1084, 7), BackColor = bgCard, ForeColor = accent2, Font = new Font("Segoe UI", 11, FontStyle.Bold), Cursor = Cursors.Hand, Radius = 8 };
            snowBtn.Click += (s, e) => { snowOn = !snowOn; content.Invalidate(); Ok(T(snowOn ? "Новогодний снег включен!" : "Снег выключен.", snowOn ? "Новорічний сніг увімкнено!" : "Сніг вимкнено.", snowOn ? "Snowfall enabled!" : "Snowfall disabled.")); };
            Button minBtn = new ModernButton { Text = "—", Size = new Size(40, 30), Location = new Point(1130, 7), BackColor = bgCard, ForeColor = textMain, Font = new Font("Segoe UI", 9, FontStyle.Bold), Cursor = Cursors.Hand, Radius = 8 };
            minBtn.Click += (s, e) => WindowState = FormWindowState.Minimized;
            Button clsBtn = new ModernButton { Text = "✕", Size = new Size(40, 30), Location = new Point(1176, 7), BackColor = Color.FromArgb(190, 45, 60), ForeColor = Color.White, Font = new Font("Segoe UI", 9, FontStyle.Bold), Cursor = Cursors.Hand, Radius = 8 };
            clsBtn.Click += (s, e) => Application.Exit();
            topBar.Controls.Add(titleLbl);
            topBar.Controls.Add(snowBtn);
            topBar.Controls.Add(minBtn);
            topBar.Controls.Add(clsBtn);
            topBar.MouseDown += (s, e) => { if (e.Button == MouseButtons.Left) { ReleaseCapture(); SendMessage(Handle, 0xA1, 0x2, 0); } };

            side = new GradientPanel
            {
                Dock = DockStyle.Left,
                Width = 235,
                GradientStart = Color.FromArgb(7, 9, 8),
                GradientEnd = Color.FromArgb(10, 14, 12),
                GradientMode = LinearGradientMode.Vertical,
                BottomLine = Color.Transparent
            };
            logoLbl = new Label { Text = "UB  UltraBooster", Font = new Font("Segoe UI", 14f, FontStyle.Bold), ForeColor = accent, Location = new Point(20, 12), AutoSize = true, BackColor = Color.Transparent };
            verLbl = new Label { Text = "❄  TWEAKS PACK  v2.2", Font = new Font("Segoe UI", 8f, FontStyle.Bold), ForeColor = accent2, Location = new Point(20, 38), AutoSize = true, BackColor = Color.Transparent };
            side.Controls.Add(logoLbl);
            side.Controls.Add(verLbl);

            for (int i = 0; i < 8; i++)
            {
                int idx = i;
                NavItem n = new NavItem
                {
                    Location = new Point(0, 64 + i * 38),
                    Size = new Size(235, 36),
                    NormalBg = bgSide,
                    HoverBg = bgCard,
                    AccentColor = accent,
                    TextColor = textDim
                };
                n.Click += (s, e) => Tab(idx);
                nav.Add(n);
                side.Controls.Add(n);
            }

            themeLbl = new Label { Text = "Фон / Тема:", Font = new Font("Segoe UI", 8f, FontStyle.Bold), ForeColor = textDim, Location = new Point(20, 510), AutoSize = true, BackColor = Color.Transparent };
            side.Controls.Add(themeLbl);
            Color[] thColors = new Color[] { Color.FromArgb(163, 230, 53), Color.FromArgb(56, 189, 248), Color.FromArgb(244, 63, 94), Color.FromArgb(168, 85, 247) };
            for (int i = 0; i < 4; i++)
            {
                int thIdx = i;
                Button tb = new ModernButton { Text = "", Size = new Size(42, 22), Location = new Point(20 + i * 50, 532), BackColor = thColors[i], Cursor = Cursors.Hand, Radius = 6 };
                tb.Click += (s, e) => SetTheme(thIdx);
                side.Controls.Add(tb);
            }

            string[] langs = new string[] { "RU", "UA", "EN" };
            for (int i = 0; i < 3; i++)
            {
                string lCode = langs[i];
                Button lb = new ModernButton { Text = lCode, Size = new Size(60, 28), Location = new Point(20 + i * 66, 568), Font = new Font("Segoe UI", 8.5f, FontStyle.Bold), BackColor = bgCard, ForeColor = accent, Cursor = Cursors.Hand, Radius = 7 };
                lb.Click += (s, e) => { lang = lCode; UpdateNav(); Tab(curTab); Ok(T("Язык: Русский", "Мова: Українська", "Language: English")); };
                side.Controls.Add(lb);
            }

            content = new SmoothPanel { Dock = DockStyle.Fill, BackColor = bgMain, AutoScroll = true };
            content.Paint += (s, e) =>
            {
                if (!snowOn) return;
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                for (int i = 0; i < 32; i++)
                {
                    float fk = (float)(Math.Sin(snowTime * 3f + sph[i] * 3f) * 0.5 + 0.5);
                    int alpha = 55 + (int)(fk * 95);
                    using (Brush sb = new SolidBrush(Color.FromArgb(alpha, 224, 242, 254)))
                        e.Graphics.FillEllipse(sb, sx[i], sy[i], ssz[i], ssz[i]);
                }
            };

            status = new Label
            {
                Dock = DockStyle.Bottom,
                Height = 38,
                BackColor = bgSide,
                ForeColor = accent,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(24, 0, 0, 0)
            };

            Controls.Add(content);
            Controls.Add(status);
            Controls.Add(side);
            Controls.Add(topBar);

            Random rnd = new Random();
            int initW = Math.Max(960, Width);
            for (int i = 0; i < 32; i++)
            {
                sx[i] = rnd.Next(0, initW);
                sy[i] = rnd.Next(0, 700);
                ssp[i] = 0.6f + (float)rnd.NextDouble() * 1.4f;
                ssz[i] = 1.5f + (float)rnd.NextDouble() * 2.5f;
                sph[i] = (float)(rnd.NextDouble() * Math.PI * 2);
            }

            Timer snowTimer = new Timer { Interval = 30 };
            snowTimer.Tick += (s, e) =>
            {
                if (!snowOn) return;
                snowTime += 0.03f;
                int w = Math.Max(960, content.ClientSize.Width);
                for (int i = 0; i < 32; i++)
                {
                    sy[i] += ssp[i];
                    sx[i] += (float)Math.Sin(sy[i] * 0.025 + sph[i]) * 0.55f;
                    if (sy[i] > content.ClientSize.Height + 5)
                    {
                        sy[i] = -5;
                        sx[i] = rnd.Next(0, w);
                    }
                }
                content.Invalidate();
            };
            snowTimer.Start();

            UpdateNav();
            Ok(T("Готов к работе [v2.2 Tweaks Pack].", "Готовий до роботи [v2.2 Tweaks Pack].", "Ready [v2.2 Tweaks Pack]."));
            Tab(0);
        }

        Color RiskColor(Risk r)
        {
            if (r == Risk.Safe) return Color.FromArgb(34, 197, 94);
            if (r == Risk.Experimental) return Color.FromArgb(250, 204, 21);
            return Color.FromArgb(239, 68, 68);
        }

        string RiskText(Risk r)
        {
            if (r == Risk.Safe) return T("✓ БЕЗОПАСНО", "✓ БЕЗПЕЧНО", "✓ SAFE");
            if (r == Risk.Experimental) return T("! ЭКСП", "! ЕКСП", "! EXP");
            return T("✕ ОПАСНО", "✕ НЕБЕЗПЕЧНО", "✕ RISK");
        }

        void AddRiskBadge(Panel p, Risk r)
        {
            SmoothPanel sp = p as SmoothPanel;
            if (sp != null) sp.RiskStrip = RiskColor(r);
            RiskBadge b = new RiskBadge();
            b.LabelText = RiskText(r);
            b.BackColor = RiskColor(r);
            b.TextColor = (r == Risk.Dangerous) ? Color.White : Color.FromArgb(20, 20, 20);
            b.Location = new Point(p.Width - 112, p.Height - 22);
            b.Size = new Size(100, 18);
            p.Controls.Add(b);
            b.BringToFront();
        }

        void ApplyThemeColors()
        {
            BackColor = bgMain;
            topBar.GradientStart = Color.FromArgb(Math.Max(0, bgSide.R + 2), Math.Max(0, bgSide.G + 2), Math.Max(0, bgSide.B + 2));
            topBar.GradientEnd = Color.FromArgb(Math.Min(255, bgCard.R + 2), Math.Min(255, bgCard.G + 2), Math.Min(255, bgCard.B + 2));
            topBar.BottomLine = borderCol;
            topBar.Invalidate();
            side.GradientStart = bgSide;
            side.GradientEnd = Color.FromArgb(Math.Min(255, bgSide.R + 4), Math.Min(255, bgSide.G + 4), Math.Min(255, bgSide.B + 4));
            side.Invalidate();
            content.BackColor = bgMain;
            status.BackColor = bgSide;
            status.ForeColor = accent;
            logoLbl.ForeColor = accent;
            verLbl.ForeColor = accent2;
            themeLbl.ForeColor = textDim;
            for (int i = 0; i < nav.Count; i++)
            {
                nav[i].NormalBg = bgSide;
                nav[i].HoverBg = bgCard;
                nav[i].AccentColor = accent;
                nav[i].TextColor = textDim;
                nav[i].Invalidate();
            }
        }

        void SetTheme(int idx)
        {
            if (idx == 0) { bgMain = Color.FromArgb(10, 13, 12); bgSide = Color.FromArgb(7, 9, 8); bgCard = Color.FromArgb(20, 26, 24); borderCol = Color.FromArgb(35, 43, 39); accent = Color.FromArgb(163, 230, 53); accent2 = Color.FromArgb(56, 189, 248); }
            if (idx == 1) { bgMain = Color.FromArgb(9, 14, 24); bgSide = Color.FromArgb(6, 10, 20); bgCard = Color.FromArgb(17, 26, 42); borderCol = Color.FromArgb(30, 46, 72); accent = Color.FromArgb(56, 189, 248); accent2 = Color.FromArgb(163, 230, 53); }
            if (idx == 2) { bgMain = Color.FromArgb(20, 11, 13); bgSide = Color.FromArgb(15, 8, 10); bgCard = Color.FromArgb(31, 18, 22); borderCol = Color.FromArgb(52, 29, 35); accent = Color.FromArgb(244, 63, 94); accent2 = Color.FromArgb(251, 146, 60); }
            if (idx == 3) { bgMain = Color.FromArgb(9, 9, 13); bgSide = Color.FromArgb(5, 5, 9); bgCard = Color.FromArgb(20, 18, 28); borderCol = Color.FromArgb(38, 34, 52); accent = Color.FromArgb(168, 85, 247); accent2 = Color.FromArgb(56, 189, 248); }
            ApplyThemeColors();
            Tab(curTab);
            Ok(T("Тема оформления изменена!", "Тему оформлення змінено!", "Theme updated!"));
        }

        void PatchDiscord(string key, bool val)
        {
            try
            {
                string dCfg = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), @"discord\settings.json");
                if (!File.Exists(dCfg)) return;
                char q = (char)34;
                string kStr = q + key + q;
                string s = File.ReadAllText(dCfg);
                if (s.Contains(kStr)) s = s.Replace(kStr + ": " + (!val).ToString().ToLower(), kStr + ": " + val.ToString().ToLower());
                else if (s.StartsWith("{")) s = "{\r\n  " + kStr + ": " + val.ToString().ToLower() + "," + s.Substring(1);
                File.WriteAllText(dCfg, s);
            }
            catch { }
        }

        void UpdateNav()
        {
            themeLbl.Text = T("Фон / Тема:", "Фон / Тема:", "Background / Theme:");
            string[] icons = new string[] { "🏠", "⚡", "🎯", "🎮", "🌐", "🖱", "🖥", "🌡" };
            string[] names = new string[] {
                T("Главная", "Головна", "Dashboard"),
                T("Оптимизация", "Оптимізація", "Optimization"),
                "Counter-Strike 2",
                "Roblox",
                T("Сеть / Интернет", "Мережа / Інтернет", "Network / Internet"),
                "Input Lag",
                T("Драйверы GPU", "Драйвери GPU", "GPU Drivers"),
                T("Температуры", "Температури", "Temperatures")
            };
            for (int i = 0; i < nav.Count; i++)
            {
                nav[i].Text = names[i];
                nav[i].Icon = icons[i];
                nav[i].Invalidate();
            }
        }

        void EnsureBusyTimer()
        {
            if (busyTimer == null)
            {
                busyTimer = new Timer { Interval = 220 };
                busyTimer.Tick += (s, e) =>
                {
                    if (!busyActive) { busyTimer.Stop(); return; }
                    busyDot = (busyDot + 1) % 4;
                    string dots = new string('.', busyDot);
                    status.Text = "   ⏳ " + busyMessage + dots;
                };
            }
        }

        void RunWithBusy(string message, Action work)
        {
            if (busyActive) return;
            busyActive = true;
            busyMessage = message;
            busyDot = 0;
            status.Text = "   ⏳ " + busyMessage;
            EnsureBusyTimer();
            if (!busyTimer.Enabled) busyTimer.Start();

            System.Threading.Thread t = new System.Threading.Thread(() =>
            {
                try { work(); }
                catch (Exception ex) { Ok("Ошибка: " + ex.Message); }
                try
                {
                    BeginInvoke((Action)(() =>
                    {
                        if (busyTimer != null) { try { busyTimer.Stop(); } catch { } }
                        busyActive = false;
                    }));
                }
                catch { }
            });
            t.IsBackground = true;
            t.Start();
        }

        void Ok(string m)
        {
            if (busyActive)
            {
                busyActive = false;
                if (busyTimer != null) { try { busyTimer.Stop(); } catch { } }
            }
            string txt = "      " + m;
            if (InvokeRequired)
            {
                try { BeginInvoke((Action)(() => { status.Text = txt; })); } catch { }
            }
            else
            {
                status.Text = txt;
            }
        }

        Panel Card(int x, int y, int w, int h)
        {
            return new SmoothPanel { Location = new Point(x, y), Size = new Size(w, h), BackColor = bgCard, Radius = 11, BorderColor = borderCol };
        }

        Button Btn(string t, int x, int y, int w, bool pri, Action act)
        {
            Button b = new ModernButton
            {
                Text = t,
                Location = new Point(x, y),
                Size = new Size(w, 34),
                Font = new Font("Segoe UI", 9.2f, pri ? FontStyle.Bold : FontStyle.Regular),
                BackColor = pri ? accent : Color.FromArgb(30, 36, 33),
                ForeColor = pri ? Color.FromArgb(12, 16, 14) : textMain,
                Cursor = Cursors.Hand,
                Radius = 8
            };
            b.Click += (s, e) => act();
            return b;
        }

        void Row(int y, string t, string d, Risk risk, Action on, Action off)
        {
            Panel p = Card(28, y, 895, 78);
            p.Controls.Add(new Label { Text = t, Font = new Font("Segoe UI", 10.5f, FontStyle.Bold), ForeColor = textMain, Location = new Point(20, 14), AutoSize = true, BackColor = Color.Transparent });
            p.Controls.Add(new Label { Text = d, Font = new Font("Segoe UI", 9f), ForeColor = textDim, Location = new Point(20, 42), AutoSize = true, BackColor = Color.Transparent });
            p.Controls.Add(Btn(T("Включить", "Увімкнути", "Enable"), 668, 17, 104, true, on));
            p.Controls.Add(Btn(T("Откатить", "Відкотити", "Revert"), 782, 17, 96, false, off));
            AddRiskBadge(p, risk);
            content.Controls.Add(p);
        }

        void SingleRow(int y, string t, string d, string btnText, Risk risk, Action act)
        {
            Panel p = Card(28, y, 895, 78);
            p.Controls.Add(new Label { Text = t, Font = new Font("Segoe UI", 10.5f, FontStyle.Bold), ForeColor = textMain, Location = new Point(20, 14), AutoSize = true, BackColor = Color.Transparent });
            p.Controls.Add(new Label { Text = d, Font = new Font("Segoe UI", 9f), ForeColor = textDim, Location = new Point(20, 42), AutoSize = true, BackColor = Color.Transparent });
            p.Controls.Add(Btn(btnText, 740, 17, 138, true, act));
            AddRiskBadge(p, risk);
            content.Controls.Add(p);
        }

        void Tab(int idx)
        {
            curTab = idx;
            for (int i = 0; i < nav.Count; i++) nav[i].Active = (i == idx);
            content.SuspendLayout();
            content.AutoScrollPosition = Point.Empty;
            content.Controls.Clear();
            if (idx == 0) Home();
            else if (idx == 1) WinOpt();
            else if (idx == 2) { Cs2Tab(); Cs2ExtraTweaks(); }
            else if (idx == 3) { RobloxTab(); RobloxExtraTweaks(); }
            else if (idx == 4) Net();
            else if (idx == 5) { InputLag(); InputLagExtraTweaks(); }
            else if (idx == 6) DriversSoon();
            else if (idx == 7) TempsSoon();
            content.PerformLayout();
            content.AutoScrollPosition = Point.Empty;
            content.ResumeLayout();
        }

        string Wmi(string c, string p) { try { using (var s = new ManagementObjectSearcher("SELECT " + p + " FROM " + c)) foreach (ManagementObject o in s.Get()) if (o[p] != null) return o[p].ToString().Trim(); } catch { } return "N/A"; }

        void Home()
        {
            content.Controls.Add(new Label { Text = T("Конфигурация системы", "Конфігурація системи", "System Configuration"), Font = new Font("Segoe UI", 16f, FontStyle.Bold), ForeColor = textMain, Location = new Point(28, 18), AutoSize = true, BackColor = Color.Transparent });
            long rb = 0; long.TryParse(Wmi("Win32_ComputerSystem", "TotalPhysicalMemory"), out rb);
            string diskFree = "N/A";
            try { diskFree = Math.Round(new DriveInfo("C").AvailableFreeSpace / 1073741824.0) + " GB Free"; } catch { }
            string[] t = new string[] { T("Процессор", "Процесор", "Processor"), T("Видеокарта", "Відеокарта", "Graphics Card"), T("Память", "Пам'ять", "Memory"), T("Диск C:", "Диск C:", "Drive C:") };
            string[] v = new string[] { Wmi("Win32_Processor", "Name"), Wmi("Win32_VideoController", "Name"), (rb > 0 ? Math.Round(rb / 1073741824.0) + " GB RAM" : "N/A"), diskFree };
            for (int i = 0; i < 4; i++)
            {
                Panel c = Card(28 + (i % 2) * 310, 62 + (i / 2) * 106, 296, 94);
                c.Controls.Add(new Label { Text = t[i], Font = new Font("Segoe UI", 9f, FontStyle.Bold), ForeColor = accent, Location = new Point(18, 13), AutoSize = true, BackColor = Color.Transparent });
                c.Controls.Add(new Label { Text = v[i], Font = new Font("Segoe UI", 9.5f), ForeColor = textMain, Location = new Point(18, 39), Size = new Size(266, 46), BackColor = Color.Transparent });
                content.Controls.Add(c);
            }

            Panel log = Card(648, 62, 286, 332);
            log.Controls.Add(new Label { Text = "❄  Tweaks Pack v2.2", Font = new Font("Segoe UI", 11f, FontStyle.Bold), ForeColor = accent, Location = new Point(20, 16), AutoSize = true, BackColor = Color.Transparent });
            string notes = T(
                "• v2.2: Новые твики\n   CS2: HAGS, копирование запуска,\n   расширенный autoexec, точечный FSO\n   Roblox: High GPU, чистка версий,\n   умное слияние FastFlags\n   Input Lag: ускорение мыши off,\n   таймер 0.5 мс, USB Suspend off,\n   анимации Windows off\n\n• v2.1: 7 новых сетевых твиков\n   NIC Power Save, NetBIOS, DoH,\n   Autotuning, DNS Cache, ICMP,\n   Show netsh tcp global\n\n• Всё из v2.0 сохранено:\n   17 твиков Windows, CS2, Roblox,\n   24 сервера пинга, GPU и Температуры",
                "• v2.2: Нові твіки\n   CS2: HAGS, копіювання запуску,\n   розширений autoexec, точковий FSO\n   Roblox: High GPU, чистка версій,\n   розумне злиття FastFlags\n   Input Lag: прискорення миші off,\n   таймер 0.5 мс, USB Suspend off,\n   анімації Windows off\n\n• v2.1: 7 нових мережевих твіків\n   NIC Power Save, NetBIOS, DoH,\n   Autotuning, DNS Cache, ICMP,\n   Show netsh tcp global\n\n• Все з v2.0 збережено:\n   17 твіків Windows, CS2, Roblox,\n   24 сервери пінгу, GPU і Температури",
                "• v2.2: New tweaks\n   CS2: HAGS, launch options copy,\n   extended autoexec, per-app FSO\n   Roblox: High GPU, clean versions,\n   smart FastFlags merge\n   Input Lag: mouse accel off,\n   0.5 ms timer, USB Suspend off,\n   Windows animations off\n\n• v2.1: 7 new network tweaks\n   NIC Power Save, NetBIOS, DoH,\n   Autotuning, DNS Cache, ICMP,\n   Show netsh tcp global\n\n• All from v2.0 preserved:\n   17 Windows tweaks, CS2, Roblox,\n   24 ping servers, GPU & Temps"
            );
            log.Controls.Add(new Label { Text = notes, Font = new Font("Segoe UI", 8.5f), ForeColor = textMain, Location = new Point(20, 46), Size = new Size(250, 280), BackColor = Color.Transparent });
            content.Controls.Add(log);
        }

        void WinOpt()
        {
            content.Controls.Add(new Label { Text = T("Оптимизация Windows (Pro Tweaks)", "Оптимізація Windows (Pro Tweaks)", "Windows Optimization (Pro Tweaks)"), Font = new Font("Segoe UI", 16f, FontStyle.Bold), ForeColor = textMain, Location = new Point(28, 18), AutoSize = true, BackColor = Color.Transparent });

            int yy = 62;
            Row(yy, T("Отключение MPO (Multi-Plane Overlay)", "Вимкнення MPO (Multi-Plane Overlay)", "Disable MPO (Multi-Plane Overlay)"), T("Убирает микрофризы AMD/Intel GPU. Требуется перезагрузка ПК.", "Прибирає мікрофризи AMD/Intel GPU. Потрібне перезавантаження ПК.", "Removes AMD/Intel GPU micro-stutters. PC reboot required."), Risk.Experimental,
                () => { Reg(Registry.LocalMachine, @"SOFTWARE\Microsoft\Windows\Dwm", "OverlayTestMode", 5, RegistryValueKind.DWord); Ok(T("MPO отключен! Перезагрузите ПК.", "MPO вимкнено! Перезавантажте ПК.", "MPO disabled! Reboot PC.")); },
                () => { RegDel(Registry.LocalMachine, @"SOFTWARE\Microsoft\Windows\Dwm", "OverlayTestMode"); Ok(T("MPO возвращен по умолчанию.", "MPO повернуто за замовчуванням.", "MPO reverted to default.")); });
            yy += 86;
            Row(yy, T("Отключение VBS / HVCI / Credential Guard", "Вимкнення VBS / HVCI / Credential Guard", "Disable VBS / HVCI / Credential Guard"), T("Отключает виртуализацию безопасности — +5–15% FPS в играх (нужна перезагрузка).", "Вимикає віртуалізацію безпеки — +5–15% FPS в іграх (потрібне перезавантаження).", "Disables Virtualization-Based Security — +5–15% FPS in games (reboot required)."), Risk.Dangerous,
                () =>
                {
                    Reg(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Control\DeviceGuard", "EnableVirtualizationBasedSecurity", 0, RegistryValueKind.DWord);
                    Reg(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Control\DeviceGuard\Scenarios\HypervisorEnforcedCodeIntegrity", "Enabled", 0, RegistryValueKind.DWord);
                    Reg(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Control\DeviceGuard\Scenarios\CredentialGuard", "Enabled", 0, RegistryValueKind.DWord);
                    Ok(T("VBS / HVCI / Credential Guard отключены! Перезагрузите ПК.", "VBS / HVCI / Credential Guard вимкнено! Перезавантажте ПК.", "VBS / HVCI / Credential Guard disabled! Reboot PC."));
                },
                () =>
                {
                    RegDel(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Control\DeviceGuard", "EnableVirtualizationBasedSecurity");
                    RegDel(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Control\DeviceGuard\Scenarios\HypervisorEnforcedCodeIntegrity", "Enabled");
                    RegDel(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Control\DeviceGuard\Scenarios\CredentialGuard", "Enabled");
                    Ok(T("VBS / HVCI / Credential Guard возвращены.", "VBS / HVCI / Credential Guard повернуто.", "VBS / HVCI / Credential Guard reverted."));
                });
            yy += 86;
            Row(yy, T("Unpark CPU (разблокировка всех ядер)", "Unpark CPU (розблокування всіх ядер)", "Unpark CPU (unlock all cores)"), T("Убирает парковку ядер процессора — все ядра всегда активны, меньше микрофризов.", "Прибирає паркування ядер процесора — всі ядра завжди активні, менше мікрофризів.", "Disables CPU core parking — all cores stay active, fewer micro-stutters."), Risk.Experimental,
                () =>
                {
                    Cmd("powercfg -attributes SUB_PROCESSOR 0cc5b647-c1df-4637-891a-dec35c318583 -ATTRIB_HIDE");
                    Cmd("powercfg -setacvalueindex SCHEME_CURRENT SUB_PROCESSOR 0cc5b647-c1df-4637-891a-dec35c318583 100");
                    Cmd("powercfg -setdcvalueindex SCHEME_CURRENT SUB_PROCESSOR 0cc5b647-c1df-4637-891a-dec35c318583 100");
                    Cmd("powercfg -setactive SCHEME_CURRENT");
                    Ok(T("Парковка ядер отключена — все ядра работают!", "Паркування ядер вимкнено — всі ядра працюють!", "CPU core parking disabled — all cores active!"));
                },
                () =>
                {
                    Cmd("powercfg -setacvalueindex SCHEME_CURRENT SUB_PROCESSOR 0cc5b647-c1df-4637-891a-dec35c318583 10");
                    Cmd("powercfg -setdcvalueindex SCHEME_CURRENT SUB_PROCESSOR 0cc5b647-c1df-4637-891a-dec35c318583 10");
                    Cmd("powercfg -setactive SCHEME_CURRENT");
                    Ok(T("Парковка ядер возвращена (10%).", "Паркування ядер повернуто (10%).", "CPU core parking restored (10%)."));
                });
            yy += 86;
            Row(yy, T("Игровой режим Windows (Game Mode)", "Ігровий режим Windows (Game Mode)", "Windows Game Mode"), T("Приоритизирует игру, отключает фоновые задачи во время игры.", "Пріоритезує гру, вимикає фонові задачі під час гри.", "Prioritizes the game and suppresses background tasks while gaming."), Risk.Safe,
                () =>
                {
                    Reg(Registry.CurrentUser, @"Software\Microsoft\GameBar", "AutoGameModeEnabled", 1, RegistryValueKind.DWord);
                    Reg(Registry.CurrentUser, @"Software\Microsoft\GameBar", "AllowAutoGameMode", 1, RegistryValueKind.DWord);
                    Ok(T("Игровой режим Windows включен!", "Ігровий режим Windows увімкнено!", "Windows Game Mode enabled!"));
                },
                () =>
                {
                    Reg(Registry.CurrentUser, @"Software\Microsoft\GameBar", "AutoGameModeEnabled", 0, RegistryValueKind.DWord);
                    Reg(Registry.CurrentUser, @"Software\Microsoft\GameBar", "AllowAutoGameMode", 0, RegistryValueKind.DWord);
                    Ok(T("Игровой режим Windows выключен.", "Ігровий режим Windows вимкнено.", "Windows Game Mode disabled."));
                });
            yy += 86;
            Row(yy, T("Отключение Power Throttling (энергосбережение CPU)", "Вимкнення Power Throttling (енергозбереження CPU)", "Disable Power Throttling (CPU)"), T("Процессор не сбрасывает частоту у активных приложений и игр.", "Процесор не скидає частоту в активних додатків та ігор.", "CPU won't throttle frequency for active apps and games."), Risk.Experimental,
                () => { Reg(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Control\Power\PowerThrottling", "PowerThrottlingOff", 1, RegistryValueKind.DWord); Ok(T("Power Throttling отключен!", "Power Throttling вимкнено!", "Power Throttling disabled!")); },
                () => { RegDel(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Control\Power\PowerThrottling", "PowerThrottlingOff"); Ok(T("Power Throttling возвращен.", "Power Throttling повернуто.", "Power Throttling reverted.")); });
            yy += 86;
            Row(yy, T("Отключение телеметрии Windows (DiagTrack)", "Вимкнення телеметрії Windows (DiagTrack)", "Disable Windows Telemetry (DiagTrack)"), T("Останавливает и отключает службу телеметрии, снимает лишнюю нагрузку на диск и сеть.", "Зупиняє та вимикає службу телеметрії, знімає зайве навантаження на диск і мережу.", "Stops and disables telemetry service, removes disk and network overhead."), Risk.Safe,
                () =>
                {
                    Reg(Registry.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\DataCollection", "AllowTelemetry", 0, RegistryValueKind.DWord);
                    Cmd("sc stop DiagTrack & sc config DiagTrack start= disabled");
                    Cmd("sc stop dmwappushservice & sc config dmwappushservice start= disabled");
                    Ok(T("Телеметрия Windows отключена!", "Телеметрія Windows вимкнено!", "Windows Telemetry disabled!"));
                },
                () =>
                {
                    RegDel(Registry.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\DataCollection", "AllowTelemetry");
                    Cmd("sc config DiagTrack start= auto & sc start DiagTrack");
                    Cmd("sc config dmwappushservice start= demand");
                    Ok(T("Телеметрия возвращена.", "Телеметрію повернуто.", "Telemetry reverted."));
                });
            yy += 86;
            Row(yy, T("Отключение Fullscreen Optimizations (FSO) и GameDVR", "Вимкнення Fullscreen Optimizations (FSO) та GameDVR", "Disable Fullscreen Optimizations (FSO) & GameDVR"), T("Игры идут в настоящем эксклюзивном полноэкранном режиме — меньше задержка ввода.", "Ігри йдуть у справжньому ексклюзивному повноекранному режимі — менша затримка вводу.", "Games run in true exclusive fullscreen — lower input latency."), Risk.Experimental,
                () =>
                {
                    Reg(Registry.CurrentUser, @"System\GameConfigStore", "GameDVR_Enabled", 0, RegistryValueKind.DWord);
                    Reg(Registry.CurrentUser, @"System\GameConfigStore", "GameDVR_FSEBehaviorMode", 2, RegistryValueKind.DWord);
                    Reg(Registry.CurrentUser, @"System\GameConfigStore", "GameDVR_HonorUserFSEBehaviorMode", 1, RegistryValueKind.DWord);
                    Reg(Registry.CurrentUser, @"System\GameConfigStore", "GameDVR_DXGIHonorFSEWindowsCompatible", 1, RegistryValueKind.DWord);
                    Reg(Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\GameDVR", "AppCaptureEnabled", 0, RegistryValueKind.DWord);
                    Ok(T("FSO и GameDVR отключены!", "FSO та GameDVR вимкнено!", "FSO & GameDVR disabled!"));
                },
                () =>
                {
                    Reg(Registry.CurrentUser, @"System\GameConfigStore", "GameDVR_Enabled", 1, RegistryValueKind.DWord);
                    Reg(Registry.CurrentUser, @"System\GameConfigStore", "GameDVR_FSEBehaviorMode", 0, RegistryValueKind.DWord);
                    Reg(Registry.CurrentUser, @"System\GameConfigStore", "GameDVR_HonorUserFSEBehaviorMode", 0, RegistryValueKind.DWord);
                    Reg(Registry.CurrentUser, @"System\GameConfigStore", "GameDVR_DXGIHonorFSEWindowsCompatible", 0, RegistryValueKind.DWord);
                    Reg(Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\GameDVR", "AppCaptureEnabled", 1, RegistryValueKind.DWord);
                    Ok(T("FSO и GameDVR возвращены.", "FSO та GameDVR повернуто.", "FSO & GameDVR reverted."));
                });
            yy += 86;
            Row(yy, T("Отключение Network Throttling", "Вимкнення Network Throttling", "Disable Network Throttling"), T("Снимает лимит пакетов в секунду для игр и голосовых чатов, снижает пинг.", "Знімає ліміт пакетів за секунду для ігор та голосових чатів, знижує пінг.", "Removes packets-per-second limit for games & voice, lowers ping."), Risk.Experimental,
                () =>
                {
                    Reg(Registry.LocalMachine, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile", "NetworkThrottlingIndex", -1, RegistryValueKind.DWord);
                    Reg(Registry.LocalMachine, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile", "SystemResponsiveness", 10, RegistryValueKind.DWord);
                    Ok(T("Network Throttling отключен!", "Network Throttling вимкнено!", "Network Throttling disabled!"));
                },
                () =>
                {
                    Reg(Registry.LocalMachine, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile", "NetworkThrottlingIndex", 10, RegistryValueKind.DWord);
                    Reg(Registry.LocalMachine, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile", "SystemResponsiveness", 20, RegistryValueKind.DWord);
                    Ok(T("Network Throttling возвращен.", "Network Throttling повернуто.", "Network Throttling reverted."));
                });
            yy += 86;
            Row(yy, T("Отключение всех оверлеев (Discord, Steam, NVIDIA, Xbox)", "Вимкнення всіх оверлеїв (Discord, Steam, NVIDIA, Xbox)", "Disable All Overlays (Discord, Steam, NVIDIA, Xbox)"), T("Отключает оверлеи поверх игр — вызывают статтеры и жрут FPS.", "Вимикає оверлеї поверх ігор — викликають статтери та їдять FPS.", "Disables in-game overlays — cause stutters and FPS drops."), Risk.Experimental,
                () => { Cmd("taskkill /f /im Discord.exe"); PatchDiscord("ENABLE_OVERLAY", false); Reg(Registry.CurrentUser, @"Software\Valve\Steam", "EnableGameOverlay", 0, RegistryValueKind.DWord); Reg(Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\GameDVR", "AppCaptureEnabled", 0, RegistryValueKind.DWord); Reg(Registry.CurrentUser, @"Software\Microsoft\GameBar", "UseNexusForGameBarEnabled", 0, RegistryValueKind.DWord); Reg(Registry.CurrentUser, @"Software\NVIDIA Corporation\Global\ShadowPlay\NVSPCAPS", "ShareEnabled", 0, RegistryValueKind.DWord); Ok(T("Оверлеи отключены!", "Оверлеї вимкнено!", "Overlays disabled!")); },
                () => { PatchDiscord("ENABLE_OVERLAY", true); Reg(Registry.CurrentUser, @"Software\Valve\Steam", "EnableGameOverlay", 1, RegistryValueKind.DWord); Reg(Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\GameDVR", "AppCaptureEnabled", 1, RegistryValueKind.DWord); Reg(Registry.CurrentUser, @"Software\Microsoft\GameBar", "UseNexusForGameBarEnabled", 1, RegistryValueKind.DWord); Reg(Registry.CurrentUser, @"Software\NVIDIA Corporation\Global\ShadowPlay\NVSPCAPS", "ShareEnabled", 1, RegistryValueKind.DWord); Ok(T("Оверлеи возвращены!", "Оверлеї повернуто!", "Overlays restored!")); });
            yy += 86;
            Row(yy, T("Отключение аппаратного ускорения (Discord, Браузеры, Steam)", "Вимкнення апаратного прискорення (Discord, Браузери, Steam)", "Disable Hardware Acceleration"), T("Освобождает видеокарту от отрисовки Chrome, Edge, Discord и Steam в фоне.", "Звільняє відеокарту від рендеру Chrome, Edge, Discord та Steam у фоні.", "Frees GPU from rendering Chrome, Edge, Discord & Steam in background."), Risk.Experimental,
                () => { Cmd("taskkill /f /im Discord.exe"); PatchDiscord("enableHardwareAcceleration", false); Reg(Registry.LocalMachine, @"SOFTWARE\Policies\Google\Chrome", "HardwareAccelerationModeEnabled", 0, RegistryValueKind.DWord); Reg(Registry.LocalMachine, @"SOFTWARE\Policies\Microsoft\Edge", "HardwareAccelerationModeEnabled", 0, RegistryValueKind.DWord); Reg(Registry.LocalMachine, @"SOFTWARE\Policies\YandexBrowser", "HardwareAccelerationModeEnabled", 0, RegistryValueKind.DWord); Reg(Registry.CurrentUser, @"Software\Valve\Steam", "GPUWebRender", 0, RegistryValueKind.DWord); Ok(T("Аппаратное ускорение отключено!", "Апаратне прискорення вимкнено!", "Hardware acceleration disabled!")); },
                () => { PatchDiscord("enableHardwareAcceleration", true); try { Registry.LocalMachine.DeleteSubKeyTree(@"SOFTWARE\Policies\Google\Chrome", false); Registry.LocalMachine.DeleteSubKeyTree(@"SOFTWARE\Policies\Microsoft\Edge", false); Registry.LocalMachine.DeleteSubKeyTree(@"SOFTWARE\Policies\YandexBrowser", false); } catch { } Reg(Registry.CurrentUser, @"Software\Valve\Steam", "GPUWebRender", 1, RegistryValueKind.DWord); Ok(T("Аппаратное ускорение возвращено.", "Апаратне прискорення повернуто.", "Hardware acceleration restored.")); });
            yy += 86;
            SingleRow(yy, T("Очистка кэша шейдеров видеокарты", "Очищення кешу шейдерів відеокарти", "Clean GPU Shader Cache"), T("Удаляет устаревший кэш AMD, NVIDIA и DirectX.", "Видаляє застарілий кеш AMD, NVIDIA та DirectX.", "Deletes old AMD, NVIDIA and DirectX shader cache."), T("Удалить", "Видалити", "Delete"), Risk.Safe,
                () => { CleanGpu(); Ok(T("Кэш шейдеров удален!", "Кеш шейдерів видалено!", "GPU Shader Cache deleted!")); });
            yy += 86;
            Row(yy, T("Отключение SysMain и Windows Search (SSD)", "Вимкнення SysMain та Windows Search (SSD)", "Disable SysMain & Windows Search (SSD)"), T("Останавливает фоновые службы, которые нагружают диск и память. Для SSD.", "Зупиняє фонові служби, які навантажують диск та пам'ять. Для SSD.", "Stops background services that load disk and memory. For SSDs."), Risk.Safe,
                () =>
                {
                    Cmd("sc stop SysMain & sc config SysMain start= disabled");
                    Cmd("sc stop WSearch & sc config WSearch start= disabled");
                    Ok(T("SysMain и Windows Search отключены!", "SysMain та Windows Search вимкнено!", "SysMain & Windows Search disabled!"));
                },
                () =>
                {
                    Cmd("sc config SysMain start= auto & sc start SysMain");
                    Cmd("sc config WSearch start= delayed-auto & sc start WSearch");
                    Ok(T("SysMain и Windows Search возвращены.", "SysMain та Windows Search повернуто.", "SysMain & Windows Search restored."));
                });
            yy += 86;
            Row(yy, T("Настройка MMCSS для игр (Game Tasks Priority)", "Налаштування MMCSS для ігор (Game Tasks Priority)", "MMCSS Game Tasks Priority"), T("Устанавливает высокий приоритет GPU и CPU для игровых задач.", "Встановлює високий пріоритет GPU та CPU для ігрових задач.", "Sets high GPU and CPU priority for game tasks."), Risk.Experimental,
                () =>
                {
                    Reg(Registry.LocalMachine, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile\Tasks\Games", "GPU Priority", 8, RegistryValueKind.DWord);
                    Reg(Registry.LocalMachine, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile\Tasks\Games", "Priority", 6, RegistryValueKind.DWord);
                    Reg(Registry.LocalMachine, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile\Tasks\Games", "Scheduling Category", "High", RegistryValueKind.String);
                    Ok(T("MMCSS настроен! Требуется перезагрузка.", "MMCSS налаштовано! Потрібне перезавантаження.", "MMCSS configured! Reboot required."));
                },
                () =>
                {
                    Reg(Registry.LocalMachine, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile\Tasks\Games", "GPU Priority", 8, RegistryValueKind.DWord);
                    Reg(Registry.LocalMachine, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile\Tasks\Games", "Priority", 2, RegistryValueKind.DWord);
                    Reg(Registry.LocalMachine, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile\Tasks\Games", "Scheduling Category", "Medium", RegistryValueKind.String);
                    Ok(T("MMCSS возвращен.", "MMCSS повернуто.", "MMCSS reverted."));
                });
            yy += 86;
            Row(yy, T("Отключение сжатия памяти (DisablePagingExecutive)", "Вимкнення стиснення пам'яті (DisablePagingExecutive)", "Disable Paging Executive"), T("Держит ядро системы в оперативной памяти, снижая микрофризы.", "Тримає ядро системи в оперативній пам'яті, знижуючи мікрофризи.", "Keeps Windows kernel in RAM to reduce micro-stutters."), Risk.Safe,
                () => { Reg(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Control\Session Manager\Memory Management", "DisablePagingExecutive", 1, RegistryValueKind.DWord); Ok(T("DisablePagingExecutive включен! Перезагрузите ПК.", "DisablePagingExecutive увімкнено! Перезавантажте ПК.", "DisablePagingExecutive enabled! Reboot PC.")); },
                () => { Reg(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Control\Session Manager\Memory Management", "DisablePagingExecutive", 0, RegistryValueKind.DWord); Ok(T("DisablePagingExecutive возвращен.", "DisablePagingExecutive повернуто.", "DisablePagingExecutive reverted.")); });
            yy += 86;
            Row(yy, T("Отключение Cortana", "Вимкнення Cortana", "Disable Cortana"), T("Останавливает фоновый процесс голосового помощника.", "Зупиняє фоновий процес голосового помічника.", "Stops the voice assistant background process."), Risk.Safe,
                () => { Reg(Registry.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\Windows Search", "AllowCortana", 0, RegistryValueKind.DWord); Ok(T("Cortana отключена!", "Cortana вимкнено!", "Cortana disabled!")); },
                () => { RegDel(Registry.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\Windows Search", "AllowCortana"); Ok(T("Cortana возвращена.", "Cortana повернуто.", "Cortana reverted.")); });
            yy += 86;
            SingleRow(yy, T("Очистка кэша Prefetch", "Очищення кешу Prefetch", "Clean Prefetch Cache"), T("Удаляет старые файлы предзагрузки Windows.", "Видаляє старі файли передзавантаження Windows.", "Deletes old Windows prefetch files."), T("Очистить", "Очистити", "Clean"), Risk.Safe,
                () => { Cmd("del /f /q C:\\Windows\\Prefetch\\*.*"); Ok(T("Кэш Prefetch очищен!", "Кеш Prefetch очищено!", "Prefetch cache cleaned!")); });
            yy += 86;
            Row(yy, T("Отключение HPET и Dynamic Tick", "Вимкнення HPET та Dynamic Tick", "Disable HPET & Dynamic Tick"), T("Отключает High Precision Event Timer и динамический тик. Может снизить микрофризы.", "Вимикає High Precision Event Timer та динамічний тік. Може знизити мікрофризи.", "Disables High Precision Event Timer and dynamic tick. May reduce stutter."), Risk.Experimental,
                () => { Cmd("bcdedit /deletevalue useplatformclock & bcdedit /set disabledynamictick yes"); Ok(T("HPET и Dynamic Tick отключены! Перезагрузите ПК.", "HPET та Dynamic Tick вимкнено! Перезавантажте ПК.", "HPET & Dynamic Tick disabled! Reboot PC.")); },
                () => { Cmd("bcdedit /deletevalue disabledynamictick & bcdedit /deletevalue useplatformclock"); Ok(T("Настройки таймера возвращены.", "Налаштування таймера повернуто.", "Timer settings reverted.")); });

            yy += 86;
            Row(yy, T("Схема питания Max Performance", "Схема живлення Max Performance", "Max Performance Power Plan"), T("Включает максимальную схему питания Windows — CPU не сбрасывает частоты.", "Вмикає максимальну схему живлення Windows — CPU не скидає частоти.", "Enables Windows Maximum Performance power plan."), Risk.Safe,
                () => { RunWithBusy(T("Включение Max Performance...", "Увімкнення Max Performance...", "Enabling Max Performance..."), () =>
                {
                    Cmd("powercfg -duplicatescheme e9a42b02-d5df-448d-aa00-03f14749eb61 & powercfg -setactive e9a42b02-d5df-448d-aa00-03f14749eb61");
                    Ok(T("Схема питания Max Performance включена!", "Схема живлення Max Performance увімкнена!", "Max Performance power plan enabled!"));
                }); },
                () => { RunWithBusy(T("Откат схемы питания...", "Відкат схеми живлення...", "Reverting power plan..."), () =>
                {
                    Cmd("powercfg -setactive SCHEME_BALANCED");
                    Ok(T("Схема питания возвращена на Balanced.", "Схема живлення повернута на Balanced.", "Power plan set to Balanced."));
                }); });

            yy += 86;
            SingleRow(yy, T("Очистка временных файлов Windows", "Очищення тимчасових файлів Windows", "Clean Windows Temp Files"), T("Удаляет содержимое %TEMP% и C:\\Windows\\Temp.", "Видаляє вміст %TEMP% та C:\\Windows\\Temp.", "Deletes contents of %TEMP% and C:\\Windows\\Temp."), T("Очистить", "Очистити", "Clean"), Risk.Safe,
                () => { RunWithBusy(T("Очистка Temp...", "Очищення Temp...", "Cleaning Temp..."), () =>
                {
                    Cmd("del /f /q %temp%\\*.* & del /f /q C:\\Windows\\Temp\\*.*");
                    Ok(T("Temp очищен!", "Temp очищено!", "Temp cleaned!"));
                }); });

            yy += 86;
            SingleRow(yy, T("Сброс кэша DNS", "Скидання кешу DNS", "Flush DNS Cache"), T("Выполняет ipconfig /flushdns — очищает локальный DNS-кэш.", "Виконує ipconfig /flushdns — очищає локальний DNS-кеш.", "Runs ipconfig /flushdns — clears local DNS cache."), T("Сбросить", "Скинути", "Flush"), Risk.Safe,
                () => { RunWithBusy(T("Сброс DNS...", "Скидання DNS...", "Flushing DNS..."), () =>
                {
                    Cmd("ipconfig /flushdns");
                    Ok(T("DNS кэш сброшен!", "DNS кеш скинуто!", "DNS cache flushed!"));
                }); });

            yy += 86;
            Row(yy, T("Live RAM Clean (убить браузеры и сжать память)", "Live RAM Clean (вбити браузери та стиснути пам'ять)", "Live RAM Clean (kill browsers & compress memory)"), T("Закрывает Chrome/Edge/Opera/Yandex/Epic/OneDrive/Overwolf и сжимает память (EmptyWorkingSet).", "Закриває Chrome/Edge/Opera/Yandex/Epic/OneDrive/Overwolf та стискає пам'ять (EmptyWorkingSet).", "Closes Chrome/Edge/Opera/Yandex/Epic/OneDrive/Overwolf and compresses memory (EmptyWorkingSet)."), Risk.Dangerous,
                () => { RunWithBusy(T("Очистка ОЗУ...", "Очищення ОЗП...", "Cleaning RAM..."), () =>
                {
                    string[] hogs = new string[] { "chrome", "msedge", "opera", "yandex", "EpicGamesLauncher", "OneDrive", "Overwolf", "RiotClientServices" };
                    foreach (string h in hogs)
                        foreach (Process p in Process.GetProcessesByName(h))
                            using (p) { try { p.Kill(); } catch { } }
                    int cleaned = 0;
                    foreach (Process p in Process.GetProcesses())
                        using (p) { try { EmptyWorkingSet(p.Handle); cleaned++; } catch { } }
                    string[] games = new string[] { "cs2", "RobloxPlayerBeta" };
                    foreach (string g in games)
                        foreach (Process p in Process.GetProcessesByName(g))
                            using (p) { try { p.PriorityClass = ProcessPriorityClass.High; } catch { } }
                    Ok(T("ОЗУ очищена (" + cleaned + " процессов), фон закрыт, играм выдан High приоритет!", "ОЗП очищено (" + cleaned + " процесів), фон закрито, іграм надано High пріоритет!", "RAM cleaned (" + cleaned + " processes), background hogs closed, High priority applied!"));
                }); },
                () => { Ok(T("Live RAM Clean не имеет отката.", "Live RAM Clean не має відкату.", "Live RAM Clean has no revert.")); });

            content.Controls.Add(new Panel { Location = new Point(28, yy + 86), Size = new Size(10, 20), BackColor = bgMain });
        }

        // ================= НОВЫЕ ТВИКИ v2.2 =================

        void Cs2ExtraTweaks()
        {
            Row(322,
                T("HAGS (Hardware-Accelerated GPU Scheduling)",
                  "HAGS (Hardware-Accelerated GPU Scheduling)",
                  "HAGS (Hardware-Accelerated GPU Scheduling)"),
                T("Планирование GPU на уровне железа. На части систем снижает задержку ввода (нужен ребут).",
                  "Планування GPU на рівні заліза. На частині систем знижує затримку вводу (потрібен ребут).",
                  "Hardware GPU scheduling. May lower input latency on some systems (reboot required)."),
                Risk.Experimental,
                () =>
                {
                    Reg(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Control\GraphicsDrivers", "HwSchMode", 2, RegistryValueKind.DWord);
                    Ok(T("HAGS включён! Перезагрузите ПК.", "HAGS увімкнено! Перезавантажте ПК.", "HAGS enabled! Reboot PC."));
                },
                () =>
                {
                    Reg(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Control\GraphicsDrivers", "HwSchMode", 1, RegistryValueKind.DWord);
                    Ok(T("HAGS выключен.", "HAGS вимкнено.", "HAGS disabled."));
                });

            SingleRow(408,
                T("Скопировать идеальные параметры запуска CS2",
                  "Скопіювати ідеальні параметри запуску CS2",
                  "Copy Ideal CS2 Launch Options"),
                T("Копирует в буфер: -high -novid -nojoy -fullscreen -refresh 240 +fps_max 0 +exec autoexec.cfg",
                  "Копіює в буфер: -high -novid -nojoy -fullscreen -refresh 240 +fps_max 0 +exec autoexec.cfg",
                  "Copies: -high -novid -nojoy -fullscreen -refresh 240 +fps_max 0 +exec autoexec.cfg"),
                T("Копировать", "Копіювати", "Copy"),
                Risk.Safe,
                () =>
                {
                    try
                    {
                        int hz = 240;
                        try { hz = Screen.PrimaryScreen.Bounds.Width >= 1920 ? 240 : 144; } catch { }
                        Clipboard.SetText("-high -novid -nojoy -fullscreen -refresh " + hz + " +fps_max 0 +exec autoexec.cfg");
                        Ok(T("Параметры запуска CS2 скопированы!", "Параметри запуску CS2 скопійовані!", "CS2 launch options copied!"));
                    }
                    catch { Ok("Не удалось скопировать."); }
                });

            Row(494,
                T("Расширенный autoexec.cfg (Low-Latency + бэкап)",
                  "Розширений autoexec.cfg (Low-Latency + бекап)",
                  "Extended autoexec.cfg (Low-Latency + backup)"),
                T("Добавляет fps_max_ui 0, engine_no_focus_sleep 0, snd_mixahead 0.05, r_dynamic 0. Старый файл сохраняется на Рабочий стол.",
                  "Додає fps_max_ui 0, engine_no_focus_sleep 0, snd_mixahead 0.05, r_dynamic 0. Старий файл зберігається на Робочий стіл.",
                  "Adds fps_max_ui 0, engine_no_focus_sleep 0, snd_mixahead 0.05, r_dynamic 0. Old file backed up to Desktop."),
                Risk.Safe,
                () => { RunWithBusy(T("Запись autoexec.cfg...", "Запис autoexec.cfg...", "Writing autoexec.cfg..."), () => CreateCs2AutoexecSafe()); },
                () => { Ok(T("Откат: верни autoexec_UB_backup.cfg с Рабочего стола.", "Відкат: поверни autoexec_UB_backup.cfg з Робочого столу.", "Revert: restore autoexec_UB_backup.cfg from Desktop.")); });

            SingleRow(580,
                T("Точечно отключить FSO для cs2.exe (AppCompatFlags)",
                  "Точково вимкнути FSO для cs2.exe (AppCompatFlags)",
                  "Per-app FSO disable for cs2.exe (AppCompatFlags)"),
                T("Ставит ~ DISABLEDXMAXIMIZEDWINDOWEDMODE только для cs2.exe, не трогая остальные игры.",
                  "Ставить ~ DISABLEDXMAXIMIZEDWINDOWEDMODE лише для cs2.exe, не чіпаючи інші ігри.",
                  "Sets ~ DISABLEDXMAXIMIZEDWINDOWEDMODE only for cs2.exe."),
                T("Отключить", "Вимкнути", "Disable"),
                Risk.Experimental,
                () =>
                {
                    RunWithBusy(T("FSO CS2...", "FSO CS2...", "FSO CS2..."), () =>
                    {
                        object regStm = Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam", "SteamPath", @"C:\Program Files (x86)\Steam");
                        string stm = (regStm != null ? regStm.ToString() : @"C:\Program Files (x86)\Steam").Replace('/', '\\');
                        string exe = Path.Combine(stm, @"steamapps\common\Counter-Strike Global Offensive\game\bin\win64\cs2.exe");
                        Reg(Registry.CurrentUser, @"Software\Microsoft\Windows NT\CurrentVersion\AppCompatFlags\Layers", exe, "~ DISABLEDXMAXIMIZEDWINDOWEDMODE", RegistryValueKind.String);
                        Ok(T("FSO для cs2.exe отключён точечно!", "FSO для cs2.exe вимкнено точково!", "Per-app FSO for cs2.exe disabled!"));
                    });
                });

            content.Controls.Add(new Panel { Location = new Point(28, 666), Size = new Size(10, 20), BackColor = bgMain });
        }

        void CreateCs2AutoexecSafe()
        {
            try
            {
                object regStm = Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam", "SteamPath", @"C:\Program Files (x86)\Steam");
                string stm = (regStm != null ? regStm.ToString() : @"C:\Program Files (x86)\Steam").Replace('/', '\\');
                string cfgDir = Path.Combine(stm, @"steamapps\common\Counter-Strike Global Offensive\game\csgo\cfg");
                Directory.CreateDirectory(cfgDir);
                string target = Path.Combine(cfgDir, "autoexec.cfg");
                if (File.Exists(target))
                {
                    try { File.Copy(target, Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), "autoexec_UB_backup.cfg"), true); } catch { }
                }

                StringBuilder sb = new StringBuilder();
                sb.AppendLine("// UltraBooster autoexec.cfg (Low-Latency)");
                sb.AppendLine("fps_max 0");
                sb.AppendLine("fps_max_ui 0");
                sb.AppendLine("engine_no_focus_sleep 0");
                sb.AppendLine("rate 786432");
                sb.AppendLine("cl_interp_ratio 2");
                sb.AppendLine("snd_mixahead 0.05");
                sb.AppendLine("r_dynamic 0");
                sb.AppendLine("r_drawtracers_firstperson 0");
                sb.AppendLine("func_break_max_pieces 0");
                sb.AppendLine("cl_detail_avoid_radius 0");
                sb.AppendLine("cl_detail_max_sway 0");
                sb.AppendLine("cl_crosshair_recoil 0");

                File.WriteAllText(target, sb.ToString());
                Ok(T("Расширенный autoexec.cfg создан! Бэкап на Рабочем столе.", "Розширений autoexec.cfg створено! Бекап на Робочому столі.", "Extended autoexec.cfg created! Backup on Desktop."));
            }
            catch (Exception ex) { Ok("Ошибка autoexec: " + ex.Message); }
        }

        void RobloxExtraTweaks()
        {
            Row(622,
                T("Приоритет High + High Performance GPU для Roblox",
                  "Пріоритет High + High Performance GPU для Roblox",
                  "High Priority + High Performance GPU for Roblox"),
                T("Ставит RobloxPlayerBeta.exe высокий приоритет CPU и дискретную видеокарту.",
                  "Ставить RobloxPlayerBeta.exe високий пріоритет CPU та дискретну відеокарту.",
                  "Sets RobloxPlayerBeta.exe to High CPU priority and High Performance GPU."),
                Risk.Safe,
                () =>
                {
                    Reg(Registry.LocalMachine, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Image File Execution Options\RobloxPlayerBeta.exe\PerfOptions", "CpuPriorityClass", 3, RegistryValueKind.DWord);
                    string vd = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Roblox\Versions");
                    if (Directory.Exists(vd))
                    {
                        foreach (var d in Directory.GetDirectories(vd))
                        {
                            string exe = Path.Combine(d, "RobloxPlayerBeta.exe");
                            if (File.Exists(exe))
                                Reg(Registry.CurrentUser, @"Software\Microsoft\DirectX\UserGpuPreferences", exe, "GpuPreference=2;", RegistryValueKind.String);
                        }
                    }
                    Ok(T("Roblox: High priority + High Performance GPU применены!", "Roblox: High priority + High Performance GPU застосовано!", "Roblox: High priority + High Performance GPU applied!"));
                },
                () =>
                {
                    try { Registry.LocalMachine.DeleteSubKeyTree(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Image File Execution Options\RobloxPlayerBeta.exe", false); } catch { }
                    try
                    {
                        using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\DirectX\UserGpuPreferences", true))
                        {
                            if (k != null)
                            {
                                foreach (var n in k.GetValueNames())
                                    if (n.EndsWith("RobloxPlayerBeta.exe", StringComparison.OrdinalIgnoreCase))
                                        k.DeleteValue(n, false);
                            }
                        }
                    }
                    catch { }
                    Ok(T("Приоритет и GPU для Roblox сброшены.", "Пріоритет та GPU для Roblox скинуто.", "Roblox priority & GPU reverted."));
                });

            SingleRow(708,
                T("Очистить старые версии Roblox и логи",
                  "Очистити старі версії Roblox та логи",
                  "Clean Old Roblox Versions & Logs"),
                T("Удаляет старые папки Versions (кроме активной) и логи — меньше фризов и лишнего места.",
                  "Видаляє старі папки Versions (крім активної) та логи — менше фризів і зайвого місця.",
                  "Deletes old Versions folders (keeps active) and logs — fewer stutters and free space."),
                T("Очистить", "Очистити", "Clean"),
                Risk.Safe,
                () =>
                {
                    RunWithBusy(T("Очистка Roblox...", "Очищення Roblox...", "Cleaning Roblox..."), () =>
                    {
                        string root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Roblox");
                        string vd = Path.Combine(root, "Versions");
                        if (Directory.Exists(vd))
                        {
                            string latest = null;
                            DateTime latestTime = DateTime.MinValue;
                            foreach (var d in Directory.GetDirectories(vd))
                            {
                                if (File.Exists(Path.Combine(d, "RobloxPlayerBeta.exe")))
                                {
                                    var t = Directory.GetLastWriteTime(d);
                                    if (t > latestTime) { latestTime = t; latest = d; }
                                }
                            }
                            foreach (var d in Directory.GetDirectories(vd))
                                if (d != latest)
                                    try { Directory.Delete(d, true); } catch { }
                        }
                        string logs = Path.Combine(root, "logs");
                        if (Directory.Exists(logs))
                            foreach (var f in Directory.GetFiles(logs))
                                try { File.Delete(f); } catch { }
                        Ok(T("Старые версии Roblox и логи очищены!", "Старі версії Roblox та логи очищено!", "Old Roblox versions & logs cleaned!"));
                    });
                });

            SingleRow(794,
                T("Умное слияние FastFlags (без затирания No Grass / Shadows)",
                  "Розумне злиття FastFlags (без затирання No Grass / Shadows)",
                  "Smart FastFlags Merge (keeps No Grass / Shadows)"),
                T("Добавляет DFIntConnectionMTUSize=1400 и базовые флаги, сохраняя уже включённые тобой флаги в JSON.",
                  "Додає DFIntConnectionMTUSize=1400 та базові прапорці, зберігаючи вже увімкнені тобою прапорці в JSON.",
                  "Adds DFIntConnectionMTUSize=1400 & base flags while keeping your existing JSON flags."),
                T("Применить", "Застосувати", "Apply"),
                Risk.Experimental,
                () =>
                {
                    RunWithBusy(T("FastFlags merge...", "FastFlags merge...", "FastFlags merge..."), () => ApplyRobloxFastFlagsSafe());
                });

            content.Controls.Add(new Panel { Location = new Point(28, 880), Size = new Size(10, 20), BackColor = bgMain });
        }

        void ApplyRobloxFastFlagsSafe()
        {
            try
            {
                Cmd("taskkill /f /im RobloxPlayerBeta.exe");
                string robloxRoot = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Roblox", "Versions");
                if (!Directory.Exists(robloxRoot)) { Ok(T("Roblox не найден.", "Roblox не знайдено.", "Roblox not found.")); return; }

                var flags = new Dictionary<string, string>
                {
                    { "DFIntTaskSchedulerTargetFps", "9999" },
                    { "FFlagDebugGraphicsPreferD3D11", "\"True\"" },
                    { "FIntRuntimeMaxNumOfThreads", "2400" },
                    { "DFIntMaxFrameBufferSize", "4" },
                    { "DFIntConnectionMTUSize", "1400" },
                    { "FFlagDebugDisableTelemetryEphemeralCounter", "\"True\"" },
                    { "FFlagDebugDisableTelemetryEphemeralStat", "\"True\"" },
                    { "FFlagDebugDisableTelemetryEventIngest", "\"True\"" },
                    { "FFlagDebugDisableTelemetryPoint", "\"True\"" },
                    { "FFlagDebugDisableTelemetryV2Counter", "\"True\"" },
                    { "FFlagDebugDisableTelemetryV2Event", "\"True\"" },
                    { "FFlagDebugDisableTelemetryV2Stat", "\"True\"" },
                    { "FFlagHandleAltEnterFullscreenManually", "\"False\"" },
                    { "FFlagDebugDisplayFPS", "\"True\"" }
                };

                foreach (var d in Directory.GetDirectories(robloxRoot))
                {
                    if (!File.Exists(Path.Combine(d, "RobloxPlayerBeta.exe"))) continue;
                    string csDir = Path.Combine(d, "ClientSettings");
                    Directory.CreateDirectory(csDir);
                    string jsonPath = Path.Combine(csDir, "ClientAppSettings.json");

                    if (File.Exists(jsonPath))
                    {
                        try { File.Copy(jsonPath, jsonPath + ".ub_bak", true); } catch { }
                    }

                    string json = File.Exists(jsonPath) ? File.ReadAllText(jsonPath) : "{}";

                    foreach (var kv in flags)
                    {
                        string pattern = "\"" + Regex.Escape(kv.Key) + "\"\\s*:\\s*(\"[^\"]*\"|true|false|-?\\d+)";
                        if (Regex.IsMatch(json, pattern))
                            json = Regex.Replace(json, pattern, "\"" + kv.Key + "\": " + kv.Value);
                        else
                        {
                            json = json.Trim();
                            if (json.EndsWith("}")) json = json.Substring(0, json.Length - 1).Trim();
                            if (json.Length > 2 && !json.EndsWith(",")) json += ",";
                            json += "\n  \"" + kv.Key + "\": " + kv.Value + "\n}";
                        }
                    }
                    File.WriteAllText(jsonPath, json);
                }
                Ok(T("FastFlags объединены (старые флаги сохранены)!", "FastFlags об'єднані (старі прапорці збережені)!", "FastFlags merged (existing flags kept)!"));
            }
            catch (Exception ex) { Ok("Ошибка FastFlags: " + ex.Message); }
        }

        void InputLagExtraTweaks()
        {
            Row(148,
                T("Отключить ускорение мыши (Enhance Pointer Precision)",
                  "Вимкнути прискорення миші (Enhance Pointer Precision)",
                  "Disable Enhance Pointer Precision"),
                T("Убирает акселерацию курсора и пороги мыши — чистое 1:1 движение.",
                  "Прибирає акселерацію курсора та пороги миші — чисте 1:1 рух.",
                  "Removes mouse acceleration & thresholds — raw 1:1 movement."),
                Risk.Safe,
                () =>
                {
                    Reg(Registry.CurrentUser, @"Control Panel\Mouse", "MouseSpeed", "0", RegistryValueKind.String);
                    Reg(Registry.CurrentUser, @"Control Panel\Mouse", "MouseThreshold1", "0", RegistryValueKind.String);
                    Reg(Registry.CurrentUser, @"Control Panel\Mouse", "MouseThreshold2", "0", RegistryValueKind.String);
                    Ok(T("Ускорение мыши отключено!", "Прискорення миші вимкнено!", "Mouse acceleration disabled!"));
                },
                () =>
                {
                    Reg(Registry.CurrentUser, @"Control Panel\Mouse", "MouseSpeed", "1", RegistryValueKind.String);
                    Reg(Registry.CurrentUser, @"Control Panel\Mouse", "MouseThreshold1", "6", RegistryValueKind.String);
                    Reg(Registry.CurrentUser, @"Control Panel\Mouse", "MouseThreshold2", "10", RegistryValueKind.String);
                    Ok(T("Ускорение мыши возвращено.", "Прискорення миші повернуто.", "Mouse acceleration restored."));
                });

            Row(234,
                T("Таймер разрешения 0.5 мс (NtSetTimerResolution)",
                  "Таймер роздільності 0.5 мс (NtSetTimerResolution)",
                  "0.5 ms Timer Resolution (NtSetTimerResolution)"),
                T("Снижает системный таймер с 15.6 мс до 0.5 мс, пока UltraBooster запущен.",
                  "Знижує системний таймер з 15.6 мс до 0.5 мс, поки UltraBooster запущено.",
                  "Lowers system timer from 15.6 ms to 0.5 ms while UltraBooster is running."),
                Risk.Safe,
                () =>
                {
                    uint cur;
                    int res = NtSetTimerResolution(5000, true, out cur);
                    Ok(T("Таймер 0.5 мс включён (res=" + res + ").", "Таймер 0.5 мс увімкнено (res=" + res + ").", "Timer 0.5 ms enabled (res=" + res + ")."));
                },
                () =>
                {
                    uint cur;
                    NtSetTimerResolution(5000, false, out cur);
                    Ok(T("Таймер разрешения возвращён.", "Таймер роздільності повернуто.", "Timer resolution released."));
                });

            Row(320,
                T("Отключить USB Selective Suspend (питание USB)",
                  "Вимкнути USB Selective Suspend (живлення USB)",
                  "Disable USB Selective Suspend"),
                T("Запрещает Windows усыплять USB-порты и HID-устройства — меньше задержек ввода.",
                  "Забороняє Windows засинати USB-портам та HID-пристроям — менше затримок вводу.",
                  "Stops Windows from suspending USB ports & HID devices — lower input delay."),
                Risk.Experimental,
                () =>
                {
                    Cmd("powercfg /setacvalueindex SCHEME_CURRENT 2a737441-1930-4402-8d77-b2bebba308a3 48e6b7a6-50f5-4782-a5d4-53bb8f07e226 0");
                    Cmd("powercfg /setactive SCHEME_CURRENT");
                    Ok(T("USB Selective Suspend отключён!", "USB Selective Suspend вимкнено!", "USB Selective Suspend disabled!"));
                },
                () =>
                {
                    Cmd("powercfg /setacvalueindex SCHEME_CURRENT 2a737441-1930-4402-8d77-b2bebba308a3 48e6b7a6-50f5-4782-a5d4-53bb8f07e226 1");
                    Cmd("powercfg /setactive SCHEME_CURRENT");
                    Ok(T("USB Selective Suspend возвращён.", "USB Selective Suspend повернуто.", "USB Selective Suspend restored."));
                });

            Row(406,
                T("Отключить анимации и эффекты Windows",
                  "Вимкнути анімації та ефекти Windows",
                  "Disable Windows Animations & Effects"),
                T("Отключает анимацию окон и визуальные эффекты — интерфейс и игры отзываются быстрее.",
                  "Вимикає анімацію вікон та візуальні ефекти — інтерфейс та ігри відгукуються швидше.",
                  "Turns off window animations and visual effects — snappier UI and games."),
                Risk.Safe,
                () =>
                {
                    Reg(Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Explorer\VisualEffects", "VisualFXSetting", 2, RegistryValueKind.DWord);
                    Reg(Registry.CurrentUser, @"Control Panel\Desktop\WindowMetrics", "MinAnimate", "0", RegistryValueKind.String);
                    Ok(T("Анимации Windows отключены!", "Анімації Windows вимкнено!", "Windows animations disabled!"));
                },
                () =>
                {
                    Reg(Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Explorer\VisualEffects", "VisualFXSetting", 0, RegistryValueKind.DWord);
                    Reg(Registry.CurrentUser, @"Control Panel\Desktop\WindowMetrics", "MinAnimate", "1", RegistryValueKind.String);
                    Ok(T("Анимации Windows возвращены.", "Анімації Windows повернуто.", "Windows animations restored."));
                });

            content.Controls.Add(new Panel { Location = new Point(28, 492), Size = new Size(10, 20), BackColor = bgMain });
        }
    }
}