// Aussehen: links der eine Knopf, auf den es ankommt, rechts Versionsnummer und Neuigkeiten. Farben und Logo wie auf der Webseite.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;

static class Stil
{
    // dieselben Farben wie auf bringbackgaming.com
    public static readonly Color NACHT = Color.FromArgb(11, 16, 20), FLAECHE = Color.FromArgb(16, 24, 30), HOVER = Color.FromArgb(23, 34, 42), LINIE = Color.FromArgb(33, 46, 55), TINTE = Color.FromArgb(237, 242, 244), GRAU = Color.FromArgb(149, 165, 176),
        LICHT = Color.FromArgb(255, 181, 46), HELLER = Color.FromArgb(255, 200, 98), TIEFER = Color.FromArgb(224, 150, 24), GRUEN = Color.FromArgb(79, 211, 137), ROT = Color.FromArgb(240, 100, 107), DISCORD = Color.FromArgb(88, 101, 242);
    public const int BREIT = 900, HOCH = 560;
    static readonly float dpi = Dpi(), zoom = Zoom(), punkte = dpi * zoom;
    static float Dpi() { using (var g = Graphics.FromHwnd(IntPtr.Zero)) return g.DpiX / 96f; }
    static float Zoom()      // 1, ausser das Fenster passt so nicht auf den Bildschirm
    {
        var z = 1f; var platz = Screen.PrimaryScreen.WorkingArea;
#if TEST
        var t = Environment.GetEnvironmentVariable("FIFA12_ZOOM"); if (t != null) z = int.Parse(t) / 100f;
#endif
        return Math.Min(z, Math.Min(platz.Width / (BREIT * dpi), platz.Height / (HOCH * dpi)));
    }
    public static int S(float n) { return (int)Math.Round(n * punkte); }      // Mass bei 100 % in Bildpunkte dieses Bildschirms
    static Font Schrift(string name, string sonst, float gross) { var f = new Font(name, gross * zoom); if (f.Name == name) return f; f.Dispose(); return new Font(sonst, gross * zoom); }
    public static Font Text(float gross) { return Schrift("Segoe UI", "Tahoma", gross); }
    public static Font Fett(float gross) { return Schrift("Segoe UI Semibold", "Segoe UI", gross); }
    public static Font Titel(float gross) { return Schrift("Bahnschrift SemiBold SemiConden", "Segoe UI Semibold", gross); }
    public static GraphicsPath Rund(RectangleF r, float ecke)
    {
        var p = new GraphicsPath(); var d = ecke * 2; p.AddArc(r.X, r.Y, d, d, 180, 90); p.AddArc(r.Right - d, r.Y, d, d, 270, 90); p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); p.AddArc(r.X, r.Bottom - d, d, d, 90, 90); p.CloseFigure(); return p;
    }
    public static void Kasten(Graphics g, RectangleF r, float ecke, Color innen, Color rand, float dick)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias; r.Inflate(-dick / 2 - .5f, -dick / 2 - .5f);
        using (var p = Rund(r, ecke)) { using (var b = new SolidBrush(innen)) g.FillPath(b, p); if (dick > 0) using (var s = new Pen(rand, dick)) g.DrawPath(s, p); }
    }
    public const string BBG = "M136 96H286C358 96 402 131 402 184C402 217 385 242 355 253C394 265 418 295 418 333C418 386 372 416 296 416H136Q122 416 122 402V110Q122 96 136 96ZM208 153Q208 141 219 147L305 184.0Q315 190.0 305 196.0L219 233Q208 239 208 227ZM208 281Q208 269 219 275L319 315.0Q329 321.0 319 327.0L219 367Q208 373 208 361Z", DC = "M20.3 4.4A19.8 19.8 0 0 0 15.4 2.9l-.6 1.2a18.3 18.3 0 0 0-5.6 0l-.6-1.2a19.7 19.7 0 0 0-4.9 1.5C.6 9 -.3 13.6.1 18.1a19.9 19.9 0 0 0 6 3l1.3-2.1a12.9 12.9 0 0 1-2-1l.5-.4a14.2 14.2 0 0 0 12.2 0l.5.4a12.9 12.9 0 0 1-2 1l1.3 2.1a19.8 19.8 0 0 0 6-3c.5-5.2-.8-9.7-3.6-13.7ZM8 15.3c-1.2 0-2.2-1.1-2.2-2.4S6.8 10.500 8 10.500s2.200 1.100 2.200 2.400S9.200 15.300 8 15.300Zm8 0c-1.200 0-2.200-1.100-2.200-2.400s1-2.400 2.200-2.400 2.200 1.100 2.200 2.400-1 2.400-2.200 2.400Z";
    // Pfad aus einer SVG-Datei; Boegen (A) als gerade Linie, fuer das Discord-Zeichen genuegt das
    public static GraphicsPath Svg(string d, float x, float y, float mass)
    {
        var p = new GraphicsPath(FillMode.Alternate); var t = Regex.Matches(d, @"[A-Za-z]|-?(?:\d*\.\d+|\d+)").Cast<Match>().Select(m => m.Value).ToArray(); int i = 0; var was = 'M'; float ax = 0, ay = 0, sx = 0, sy = 0, kx = 0, ky = 0;
        Func<float> z = () => float.Parse(t[i++], CultureInfo.InvariantCulture); Func<float, float, PointF> o = (u, v) => new PointF(x + u * mass, y + v * mass);
        while (i < t.Length)
        {
            if (char.IsLetter(t[i][0])) was = t[i++][0]; var klein = char.IsLower(was); float bx = klein ? ax : 0, by = klein ? ay : 0, nx = ax, ny = ay; var rund = false;
            switch (char.ToUpper(was))
            {
                case 'Z': p.CloseFigure(); ax = sx; ay = sy; kx = ax; ky = ay; continue;
                case 'M': ax = sx = bx + z(); ay = sy = by + z(); p.StartFigure(); was = klein ? 'l' : 'L'; kx = ax; ky = ay; continue;
                case 'H': nx = bx + z(); break;
                case 'V': ny = by + z(); break;
                case 'L': nx = bx + z(); ny = by + z(); break;
                case 'A': i += 5; nx = bx + z(); ny = by + z(); break;
                case 'Q': { float qx = bx + z(), qy = by + z(); nx = bx + z(); ny = by + z(); p.AddBezier(o(ax, ay), o(ax + (qx - ax) * 2 / 3, ay + (qy - ay) * 2 / 3), o(nx + (qx - nx) * 2 / 3, ny + (qy - ny) * 2 / 3), o(nx, ny)); rund = true; kx = nx; ky = ny; break; }
                case 'C': case 'S': { float ux = 2 * ax - kx, uy = 2 * ay - ky; if (char.ToUpper(was) == 'C') { ux = bx + z(); uy = by + z(); } kx = bx + z(); ky = by + z(); nx = bx + z(); ny = by + z(); p.AddBezier(o(ax, ay), o(ux, uy), o(kx, ky), o(nx, ny)); rund = true; break; }
            }
            if (!rund) { p.AddLine(o(ax, ay), o(nx, ny)); kx = nx; ky = ny; }
            ax = nx; ay = ny;
        }
        return p;
    }
    // das Logo: B aus zwei Play-Zeichen auf dunkler Kachel, wie logo/symbol.svg
    public static void Zeichen(Graphics g, float x, float y, float n)
    {
        Kasten(g, new RectangleF(x, y, n, n), n * .22f, HOVER, LINIE, 1); var m = n / 512f;
        using (var p = Svg(BBG, x - 14 * m, y, m)) using (var b = new LinearGradientBrush(new RectangleF(x, y + 90 * m, n, 332 * m), Color.FromArgb(255, 214, 131), Color.FromArgb(240, 140, 0), 90f)) g.FillPath(b, p);
    }
}

