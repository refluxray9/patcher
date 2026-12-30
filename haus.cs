// Das Programm selbst: unter Programme einrichten, mit Windows starten, neben der Uhr sitzen, sich aktualisieren.
using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

// Programme\Bring Back Gaming: dort darf nur ein Administrator schreiben, also kann kein anderes Programm diese Datei austauschen
static class Haus
{
#if TEST
    public static readonly string Ordner = Environment.GetEnvironmentVariable("BBG_HAUS"); const string RUN = @"Software\BBG-Test\Run", APPS = @"Software\BBG-Test\Uninstall\BringBackGaming"; static readonly string Menue = Path.Combine(Ordner, "..", "Bring Back Gaming.lnk");
    static RegistryKey Wurzel { get { return RegistryKey.OpenBaseKey(RegistryHive.CurrentUser, RegistryView.Registry64); } }
#else
    public static readonly string Ordner = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Bring Back Gaming"); const string RUN = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run", APPS = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\BringBackGaming";
    static readonly string Menue = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonPrograms), "Bring Back Gaming.lnk");
    static RegistryKey Wurzel { get { return RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64); } }
#endif
    public static readonly string Exe = Path.Combine(Ordner, "BringBackGaming.exe");
    static bool BinIch { get { return string.Equals(Application.ExecutablePath, Exe, StringComparison.OrdinalIgnoreCase); } }
    public static bool Eingetragen { get { using (var w = Wurzel) using (var k = w.OpenSubKey(RUN)) return k != null && k.GetValue(Programm.NAME) != null; } }      // startet mit Windows
    public static bool Aktuell { get { return Eingetragen && File.Exists(Exe) && (BinIch || File.ReadAllBytes(Exe).SequenceEqual(File.ReadAllBytes(Application.ExecutablePath))); } }

    public static void Ein()
    {
        if (!BinIch && !(File.Exists(Exe) && File.ReadAllBytes(Exe).SequenceEqual(File.ReadAllBytes(Application.ExecutablePath)))) Ersetze(File.ReadAllBytes(Application.ExecutablePath));
        Wm.Verknuepfe(Menue, Exe);
        using (var w = Wurzel)
        {
            using (var k = w.CreateSubKey(APPS))
            {
                k.SetValue("DisplayName", Programm.NAME); k.SetValue("DisplayVersion", Patch.VERSION); k.SetValue("Publisher", Programm.NAME); k.SetValue("DisplayIcon", Exe); k.SetValue("InstallLocation", Ordner); k.SetValue("URLInfoAbout", "https://bringbackgaming.com");
                k.SetValue("UninstallString", "\"" + Exe + "\" --remove"); k.SetValue("NoModify", 1); k.SetValue("NoRepair", 1); k.SetValue("EstimatedSize", (int)(new FileInfo(Exe).Length / 1024));
            }
            using (var k = w.CreateSubKey(RUN)) k.SetValue(Programm.NAME, "\"" + Exe + "\" --tray");
        }
        Raeume();
#if !TEST
        Patch.Oeffne(Exe, "--tray");      // laeuft schon eine Wache, merkt sie die neue Datei selbst und diese hier geht wieder
#endif
    }
    // die laufende Datei laesst sich nicht ueberschreiben, aber umbenennen
    public static void Ersetze(byte[] neu)
    {
        Directory.CreateDirectory(Ordner); File.WriteAllBytes(Exe + ".neu", neu); if (!File.Exists(Exe + ".neu") || !File.ReadAllBytes(Exe + ".neu").SequenceEqual(neu)) throw new IOException(Patch.BLOCKIERT);
        var alt = Exe + "." + DateTime.UtcNow.Ticks + ".alt"; var war = File.Exists(Exe); if (war) File.Move(Exe, alt);
        try { File.Move(Exe + ".neu", Exe); } catch (Exception) { if (war && !File.Exists(Exe)) File.Move(alt, Exe); throw; }
        Raeume();
    }
    static void Raeume() { foreach (var p in Directory.GetFiles(Ordner, "*.alt")) try { File.Delete(p); } catch (UnauthorizedAccessException) { } catch (IOException) { } }
    public static void Ruhe() { using (var w = Wurzel) using (var k = w.OpenSubKey(RUN, true)) if (k != null) k.DeleteValue(Programm.NAME, false); }      // die Wache sieht das und geht
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern bool MoveFileEx(string von, string nach, int wie);
    public static void Weg()
    {
        Ruhe(); File.Delete(Menue); using (var w = Wurzel) w.DeleteSubKeyTree(APPS, false);
        if (!Directory.Exists(Ordner)) return;
        for (var i = 0; i < 12 && Directory.Exists(Ordner); i++) { foreach (var p in Directory.GetFiles(Ordner, "BringBackGaming.exe*")) try { File.Delete(p); } catch (UnauthorizedAccessException) { } catch (IOException) { } if (!Directory.EnumerateFileSystemEntries(Ordner).Any()) Directory.Delete(Ordner); else if (BinIch && i > 8) break; else Thread.Sleep(500); }
        if (!Directory.Exists(Ordner)) return;
        foreach (var p in Directory.GetFiles(Ordner, "BringBackGaming.exe*")) MoveFileEx(p, null, 4); MoveFileEx(Ordner, null, 4);      // die eigene, noch laufende Datei: beim naechsten Neustart
    }
}

// Neue Versionen von bringbackgaming.com. Vertraut wird nur der Unterschrift: der Schluessel dazu liegt nicht auf dem Webserver
class Angebot { public string Version, Datei, Summe; public int Gross; }
static class Netz
{
#if TEST
    static readonly string SEITE = Environment.GetEnvironmentVariable("BBG_SEITE") ?? "http://127.0.0.1:9/";
#else
    const string SEITE = "https://bringbackgaming.com/download/";
#endif
    static byte[] Lade(string name, int hoechstens, bool ausweis = false)
    {
        ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072; var r = (HttpWebRequest)WebRequest.Create(SEITE + name); r.Timeout = r.ReadWriteTimeout = 20000; r.AllowAutoRedirect = false; r.UserAgent = "BringBackGaming/" + Patch.VERSION; if (ausweis) r.Headers["X-BBG-Marke"] = Patch.Marke; r.CachePolicy = new System.Net.Cache.RequestCachePolicy(System.Net.Cache.RequestCacheLevel.NoCacheNoStore);
        using (var a = (HttpWebResponse)r.GetResponse()) using (var s = a.GetResponseStream()) using (var m = new MemoryStream())
        {
            if (a.StatusCode != HttpStatusCode.OK) throw new WebException("" + (int)a.StatusCode);
            var b = new byte[65536]; for (int n; (n = s.Read(b, 0, b.Length)) > 0;) { m.Write(b, 0, n); if (m.Length > hoechstens) throw new WebException("zu gross"); }
            return m.ToArray();
        }
    }
    // version.txt: erste Zeile Unterschrift, danach Version, Datei, Groesse, SHA-256, je eine Zeile. null = nichts Neueres. Wirft WebException, wenn die Seite nicht zu erreichen ist
    public static Angebot Suche()
    {
        if (Patch.Name == "") return null;      // herunterladen darf nur, wer angemeldet ist
        var t = Encoding.ASCII.GetString(Lade("version.txt", 4096)); var ende = t.IndexOf('\n'); if (ende < 0) return null; var text = t.Substring(ende + 1); byte[] zeichen; try { zeichen = Convert.FromBase64String(t.Substring(0, ende).Trim()); } catch (FormatException) { return null; }
        using (var k = new RSACryptoServiceProvider()) { k.PersistKeyInCsp = false; k.FromXmlString(Encoding.UTF8.GetString(Patch.Teil("schluessel"))); if (!k.VerifyData(Encoding.ASCII.GetBytes(text), "SHA256", zeichen)) return null; }
        var m = Regex.Match(text, @"\A(\d{1,3}\.\d{2,3})\n(BringBackGaming-[0-9.]+\.exe)\n(\d{1,9})\n([0-9a-f]{64})\n\z"); if (!m.Success) return null;
        return new Version(m.Groups[1].Value) > new Version(Patch.VERSION) ? new Angebot { Version = m.Groups[1].Value, Datei = m.Groups[2].Value, Gross = int.Parse(m.Groups[3].Value), Summe = m.Groups[4].Value } : null;
    }
    public static void Hole(Angebot a)      // danach liegt die neue Version unter Programme, starten muss sie der Aufrufer
    {
        byte[] b; try { b = Lade(a.Datei, a.Gross, true); } catch (WebException) { throw new Absage(L.T("The download did not work. Please try again later.", "Das Herunterladen hat nicht geklappt. Versuch es später noch einmal.")); }
        using (var s = SHA256.Create()) if (b.Length != a.Gross || BitConverter.ToString(s.ComputeHash(b)).Replace("-", "").ToLower() != a.Summe) throw new Absage(L.T("The download was damaged and has been discarded. Please try again.", "Die heruntergeladene Datei war beschädigt und wurde verworfen. Versuch es noch einmal."));
        Haus.Ersetze(b);
    }
}