enum Art { Haupt, Discord, Neben, Link, Zu, Klein }

class Knopf : Button
{
    Art art; bool drauf, unten;
    public Knopf(Art a)
    {
        art = a; SetStyle(ControlStyles.Opaque, false); SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Color.Transparent; Cursor = Cursors.Hand; Font = a == Art.Haupt || a == Art.Discord ? Stil.Titel(15f) : a == Art.Neben ? Stil.Titel(12f) : Stil.Text(9.5f);
    }
    public Art Aussehen { get { return art; } set { art = value; Invalidate(); } }
    protected override void OnMouseEnter(EventArgs e) { drauf = true; base.OnMouseEnter(e); Invalidate(); }
    protected override void OnMouseLeave(EventArgs e) { drauf = unten = false; base.OnMouseLeave(e); Invalidate(); }
    protected override void OnMouseDown(MouseEventArgs e) { unten = true; base.OnMouseDown(e); Invalidate(); }
    protected override void OnMouseUp(MouseEventArgs e) { unten = false; base.OnMouseUp(e); Invalidate(); }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics; var r = new RectangleF(0, 0, Width, Height); var schrift = Stil.TINTE; var lage = TextFormatFlags.HorizontalCenter;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        if (art == Art.Haupt) { Stil.Kasten(g, r, Stil.S(8), !Enabled ? Color.FromArgb(92, 74, 38) : unten ? Stil.TIEFER : drauf ? Stil.HELLER : Stil.LICHT, Color.Empty, 0); schrift = Enabled ? Stil.NACHT : Color.FromArgb(200, 178, 132); }
        else if (art == Art.Discord)
        {
            Stil.Kasten(g, r, Stil.S(8), !Enabled ? Color.FromArgb(52, 59, 128) : unten ? Color.FromArgb(70, 82, 196) : drauf ? Color.FromArgb(110, 122, 250) : Stil.DISCORD, Color.Empty, 0); schrift = Color.White;
            float n = Stil.S(24), weit = TextRenderer.MeasureText(g, Text, Font, Size, TextFormatFlags.NoPadding).Width, links = (Width - n - Stil.S(11) - weit) / 2; using (var p = Stil.Svg(Stil.DC, links, (Height - n) / 2f, n / 24f)) g.FillPath(Brushes.White, p);
            TextRenderer.DrawText(g, Text, Font, new Rectangle((int)(links + n + Stil.S(11)), 0, (int)weit + Stil.S(6), Height), schrift, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding); }
        else if (art == Art.Neben) { Stil.Kasten(g, r, Stil.S(8), unten ? Stil.LINIE : drauf && Enabled ? Stil.HOVER : Stil.FLAECHE, drauf && Enabled ? Stil.GRAU : Color.FromArgb(52, 70, 82), Stil.S(1.5f)); if (!Enabled) schrift = Stil.GRAU; }
        else if (art == Art.Link) { schrift = drauf ? Stil.HELLER : Stil.LICHT; lage = TextAlign == ContentAlignment.MiddleRight ? TextFormatFlags.Right : TextFormatFlags.Left; }
        else
        {
            if (drauf) using (var b = new SolidBrush(art == Art.Zu ? Stil.ROT : Color.FromArgb(60, 255, 255, 255))) g.FillRectangle(b, r);
            using (var s = new Pen(Color.White, Stil.S(1.4f))) { float x = Width / 2f, y = Height / 2f, n = Stil.S(5); if (art == Art.Zu) { g.DrawLine(s, x - n, y - n, x + n, y + n); g.DrawLine(s, x - n, y + n, x + n, y - n); } else g.DrawLine(s, x - n, y, x + n, y); }
        }
        if (art != Art.Zu && art != Art.Klein && art != Art.Discord) TextRenderer.DrawText(g, Text, Font, new Rectangle(0, 0, Width, Height), schrift, lage | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
        if (Focused && ShowFocusCues) { r.Inflate(-Stil.S(4), -Stil.S(4)); if (art == Art.Haupt || art == Art.Neben || art == Art.Discord) using (var p = Stil.Rund(r, Stil.S(5))) using (var s = new Pen(schrift, Stil.S(1.5f))) g.DrawPath(s, p); else ControlPaint.DrawFocusRectangle(g, ClientRectangle); }
    }
}