// Neben der Uhr. Hat keine besonderen Rechte und aendert nichts; was zu tun ist, erledigt das Fenster
class Wache : ApplicationContext
{
    readonly NotifyIcon bild = new NotifyIcon(); readonly ContextMenuStrip menue = new ContextMenuStrip(); readonly ToolStripMenuItem wer = new ToolStripMenuItem(), neu = new ToolStripMenuItem();
    readonly System.Windows.Forms.Timer takt = new System.Windows.Forms.Timer { Interval = 3000 }; readonly DateTime stand = File.GetLastWriteTimeUtc(Haus.Exe);
    DateTime netz = DateTime.UtcNow.AddSeconds(20), platte = DateTime.UtcNow.AddMinutes(1), wieder = DateTime.MinValue; volatile Angebot angebot; volatile bool abgemeldet, fragt; string klick = "", gesagt = "";

    public Wache()
    {
        menue.Renderer = new ToolStripProfessionalRenderer(new Farben()) { RoundedEdges = false }; menue.BackColor = Stil.FLAECHE; menue.ForeColor = Stil.TINTE; menue.ShowImageMargin = false; menue.Font = Stil.Text(9.5f);
        wer.Enabled = false; neu.Visible = false; neu.ForeColor = Stil.LICHT; neu.Click += delegate { Fenster("--update"); };
        menue.Items.AddRange(new ToolStripItem[] { wer, new ToolStripSeparator(), neu, Punkt(L.T("Open", "Öffnen"), () => Fenster("")), Punkt("Website", () => Process.Start("https://bringbackgaming.com/")), Punkt("Discord", () => Process.Start("https://bringbackgaming.com/discord")), new ToolStripSeparator(),
            Punkt(L.T("Unpatch games", "Spiele unpatchen"), () => Fenster("--unpatch")), Punkt(L.T("Quit", "Beenden"), ExitThread) });
        using (var s = new MemoryStream(Patch.Teil("symbol"))) bild.Icon = new Icon(s, SystemInformation.SmallIconSize);
        bild.ContextMenuStrip = menue; bild.DoubleClick += delegate { Fenster(""); }; bild.BalloonTipClicked += delegate { Fenster(klick); }; menue.Opening += delegate { Zeig(); }; Zeig(); bild.Visible = true; takt.Tick += delegate { Tick(); }; takt.Start();
    }
    static ToolStripMenuItem Punkt(string t, Action was) { var p = new ToolStripMenuItem(t); p.Click += delegate { was(); }; return p; }
    void Zeig()
    {
        var n = Patch.Name; wer.Text = n == "" ? L.T("Not logged in", "Nicht angemeldet") : L.T("Logged in as ", "Angemeldet als ") + n; var a = angebot; neu.Visible = a != null; if (a != null) neu.Text = L.T("Install update ", "Update installieren: ") + a.Version;
        bild.Text = Programm.NAME + " " + Patch.VERSION + (n == "" ? "" : "\n" + wer.Text);
    }
    static void Fenster(string was) { try { Process.Start(new ProcessStartInfo(Haus.Exe, was) { Verb = "runas" }); } catch (System.ComponentModel.Win32Exception) { } }      // Nein bei der Windows-Abfrage
    [DllImport("shell32.dll")] static extern int SHQueryUserNotificationState(out int wie);
    static bool Stoert { get { int w; return SHQueryUserNotificationState(out w) == 0 && (w == 2 || w == 3 || w == 4); } }      // ein Spiel oder Film im Vollbild
    void Melde(string was, string titel, string text) { if (gesagt == was + titel && DateTime.UtcNow < wieder || Stoert) return; gesagt = was + titel; wieder = DateTime.UtcNow.AddDays(1); klick = was; bild.ShowBalloonTip(15000, titel, text, ToolTipIcon.None); }