// "FIFA 12 ........ Version 1.03"
class Spielzeile : Control
{
    readonly string spiel; string stand = ""; bool drin;
    public Spielzeile(string s) { spiel = s; DoubleBuffered = true; BackColor = Stil.FLAECHE; TabStop = false; }
    public void Zeig(string s, bool d) { stand = s; drin = d; AccessibleName = spiel + ": " + s; Invalidate(); }
    protected override void OnPaint(PaintEventArgs e)
    {
        var alles = new Rectangle(0, 0, Width, Height - 1); var lage = TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding;
        using (var f = Stil.Fett(10.5f)) TextRenderer.DrawText(e.Graphics, spiel, f, alles, Stil.TINTE, lage);
        using (var f = drin ? Stil.Fett(10.5f) : Stil.Text(10.5f)) TextRenderer.DrawText(e.Graphics, stand, f, alles, drin ? Stil.GRUEN : Stil.GRAU, lage | TextFormatFlags.Right);
        using (var s = new Pen(Stil.LINIE)) e.Graphics.DrawLine(s, 0, Height - 1, Width, Height - 1);
    }
}

// rechts: Versionsnummer, darunter die Neuigkeiten zum Scrollen
class Tafel : Control
{
    class Block { public string Text; public Font Schrift; public Color Farbe; public int Oben, Hoch; }
    const TextFormatFlags LAGE = TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding | TextFormatFlags.PreserveGraphicsClipping;
    readonly List<Block> notizen = new List<Block>(); string datum = ""; int ganz, weit, griff = -1; Bitmap feld;
    public Tafel(string text, Size gross)
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.Opaque | ControlStyles.Selectable, true); Size = gross; TabStop = true; BackColor = Stil.NACHT;
        AccessibleRole = AccessibleRole.Text; AccessibleName = L.T("What's new. ", "Neuigkeiten. ") + Regex.Replace(text, @"(?m)^[#*]+ ", "").Replace(" | ", ": ");
        Font titel = Stil.Titel(11f), alt = Stil.Titel(16f), fett = Stil.Fett(10.5f), normal = Stil.Text(9.75f); var erste = true;
        foreach (var z in text.Split('\n').Select(x => x.Trim()).Where(x => x != ""))
        {
            var t = z.TrimStart('#', '*', ' ').Split(new[] { " | " }, 2, StringSplitOptions.None);
            if (z.StartsWith("## ")) Dazu(t[0], titel, Stil.LICHT, ganz == 0 ? 0 : 20, 6);
            else if (z.StartsWith("# ")) { if (erste) datum = t[1]; else { Dazu("Version " + t[0], alt, Stil.TINTE, 28, 0); Dazu(t[1], normal, Stil.GRAU, 0, 8); } erste = false; }
            else { Dazu(t[0], fett, Stil.TINTE, 0, 1); if (t.Length > 1) Dazu(t[1], normal, Stil.GRAU, 0, 11); }
        }
    }
    Rectangle Blick { get { return new Rectangle(Stil.S(36), Stil.S(204), Width - Stil.S(36 + 40), Height - Stil.S(204 + 20)); } }
    int Ende { get { return Math.Max(0, ganz - Blick.Height); } }
    void Dazu(string t, Font f, Color c, int vor, int nach) { ganz += Stil.S(vor); var h = TextRenderer.MeasureText(t, f, new Size(Blick.Width, 0), LAGE).Height; notizen.Add(new Block { Text = t, Schrift = f, Farbe = c, Oben = ganz, Hoch = h }); ganz += h + Stil.S(nach); }
    Rectangle Balken { get { var b = Blick; var h = Math.Max(Stil.S(36), b.Height * b.Height / Math.Max(1, ganz)); return new Rectangle(Width - Stil.S(20), b.Y + (Ende == 0 ? 0 : (b.Height - h) * weit / Ende), Stil.S(5), h); } }
    public int Weit { get { return weit; } }
    public void Rolle(int wohin) { weit = Math.Max(0, Math.Min(Ende, wohin)); Invalidate(); }
    protected override void OnMouseWheel(MouseEventArgs e) { Rolle(weit - e.Delta * Stil.S(60) / 120); }
    protected override bool IsInputKey(Keys k) { return k == Keys.Up || k == Keys.Down || base.IsInputKey(k); }
    protected override void OnKeyDown(KeyEventArgs e) { base.OnKeyDown(e); var n = e.KeyCode == Keys.Down ? 40 : e.KeyCode == Keys.Up ? -40 : e.KeyCode == Keys.PageDown ? 240 : e.KeyCode == Keys.PageUp ? -240 : 0; if (n != 0) Rolle(weit + Stil.S(n)); }
    protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
    protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }
    protected override void OnMouseDown(MouseEventArgs e) { if (e.X > Width - Stil.S(30) && e.Y > Blick.Y && Ende > 0) { var b = Balken; griff = e.Y >= b.Y && e.Y <= b.Bottom ? e.Y - b.Y : b.Height / 2; Ziehe(e.Y); } else base.OnMouseDown(e); }
    protected override void OnMouseMove(MouseEventArgs e) { base.OnMouseMove(e); if (griff >= 0) Ziehe(e.Y); }
    protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); griff = -1; Invalidate(); }
    void Ziehe(int y) { Rolle((int)((long)(y - griff - Blick.Y) * Ende / Math.Max(1, Blick.Height - Balken.Height))); }

    Bitmap Male()      // Bildzeilen wie auf einem alten Fernseher, das Logo gross und leise dahinter
    {
        var b = new Bitmap(Width, Height); var n = Stil.S(430);
        using (var g = Graphics.FromImage(b))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias; g.Clear(Stil.NACHT);
            using (var p = new GraphicsPath()) { p.AddEllipse(Width - Stil.S(380), -Stil.S(300), Stil.S(620), Stil.S(560)); using (var f = new PathGradientBrush(p) { CenterColor = Color.FromArgb(38, Stil.LICHT), SurroundColors = new[] { Color.FromArgb(0, Stil.LICHT) } }) g.FillPath(f, p); }
            using (var p = Stil.Svg(Stil.BBG, Width - n * .80f, -n * .13f, n / 512f)) using (var f = new LinearGradientBrush(new Rectangle(0, 0, Width, Stil.S(400)), Color.FromArgb(46, Stil.LICHT), Color.FromArgb(8, Stil.LICHT), 90f)) g.FillPath(f, p);
            g.SmoothingMode = SmoothingMode.None; using (var s = new SolidBrush(Color.FromArgb(34, 0, 0, 0))) for (var y = 0; y < Height; y += Stil.S(4)) g.FillRectangle(s, 0, y, Width, Stil.S(2));
            using (var s = new Pen(Stil.LINIE)) { g.DrawLine(s, 0, 0, 0, Height); g.DrawLine(s, Stil.S(36), Stil.S(190), Width - Stil.S(40), Stil.S(190)); }
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
            using (var f = Stil.Titel(13f)) TextRenderer.DrawText(g, "Version", f, new Point(Stil.S(36), Stil.S(24)), Stil.LICHT, TextFormatFlags.NoPadding);
            using (var f = Stil.Titel(74f)) using (var w = new SolidBrush(Stil.TINTE)) g.DrawString(Patch.VERSION, f, w, Stil.S(32), Stil.S(42), StringFormat.GenericTypographic);
            using (var f = Stil.Text(9.75f)) TextRenderer.DrawText(g, datum, f, new Point(Stil.S(36), Stil.S(150)), Stil.GRAU, TextFormatFlags.NoPadding);
        }
        return b;
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics; var b = Blick; if (feld == null) feld = Male(); g.DrawImageUnscaled(feld, 0, 0);
        g.SetClip(b); foreach (var n in notizen) if (n.Oben + n.Hoch > weit && n.Oben < weit + b.Height) TextRenderer.DrawText(g, n.Text, n.Schrift, new Rectangle(b.X, b.Y + n.Oben - weit, b.Width, n.Hoch), n.Farbe, LAGE); g.ResetClip();
        if (Ende == 0) return;
        var k = Balken; g.SmoothingMode = SmoothingMode.AntiAlias; using (var p = Stil.Rund(k, k.Width / 2f)) using (var s = new SolidBrush(Color.FromArgb(griff >= 0 || Focused ? 230 : 120, 255, 255, 255))) g.FillPath(s, p);
    }
}