    void Tick()
    {
        if (!Haus.Eingetragen) { ExitThread(); return; }                                      // unpatcht oder entfernt
        if (File.Exists(Haus.Exe) && File.GetLastWriteTimeUtc(Haus.Exe) != stand) { Neustart = true; ExitThread(); return; }      // aktualisiert
        var a = angebot; if (a != null) Melde("--update", L.T("Update ", "Update ") + a.Version, L.T("Click here to install it. You need it to keep playing online.", "Klick hier, um es zu installieren. Du brauchst es, um weiter online zu spielen."));
        else if (abgemeldet) Melde("", L.T("Please log in again", "Bitte neu anmelden"), L.T("Your login has expired. Click here.", "Deine Anmeldung gilt nicht mehr. Klick hier."));
        if (DateTime.UtcNow > platte)
        {
            platte = DateTime.UtcNow.AddMinutes(30);
            if (a == null && Kaputt()) Melde("--patch", L.T("FIFA 12 has been reset", "FIFA 12 wurde zurückgesetzt"), L.T("The patch is missing, probably after a repair. Click here to put it back.", "Der Patch fehlt, vermutlich nach einer Reparatur. Klick hier, dann ist er wieder da."));
        }
        if (DateTime.UtcNow < netz || fragt) return;
        fragt = true; ThreadPool.QueueUserWorkItem(delegate { netz = DateTime.UtcNow.Add(Frage()); fragt = false; });
    }
    static bool Kaputt() { try { Patch.Ordner = Patch.Suche(); return Patch.Version != "" && Patch.Ordner != null && !Patch.Gleich && !Patch.Laeuft; } catch (Exception) { return false; } }
    TimeSpan Frage()      // gibt es etwas Neues, gilt die Anmeldung noch? Zurueck: wann wieder
    {
        try { angebot = Netz.Suche(); if (Patch.Name != "") try { abgemeldet = !Patch.Gilt(false); } catch (Absage) { } return TimeSpan.FromHours(6); }
        catch (Exception) { return TimeSpan.FromMinutes(20); }
    }
    public bool Neustart { get; private set; }      // es liegt eine neue Fassung bereit
    protected override void ExitThreadCore() { takt.Stop(); bild.Visible = false; bild.Dispose(); base.ExitThreadCore(); }
    class Farben : ProfessionalColorTable
    {
        public override Color ToolStripDropDownBackground { get { return Stil.FLAECHE; } }
        public override Color MenuBorder { get { return Stil.LINIE; } }
        public override Color MenuItemBorder { get { return Stil.HOVER; } }
        public override Color MenuItemSelected { get { return Stil.HOVER; } }
        public override Color SeparatorDark { get { return Stil.LINIE; } }
        public override Color SeparatorLight { get { return Stil.FLAECHE; } }
    }
#if TEST
    // stand | bild <Datei>: was die Wache sieht, ohne Symbol und ohne Meldung
    public static string Probe(string[] a)
    {
        using (var w = new Wache()) { w.takt.Stop(); w.bild.Visible = false; var f = w.Frage(); w.Zeig(); if (a.FirstOrDefault() == "bild") { w.menue.CreateControl(); w.menue.PerformLayout(); w.menue.Show(0, 0); Application.DoEvents(); using (var b = new Bitmap(w.menue.Width, w.menue.Height)) { w.menue.DrawToBitmap(b, new Rectangle(0, 0, b.Width, b.Height)); b.Save(a[1]); } w.menue.Close(); }
            return string.Join("|", w.wer.Text, w.angebot == null ? "nichts Neues" : w.neu.Text, w.abgemeldet ? "abgemeldet" : "gilt", Kaputt() ? "Patch fehlt" : "Patch da", Haus.Eingetragen ? "Autostart" : "kein Autostart", f.TotalMinutes); }
    }
#endif
}