class Fenster : Form
{
    readonly Label wer = new Label(), wen = new Label(), status = new Label();
    readonly Knopf an = new Knopf(Art.Haupt), aus = new Knopf(Art.Neben), abmelden = new Knopf(Art.Link), suchen = new Knopf(Art.Link), zu = new Knopf(Art.Zu), klein = new Knopf(Art.Klein);
    readonly Spielzeile fifa = new Spielzeile("FIFA 12"), wm = new Spielzeile(L.Wm);
    readonly Tafel rasen;
    readonly System.Windows.Forms.Timer gesucht = new System.Windows.Forms.Timer { Interval = 50 };      // zeigt den Stand, sobald die Suche nach FIFA WM 2010 fertig ist
    volatile Angebot angebot;      // eine neuere Version auf bringbackgaming.com
    volatile bool wartet, genug, arbeitet;      // der Browser ist offen; der Spieler will nicht mehr warten; es wird gerade ein- oder ausgespielt
    public string Letzte { get { return status.Text; } }

    [DllImport("user32.dll")] static extern bool ReleaseCapture();
    [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr h, int m, IntPtr w, IntPtr l);
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int was, ref int wert, int gross);
    [DllImport("dwmapi.dll")] static extern int DwmExtendFrameIntoClientArea(IntPtr h, ref Raender r);
    [StructLayout(LayoutKind.Sequential)] struct Raender { public int L, R, O, U; }

    public Fenster(string was = "")
    {
        SuspendLayout(); Text = Programm.NAME; AutoScaleMode = AutoScaleMode.None; ClientSize = new Size(Stil.S(Stil.BREIT), Stil.S(Stil.HOCH)); FormBorderStyle = FormBorderStyle.None; MaximizeBox = false; StartPosition = FormStartPosition.CenterScreen; DoubleBuffered = true;
        BackColor = Stil.FLAECHE; ForeColor = Stil.TINTE; Font = Stil.Text(10f);
        try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
        rasen = new Tafel(Patch.Neuigkeiten, new Size(Stil.S(508), Stil.S(560))) { Location = new Point(Stil.S(392), 0), TabIndex = 20 }; Controls.Add(rasen);
        klein.SetBounds(rasen.Width - Stil.S(92), 0, Stil.S(46), Stil.S(34)); zu.SetBounds(rasen.Width - Stil.S(46), 0, Stil.S(46), Stil.S(34)); klein.AccessibleName = L.T("Minimize", "Minimieren"); zu.AccessibleName = L.T("Close", "Schließen"); klein.TabStop = zu.TabStop = false; rasen.Controls.Add(klein); rasen.Controls.Add(zu);
        klein.Click += delegate { WindowState = FormWindowState.Minimized; }; zu.Click += delegate { Close(); };
        Leg(wer, "", 29, 92, 200, 20, 0); wer.ForeColor = Stil.GRAU; wer.Font = Stil.Text(9.25f); Leg(wen, "", 25, 112, 330, 44, 0); wen.Font = Stil.Titel(22f);
        Leg(fifa, null, 32, 178, 328, 50, 0); Leg(wm, null, 32, 228, 328, 50, 0); Leg(abmelden, L.T("Log out", "Abmelden"), 32, 288, 80, 26, 8); abmelden.Click += delegate { Zurueck(true); }; Leg(suchen, L.T("Locate FIFA 12", "FIFA 12 suchen"), 236, 288, 124, 26, 7); suchen.TextAlign = ContentAlignment.MiddleRight; suchen.Click += delegate { Suchen(); }; wm.Top = fifa.Bottom;
        Leg(an, L.T("Patch", "Patchen"), 32, 362, 328, 52, 9); an.Click += delegate { if (angebot != null) Aktualisiere(); else if (Patch.Name != "" && Patch.Fertig) Zurueck(false); else Patchen(); };
        Leg(aus, L.T("Unpatch", "Unpatchen"), 32, 424, 328, 42, 10); aus.Click += delegate { if (wartet) genug = true; else Zurueck(false); }; FormClosing += (o, e) => { genug = true; e.Cancel = arbeitet; };
        Leg(status, "", 29, 0, 334, 78, 0); status.Font = Stil.Text(10f);
        AcceptButton = an; MouseDown += Fasse; wen.MouseDown += Fasse; rasen.MouseDown += Fasse; ResumeLayout(false);
        Patch.Ordner = Patch.Suche(); Stand();
        new Thread(() => { Wm.Suche(); if (was != "--patch") try { angebot = Netz.Suche(); } catch (Exception) { } nachgesehen = true; }) { IsBackground = true }.Start();
        gesucht.Tick += delegate
        {
            if (!Wm.Bereit || was != "" && !nachgesehen) return; if (nachgesehen) gesucht.Stop(); if (wartet || arbeitet) return; Stand();
            var los = was; was = ""; if (los == "--update" && angebot != null) Aktualisiere(); else if (los == "--patch") Patchen(); else if (los == "--unpatch" && Patch.Version != "") Zurueck(false);
        };
        gesucht.Start();
    }
    volatile bool nachgesehen;      // die Suche nach dem Spiel und nach einer neuen Version ist fertig
    void Leg(Control c, string t, int x, int y, int b, int h, int nr) { if (t != null) c.Text = t; c.SetBounds(Stil.S(x), Stil.S(y), Stil.S(b), Stil.S(h)); c.TabIndex = nr; Controls.Add(c); }
    // Fenster ohne Windows-Rahmen: anfassen und verschieben, Schatten, runde Ecken (Windows 11), Eintrag in der Taskleiste zum Minimieren
    void Fasse(object o, MouseEventArgs e) { if (e.Button == MouseButtons.Left && (o != rasen || e.Y < Stil.S(200))) { ReleaseCapture(); SendMessage(Handle, 0xA1, (IntPtr)2, IntPtr.Zero); } }
    protected override CreateParams CreateParams { get { var p = base.CreateParams; p.Style |= 0x20000 | 0x80000; p.ClassStyle |= 0x20000; return p; } }
    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e); try { int zwei = 2; var r = new Raender { U = 1 }; DwmSetWindowAttribute(Handle, 33, ref zwei, 4); DwmSetWindowAttribute(Handle, 2, ref zwei, 4); DwmExtendFrameIntoClientArea(Handle, ref r); } catch (DllNotFoundException) { }
    }
    protected override void OnMouseWheel(MouseEventArgs e) { base.OnMouseWheel(e); rasen.Rolle(rasen.Weit - e.Delta * Stil.S(60) / 120); }
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e); Stil.Zeichen(e.Graphics, Stil.S(32), Stil.S(25), Stil.S(34)); using (var f = Stil.Titel(15f)) TextRenderer.DrawText(e.Graphics, Programm.NAME, f, new Rectangle(Stil.S(76), Stil.S(27), Stil.S(240), Stil.S(30)), Stil.TINTE, TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        using (var s = new Pen(Stil.LINIE)) { e.Graphics.DrawLine(s, 0, 0, rasen.Left, 0); e.Graphics.DrawLine(s, 0, 0, 0, Height); e.Graphics.DrawLine(s, 0, Height - 1, rasen.Left, Height - 1); }
    }

    // Anmelden, waehrend das Fenster weiterlebt; false = abgebrochen
    bool Melde()
    {
        var gut = false; Exception f = null; wartet = true; genug = an.Enabled = false; Zeig(L.T("Approve the login on Discord in your browser. This window then continues by itself.", "Stimm im Browser bei Discord zu. Danach geht es hier von selbst weiter."));
        try { var t = new Thread(() => { try { gut = Patch.Melde(() => !genug); } catch (Exception e) { f = e; } }) { IsBackground = true }; t.Start(); while (!t.Join(20)) Application.DoEvents(); }
        finally { wartet = false; an.Enabled = true; }
        if (f != null) throw f;
        if (gut) Activate();
        return gut;
    }
    // etwas Laengeres erledigen, waehrend das Fenster weiterlebt
    void Arbeite(string text, Action was)
    {
        Exception f = null; arbeitet = true; gesucht.Stop(); Zeig(text);
        try { var t = new Thread(() => { try { was(); } catch (Exception e) { f = e; } }); t.SetApartmentState(ApartmentState.STA); t.Start(); while (!t.Join(20)) Application.DoEvents(); }
        finally { arbeitet = false; }
        if (f != null) throw f;
    }
    void Suchen()
    {
        using (var d = new OpenFileDialog { Title = L.T("Where is FIFA 12?", "Wo liegt FIFA 12?"), Filter = "FIFA 12|fifa.exe" }) if (d.ShowDialog(this) == DialogResult.OK) { Patch.Zeig(Path.GetDirectoryName(d.FileName)); Stand(); }
    }
    static readonly string ALT = L.T("Needs patching", "Neu patchen");      // eingeschaltet, aber die Datei im Spielordner ist nicht die aus diesem Programm
    bool Zeig(string t, bool fehler = false)
    {
        var version = Patch.Version; var fertig = Patch.Fertig; var da = Patch.Name != ""; var ruhig = !arbeitet && (Wm.Bereit || !da); var a = angebot; var zwei = wartet || version != "" && !(da && fertig && a == null) && ruhig;
        wer.Text = da ? L.T("Logged in as", "Angemeldet als") : L.T("One account for every game", "Ein Konto für alle Spiele"); wen.Text = da ? Patch.Name : L.T("Welcome", "Willkommen"); abmelden.Visible = da; suchen.Visible = Patch.Ordner == null;
        fifa.Zeig(Patch.Ordner == null ? L.T("Not found", "Nicht gefunden") : !Patch.Drin ? "Original" : version == Patch.VERSION && !Patch.Gleich ? ALT : "Version " + version, Patch.Drin && (version != Patch.VERSION || Patch.Gleich));
        wm.Zeig(!Wm.Bereit ? L.T("Searching ...", "Wird gesucht ...") : Wm.Ordner == null ? L.T("Not installed", "Nicht installiert") : Wm.Alt && !Wm.Dabei ? L.T("Game files outdated", "Spieldateien veraltet") : version == "" ? "Original" : version == Patch.VERSION && !Wm.Aktuell ? ALT : "Version " + version, Wm.Ordner != null && version != "" && (version != Patch.VERSION || Wm.Aktuell) && !(Wm.Alt && !Wm.Dabei));
        an.Enabled = ruhig && !wartet; aus.Enabled = abmelden.Enabled = suchen.Enabled = !arbeitet && Wm.Bereit || wartet;
        an.Text = wartet ? L.T("Waiting for Discord ...", "Warte auf Discord ...") : !ruhig ? L.T("One moment ...", "Einen Moment ...") : a != null ? L.T("Update to ", "Auf Version ") + a.Version + L.T("", " aktualisieren") : !da ? L.T("Log in with Discord", "Mit Discord anmelden") : fertig ? L.T("Unpatch", "Unpatchen") : L.T("Patch", "Patchen");
        an.Aussehen = a == null && !da ? Art.Discord : a == null && fertig && !arbeitet ? Art.Neben : Art.Haupt; aus.Text = wartet ? L.T("Cancel", "Abbrechen") : L.T("Unpatch", "Unpatchen"); aus.Visible = zwei;
        status.Text = t; status.ForeColor = fehler ? Stil.ROT : Stil.TINTE; status.Top = Stil.S(zwei ? 478 : 428); return !fehler;
    }
    bool Stand()
    {
        var v = Patch.Version; if (angebot != null) return Zeig(L.T("A new version is ready. One click and you can keep playing online.", "Eine neue Version ist da. Ein Klick, und du kannst weiter online spielen."));
        if (Patch.Name == "") return Zeig(v == "" ? L.T("Your browser opens and you approve the login once. Your games are patched right after that.", "Der Browser öffnet sich, du stimmst einmal zu. Danach wird gleich gepatcht.") : L.T("Version " + v + " is installed. To play online you still need to log in.", "Version " + v + " ist eingespielt. Für online fehlt noch deine Anmeldung."));
        if (!Wm.Bereit) return Zeig(L.T("Looking for the games on this PC.", "Die Spiele auf diesem PC werden gesucht."));
        return Zeig(Patch.Fertig ? L.T("Everything is in place. Just start your games as usual, you can close this window.", "Alles eingespielt. Starte die Spiele wie immer, dieses Fenster kannst du schließen.") : v == "" ? L.T("Your games are in their original state right now.", "Zurzeit ist alles im Original.") : L.T("Version " + Patch.VERSION + " is ready. One click on Patch is enough.", "Version " + Patch.VERSION + " ist bereit. Ein Klick auf Patchen genügt."));
    }
    public static readonly string LAEUFT = L.T("FIFA is running. Close it first.", "FIFA läuft gerade. Beende es zuerst."); static readonly string NICHTS = L.T("That did not work: ", "Das hat nicht geklappt: ");
    bool Aktualisiere()      // die neue Version ersetzt diese hier und macht mit dem Patchen weiter
    {
        if (Patch.Laeuft) return Zeig(LAEUFT, true);
        try { var a = angebot; Arbeite(L.T("Downloading version ", "Heruntergeladen wird Version ") + a.Version + ".", () => Netz.Hole(a)); }
        catch (Absage e) { return !IsDisposed && Zeig(e.Message, true); }
        catch (Exception e) { return !IsDisposed && Zeig(NICHTS + e.Message, true); }
#if !TEST
        Process.Start(new ProcessStartInfo(Haus.Exe, "--patch") { UseShellExecute = false }); Close();
#endif
        return true;
    }
    bool Patchen()
    {
        if (Patch.Laeuft) return Zeig(LAEUFT, true);
        try
        {
            var gilt = true; if (Patch.Name != "") Arbeite(L.T("Checking your login.", "Deine Anmeldung wird geprüft."), () => { try { gilt = Patch.Gilt(true); } catch (Absage) { } });      // antwortet der Server nicht, geht es trotzdem weiter
            if ((Patch.Name == "" || !gilt) && !Melde()) return !IsDisposed && Stand();
            var neu = false; Arbeite(L.T("Patching. This takes a few seconds.", "Wird eingespielt. Das dauert ein paar Sekunden."), () => { while (!Wm.Bereit) Thread.Sleep(50); if (Patch.Laeuft) throw new Absage(LAEUFT); neu = Wm.Dabei && Wm.Ordner == null; Patch.An(); });
            var f = Patch.Ordner != null; var w = Wm.Ordner != null; if (!f && !w) return Zeig(L.T("You're logged in, but none of the supported games was found. Use \"Locate FIFA 12\".", "Du bist angemeldet, aber keines der Spiele wurde gefunden. Klick auf „FIFA 12 suchen“."), true);
            return Zeig(L.T("Done, ", "Fertig, ") + Patch.Name + ". " + (neu ? "FIFA WM 2010 liegt auf dem Desktop und fragt beim ersten Start nach deinem Spiel (ISO)." : f && w ? L.T("Start your games as usual.", "Starte deine Spiele wie immer.") : f ? L.T("Start FIFA 12 from the EA app as usual.", "Starte FIFA 12 wie immer über die EA App.") : L.T("Start the World Cup as usual.", "Starte FIFA WM 2010 wie immer.")) + L.T(" From now on I'm next to the clock and let you know about updates.", " Ab jetzt sitze ich neben der Uhr und melde mich bei Updates."));
        }
        catch (Absage e) { return !IsDisposed && Zeig(e.Message, true); }
        catch (Exception e) { return !IsDisposed && Zeig(NICHTS + e.Message, true); }
    }
    bool Zurueck(bool ganz)      // Unpatchen, mit ganz auch abmelden
    {
        if (Patch.Laeuft) return Zeig(LAEUFT, true);
        try { Arbeite(L.T("Restoring the original.", "Das Original kommt zurück."), () => { while (!Wm.Bereit) Thread.Sleep(50); Patch.Weg(ganz); }); } catch (Exception e) { return Zeig(NICHTS + e.Message, true); }
        return Zeig(ganz ? L.T("Logged out. Your games are back to the original. Your account and everything you earned stay on the server.", "Abgemeldet, die Spiele sind wieder im Original. Dein Konto und alles Erspielte bleiben auf dem Server.") : L.T("Your games are back to the original. Everything you earned online stays on the server.", "Die Spiele sind wieder im Original. Was du erspielt hast, bleibt auf dem Server."));
    }
#if TEST
    // wie von Hand: an | abbrechen (anmelden, nach einer Sekunde nicht mehr wollen) | patchen | unpatchen | abmelden | rolle <n> | stand
    public bool Druck(string[] a)
    {
        Show(); while (!Wm.Bereit || !nachgesehen) { Application.DoEvents(); Thread.Sleep(10); } Stand(); var w = a[0]; if ((w == "an" || w == "abbrechen") && an.Aussehen != Art.Discord) throw new Exception("kein Knopf zum Anmelden da");
        if (w == "abbrechen") { var t = new System.Windows.Forms.Timer { Interval = 1000 }; t.Tick += delegate { t.Stop(); var p = Environment.GetEnvironmentVariable("FIFA12_BILD"); if (p != null) Bild(p + "-warte.png"); aus.PerformClick(); }; t.Start(); }
        if (w == "--patch") return Patchen(); if (w == "update") { if (angebot == null) throw new Exception("kein Update da"); return Aktualisiere(); }
        var zurueck = L.T("Unpatch", "Unpatchen"); if (w == "unpatchen" && an.Text != zurueck && !aus.Visible) throw new Exception("kein Knopf zum Unpatchen da"); if (w == "patchen" && an.Text != L.T("Patch", "Patchen")) throw new Exception("kein Knopf zum Patchen da");
        if (w == "rolle") rasen.Rolle(int.Parse(a[1])); else if (w == "abmelden") abmelden.PerformClick(); else if (w != "stand") (w == "unpatchen" && an.Text != zurueck ? aus : an).PerformClick(); return status.ForeColor != Stil.ROT;
    }
    public string Zeilen { get { return fifa.AccessibleName + ", " + wm.AccessibleName; } }
    public void Bild(string p) { Show(); Application.DoEvents(); using (var b = new Bitmap(Width, Height)) { DrawToBitmap(b, new Rectangle(0, 0, Width, Height)); b.Save(p); } }
#endif
}
