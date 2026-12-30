// Patchen, Unpatchen und Anmelden.
// Patchen: beim Server anmelden (verschluesselt, nur beim echten Server), %ProgramData%\FIFA-Online\konto.ini anlegen (nur eine Marke), daneben funktionen.ini (Aenderungen am Spiel, liest WM 2010),
// dinput8.dll neben fifa.exe. Keine Datei von FIFA 12 oder Windows wird geaendert. Unpatchen nimmt alles zurueck; die Anmeldung ruht dann in konto-ruht.ini.
// Angemeldet wird mit Discord im Browser; das Programm bekommt davon nur einen Schein, den der Server bei Discord einloest (fifa_anmeldung.py).
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using Microsoft.Win32;

static class Patch
{
    public const string VERSION = "1.04", FASSUNG = "1.03";      // siehe programm.cs
    const string FUNKTIONEN = "[wm2010]\r\nschuss_manuell=1\r\nhacke_manuell=1\r\nakrobatik=1\r\n";      // was diese Version am Spiel aendert, Schluessel wie in fifa-de\pc\fixes\features.cpp
    const string DLL = "dinput8.dll", FREMD = "dinput8-vorher.dll";
    public static string Ordner;      // dort liegt fifa.exe
    public static readonly string Ablage = Path.Combine(Environment.GetEnvironmentVariable("ProgramData"), "FIFA-Online"), Konto = Path.Combine(Ablage, "konto.ini"),
        Ruht = Path.Combine(Ablage, "konto-ruht.ini"), Schalter = Path.Combine(Ablage, "funktionen.ini"), Gezeigt = Path.Combine(Ablage, "fifa12.txt");
    public static readonly string BLOCKIERT = L.T("The file disappeared right away. This is usually an antivirus program blocking it.", "Die Datei ist gleich wieder verschwunden. Meist blockiert das ein Virenschutz.");

    public static byte[] Teil(string name) { using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream(name)) { var b = new byte[s.Length]; for (int n = 0, k; n < b.Length && (k = s.Read(b, n, b.Length - n)) > 0; n += k) { } return b; } }
    static string Pfad(string n) { return Path.Combine(Ordner, n); }
    static bool Unsere(string p) { return File.Exists(p) && Encoding.ASCII.GetString(File.ReadAllBytes(p)).Contains("FIFA12-Online-Patch"); }
    static string Aus(string text, string was) { var m = Regex.Match(text, "(?m)^" + was + "=(.*?)\r?$"); return m.Success ? m.Groups[1].Value : ""; }
    static string Wert(string was) { return Aus(Encoding.UTF8.GetString(Teil("einladung")), was); }

    public static string Suche() { return Eingetragen() ?? (File.Exists(Gezeigt) && File.Exists(Path.Combine(File.ReadAllText(Gezeigt), "fifa.exe")) ? File.ReadAllText(Gezeigt) : null); }
    public static void Zeig(string ordner) { Directory.CreateDirectory(Ablage); File.WriteAllText(Gezeigt, ordner); Ordner = ordner; }      // von Hand gezeigt, weil nicht eingetragen
    static string Eingetragen()
    {
#if TEST
        return Environment.GetEnvironmentVariable("FIFA12_TEST");
#else
        foreach (var s in new[] { RegistryView.Registry32, RegistryView.Registry64 })
            using (var b = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, s))
            using (var k = b.OpenSubKey(@"SOFTWARE\EA Sports\FIFA 12"))
            {
                var d = k == null ? null : k.GetValue("Install Dir") as string;
                if (d != null && File.Exists(Path.Combine(d, @"Game\fifa.exe"))) return Path.Combine(d, "Game");
            }
        return null;
#endif
    }
    public static bool Drin { get { return Ordner != null && Unsere(Pfad(DLL)); } }
    public static bool Gleich { get { return Drin && File.ReadAllBytes(Pfad(DLL)).SequenceEqual(Teil("dll")); } }      // genau die Datei aus diesem Patcher
    public static bool Laeuft { get { return Wm.Laeuft || Ordner != null && Process.GetProcessesByName("fifa").Any(p => { try { return p.MainModule.FileName.StartsWith(Ordner, StringComparison.OrdinalIgnoreCase); } catch { return true; } }); } }
    // wer auf diesem PC angemeldet ist, auch wenn gerade nicht gepatcht ist; "" = niemand
    public static string Name { get { return File.Exists(Konto) ? Aus(File.ReadAllText(Konto), "name") : File.Exists(Ruht) ? Aus(File.ReadAllText(Ruht), "name") : ""; } }
    public static string Marke { get { return File.Exists(Konto) ? Aus(File.ReadAllText(Konto), "marke") : File.Exists(Ruht) ? Aus(File.ReadAllText(Ruht), "marke") : ""; } }
    // eingespielte Version, "" = Original. Vor 1.01 gab es nur das Konto
    public static string Version { get { var v = File.Exists(Schalter) ? Aus(File.ReadAllText(Schalter), "version") : ""; return v != "" ? v : File.Exists(Schalter) || File.Exists(Konto) || Drin ? "1.0" : ""; } }
    public static bool Fertig { get { return Version == VERSION && File.Exists(Konto) && File.ReadAllText(Konto) == Frisch() && (Ordner == null || Gleich) && Wm.Aktuell && Haus.Aktuell; } }
    // konto.ini mit Adresse und Einladungscode aus diesem Patcher: nach einem Umzug des Servers genuegt es, neu zu patchen
    static string Frisch() { var t = File.ReadAllText(Konto); foreach (var w in new[] { "code", "port", "adressen" }) t = Regex.Replace(t, "(?m)^" + w + "=.*?(\r?)$", m => w + "=" + Wert(w) + m.Groups[1].Value); return t; }
    public static string Neuigkeiten { get { return Encoding.UTF8.GetString(Teil(L.De ? "neuigkeiten" : "news")).TrimStart('\uFEFF').Replace("\r", ""); } }

    public static void An()
    {
        Wm.An();
        if (!File.Exists(Konto) && File.Exists(Ruht)) File.Move(Ruht, Konto);
        File.WriteAllText(Konto, Frisch(), new UTF8Encoding(false));
        File.WriteAllText(Schalter + ".neu", "[patch]\r\nversion=" + VERSION + "\r\n" + FUNKTIONEN, Encoding.ASCII);
        if (File.Exists(Schalter)) File.Replace(Schalter + ".neu", Schalter, null); else File.Move(Schalter + ".neu", Schalter);      // das Spiel liest nie eine halbe Datei
        if (Ordner == null) { Haus.Ein(); return; }
        if (File.Exists(Pfad(DLL)) && !Unsere(Pfad(DLL)) && !File.Exists(Pfad(FREMD))) File.Move(Pfad(DLL), Pfad(FREMD));      // ein anderer Mod: laeuft hinter unserem weiter
        File.WriteAllBytes(Pfad(DLL), Teil("dll"));
        if (!Drin) throw new IOException(BLOCKIERT);
        Haus.Ein();
    }
    // abmelden = auch die Anmeldung vergessen
    public static void Weg(bool abmelden)
    {
        Haus.Ruhe(); Wm.Weg();
        if (Ordner != null)
        {
            if (Unsere(Pfad(DLL))) File.Delete(Pfad(DLL));
            if (File.Exists(Pfad(FREMD)) && !File.Exists(Pfad(DLL))) File.Move(Pfad(FREMD), Pfad(DLL));
        }
        if (!Directory.Exists(Ablage)) return;
        File.Delete(Schalter); File.Delete(Schalter + ".neu");
        if (abmelden) { File.Delete(Konto); File.Delete(Ruht); File.Delete(Gezeigt); }
        else if (File.Exists(Konto)) { File.Delete(Ruht); File.Move(Konto, Ruht); }
        if (!Directory.EnumerateFileSystemEntries(Ablage).Any()) Directory.Delete(Ablage);
    }

    static bool Da(string a)      // ist der Server unter dieser Adresse zu erreichen? (im Heimnetz unter der ersten, von draussen unter der zweiten)
    {
        using (var c = new TcpClient()) try { var r = c.BeginConnect(a, int.Parse(Wert("port")), null, null); if (!r.AsyncWaitHandle.WaitOne(4000)) return false; c.EndConnect(r); return true; } catch (SocketException) { return false; }
    }

    // Anfrage an den eigenen Server, felder = Name, Wert, Name, Wert ... Antwort zeilenweise; wirft Absage mit dem Grund
    static string[] Frage(params string[] felder)
    {
        var text = Encoding.UTF8.GetBytes(string.Join("&", Enumerable.Range(0, felder.Length / 2).Select(i => felder[2 * i] + "=" + Uri.EscapeDataString(felder[2 * i + 1]))) + "&fassung=" + FASSUNG + L.T("&sprache=en", ""));
        ServicePointManager.Expect100Continue = false; ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072;      // TLS 1.2
        foreach (var a in Wert("adressen").Split(' ').Where(Da))
            try
            {
                var r = (HttpWebRequest)WebRequest.Create("https://" + a + ":" + Wert("port") + "/konto/" + Wert("code"));
                r.ServerCertificateValidationCallback = (o, z, k, e) => { using (var s = SHA256.Create()) return z != null && BitConverter.ToString(s.ComputeHash(z.GetRawCertData())).Replace("-", "").ToLower() == Wert("pin"); };
                r.Method = "POST"; r.Proxy = null; r.Timeout = r.ReadWriteTimeout = 30000; r.AllowAutoRedirect = false; r.KeepAlive = false; r.ContentType = "application/x-www-form-urlencoded"; r.ContentLength = text.Length;
                using (var s = r.GetRequestStream()) s.Write(text, 0, text.Length);
                string[] w; using (var x = r.GetResponse()) using (var s = new StreamReader(x.GetResponseStream(), Encoding.UTF8)) w = s.ReadToEnd().Split('\n');
                if (w[0] == "nein" && w.Length > 1) throw new Absage(w[1]);
                if (w[0] == "weiter" && w.Length == 2 || w[0] == "ok" && w.Length == 4 || w[0] == "stand" && w.Length == 2 || w[0] == "abgemeldet") return w;
            }
            catch (WebException) { }
        throw new Absage(L.T("The server is not responding right now. Please try again later.", "Der Server antwortet gerade nicht. Versuch es später noch einmal."));
    }
    // Gilt die Anmeldung auf diesem PC noch? merken: den Namen uebernehmen, den der Server jetzt kennt (beide Spiele muessen ihn genau so nennen). Wirft Absage, wenn der Server nicht antwortet
    public static bool Gilt(bool merken)
    {
        var p = File.Exists(Konto) ? Konto : Ruht; var t = File.ReadAllText(p); var w = Frage("was", "stand", "marke", Aus(t, "marke")); if (w[0] != "stand") return false;
        if (merken && Aus(t, "name") != w[1]) File.WriteAllText(p, Regex.Replace(t, "(?m)^name=.*?(\r?)$", m => "name=" + w[1] + m.Groups[1].Value), new UTF8Encoding(false));
        return true;
    }

    // --- Anmelden mit Discord: der Browser zeigt die Zustimmung und kommt mit einem Schein hierher zurueck, zu keinem anderen PC
    static readonly string UNKLAR = L.T("Unexpected answer from the server. Download the latest version from bringbackgaming.com.", "Der Server antwortet nicht wie erwartet. Lade die neueste Version von bringbackgaming.com.");
    const int HAFEN = 42180;      // dieselbe Adresse steht in fifa_anmeldung.py (RUECK) und in der Discord-Anwendung unter Redirects
    static string Kurz(byte[] b) { return Convert.ToBase64String(b).TrimEnd('=').Replace('+', '-').Replace('/', '_'); }
    static string Zufall() { var b = new byte[32]; using (var r = new RNGCryptoServiceProvider()) r.GetBytes(b); return Kurz(b); }

    // false = der Spieler hat abgebrochen
    public static bool Melde(Func<bool> weiter)
    {
        string zeichen = Zufall(), beweis = Zufall(), aufgabe, schein; using (var s = SHA256.Create()) aufgabe = Kurz(s.ComputeHash(Encoding.ASCII.GetBytes(beweis)));
        var ohr = new TcpListener(IPAddress.Loopback, HAFEN) { ExclusiveAddressUse = true };
        try { ohr.Start(); } catch (SocketException) { throw new Absage(L.T("Another program is using port " + HAFEN + ". Restart your PC and try again.", "Ein anderes Programm belegt den Anschluss " + HAFEN + ". Starte den PC neu und versuch es noch einmal.")); }
        try
        {
            var seite = Frage("was", "discord", "zeichen", zeichen, "aufgabe", aufgabe)[1];
#if TEST
            Browser(seite);
#else
            if (!seite.StartsWith("https://discord.com/")) throw new Absage(UNKLAR);
            Oeffne(seite);
#endif
            schein = Warte(ohr, zeichen, weiter);
        }
        finally { ohr.Stop(); }
        if (schein == null) return false;
        var z = Frage("was", "discord-fertig", "schein", schein, "beweis", beweis);
        if (z.Length != 4) throw new Absage(UNKLAR);
        Directory.CreateDirectory(Ablage);
        File.WriteAllText(Konto, "[online]\r\nname=" + z[3] + "\r\nnummer=" + z[2] + "\r\nmarke=" + z[1] + "\r\ncode=" + Wert("code") + "\r\nport=" + Wert("port") + "\r\nadressen=" + Wert("adressen") + "\r\n", new UTF8Encoding(false));
        File.Delete(Ruht); return true;
    }
    [DllImport("user32.dll")] static extern bool AllowSetForegroundWindow(int wer);
    // Dieses Programm laeuft als Administrator, der Browser soll das nicht und auch zum angemeldeten Benutzer gehoeren: den Desktop darum bitten, erst wenn das nicht geht selbst oeffnen
    public static void Oeffne(string was, string mit = "")
    {
        AllowSetForegroundWindow(-1);
        try
        {
            dynamic alle = Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("9BA05972-F6A8-11CF-A442-00A0C90A8F39"))); object ort = 0, nichts = null; int fenster;      // ShellWindows
            dynamic desktop = alle.FindWindowSW(ref ort, ref nichts, 8, out fenster, 1); desktop.Document.Application.ShellExecute(was, mit, "", "open", 1); return;
        }
        catch (Exception) { }
        if (mit != "") return;      // die Wache startet dann beim naechsten Anmelden an Windows
        try { Process.Start(was); } catch (System.ComponentModel.Win32Exception) { throw new Absage(L.T("Your browser could not be opened. Set a default browser in Windows.", "Der Browser ließ sich nicht öffnen. Leg in Windows einen Standardbrowser fest.")); }
    }
    static string Warte(TcpListener ohr, string zeichen, Func<bool> weiter)
    {
        for (var bis = DateTime.UtcNow.AddMinutes(5); DateTime.UtcNow < bis;)
        {
            if (!weiter()) return null;
            if (!ohr.Pending()) { Thread.Sleep(30); continue; }
            using (var c = ohr.AcceptTcpClient())
                try
                {
                    c.ReceiveTimeout = c.SendTimeout = 1000; var s = c.GetStream(); var b = new byte[8192]; int n = 0, k; var t = "";      // Browser oeffnen auch Verbindungen auf Vorrat, die stumm bleiben
                    while (n < b.Length && !t.Contains("\r\n\r\n") && (k = s.Read(b, n, b.Length - n)) > 0) t = Encoding.ASCII.GetString(b, 0, n += k);
                    var m = Regex.Match(t, @"^GET /\?(\S+) HTTP/1"); var f = m.Groups[1].Value.Split('&').Select(x => x.Split(new[] { '=' }, 2)).Where(x => x.Length == 2).GroupBy(x => x[0]).ToDictionary(x => x.Key, x => Uri.UnescapeDataString(x.First()[1].Replace('+', ' ')));
                    string wert; var gut = f.TryGetValue("state", out wert) && wert == zeichen && (f.ContainsKey("code") || f.ContainsKey("error")); var ja = gut && f.ContainsKey("code");
                    var html = Encoding.UTF8.GetBytes("<!doctype html><html lang=" + L.T("en", "de") + "><meta charset=utf-8><title>Bring Back Gaming</title><body style=\"font:18px 'Segoe UI',sans-serif;background:#0b1014;color:#95a5b0;text-align:center;margin-top:22vh\"><p style=\"color:#ffb52e;font-weight:600\">Bring Back Gaming</p><h1 style=\"color:#edf2f4;font-size:44px;margin:.2em\">" + (ja ? L.T("You're in", "Geschafft") : gut ? L.T("Not logged in", "Nicht angemeldet") : L.T("Nothing to do here", "Hier geht es nicht weiter")) + "</h1><p>" + (gut ? L.T("Close this tab and go back to the program.", "Schließ diesen Tab. Weiter geht es im Programm.") : L.T("Start again in the program.", "Fang im Programm noch einmal an.")) + "</p>");
                    var kopf = Encoding.ASCII.GetBytes("HTTP/1.1 " + (gut ? "200 OK" : "404 Not Found") + "\r\nContent-Type: text/html; charset=utf-8\r\nCache-Control: no-store\r\nReferrer-Policy: no-referrer\r\nConnection: close\r\nContent-Length: " + html.Length + "\r\n\r\n");
                    s.Write(kopf, 0, kopf.Length); s.Write(html, 0, html.Length);
                    if (ja) return f["code"];
                    if (gut) throw new Absage(L.T("You did not approve the login on Discord. It does not work without a Discord account.", "Bei Discord wurde nicht zugestimmt. Ohne Discord-Konto geht es nicht."));
                }
                catch (IOException) { }
        }
        throw new Absage(L.T("No answer from Discord. Please try again.", "Von Discord kam keine Antwort. Versuch es noch einmal."));
    }
#if TEST
    static void Browser(string seite)      // spielt den Browser; FIFA12_BROWSER=zu: der Spieler tut dort nichts, echt: wirklich oeffnen
    {
        var wie = Environment.GetEnvironmentVariable("FIFA12_BROWSER"); if (wie == "zu") return; if (wie == "echt") { Oeffne(seite); return; }
        new Thread(() => { try { using (var w = new WebClient { Encoding = Encoding.UTF8, Proxy = null }) { try { w.DownloadString("http://127.0.0.1:" + HAFEN + "/?code=fremd&state=falsch"); } catch (WebException) { } File.WriteAllText(Environment.GetEnvironmentVariable("FIFA12_ERGEBNIS") + ".html", w.DownloadString(seite)); } } catch (Exception e) { File.WriteAllText(Environment.GetEnvironmentVariable("FIFA12_ERGEBNIS") + ".html", "" + e); } }) { IsBackground = true }.Start();
    }
#endif
}

// Das oeffentliche Programm enthaelt keine Dateien von FIFA WM 2010 (Dabei = false): es sucht das Spiel nur, schaltet seine Aenderungen ueber funktionen.ini und meldet es an; seine Dateien fasst es nicht an.
// Mit wm2010.paket gebaut (bauen.py privat <Paket>, nie veroeffentlichen) bringt es das Spiel mit. Ist das Spiel dann schon auf dem PC, werden seine Programmdateien ersetzt und die bisherigen
// als *.original daneben gelegt. Sonst wird es unter Programme eingerichtet, mit Symbol auf dem Desktop und im Startmenue. Unpatchen nimmt beides zurueck, Spielstaende bleiben immer.
static class Wm
{
    const string EXE = "fifawc10.exe", ORIGINAL = ".original", ALT = ".alt", NEU = ".neu", MERKER = "eingerichtet von FIFA Online.txt", KENNUNG = "FIFA World Cup 2010 Recompiled DE";      // nur in der deutschen Fassung
    public static readonly bool Dabei = Assembly.GetExecutingAssembly().GetManifestResourceNames().Contains("wm2010");
    public static volatile bool Alt;                  // die Spieldateien haben nicht die Fassung, die der Server verlangt
    public static volatile bool Bereit, Aktuell;      // gesucht und geprueft; alle Programmdateien sind die aus diesem Patcher
    public static volatile string Ordner;             // null = auf diesem PC noch nicht eingerichtet
    static readonly string Gemerkt = Path.Combine(Patch.Ablage, "wm2010.txt");      // erste Zeile der Ordner, danach die Dateien, die es dort vorher nicht gab
    static string[] Zettel { get { return File.Exists(Gemerkt) ? File.ReadAllLines(Gemerkt) : new string[0]; } }
    static HashSet<string> Dazu { get { var z = Zettel; return new HashSet<string>(z.Length > 0 && z[0] == Ordner ? z.Skip(1).Where(x => liste.Value.ContainsKey(x) && Programm(x)) : new string[0]); } }
#if TEST
    static readonly string Neu = Environment.GetEnvironmentVariable("FIFA_WM_NEU"); static readonly string[] Symbole = { Environment.GetEnvironmentVariable("FIFA_WM_SYMBOL") };
    static IEnumerable<string> Laufwerke { get { return new[] { Environment.GetEnvironmentVariable("FIFA_WM_SUCHE") }; } }
#else
    static readonly string Neu = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "FIFA WM 2010");
    static readonly string[] Symbole = new[] { Environment.SpecialFolder.CommonDesktopDirectory, Environment.SpecialFolder.CommonPrograms }.Select(x => Path.Combine(Environment.GetFolderPath(x), "FIFA WM 2010.lnk")).ToArray();
    static IEnumerable<string> Laufwerke { get { return DriveInfo.GetDrives().Where(x => x.DriveType == DriveType.Fixed && x.IsReady).Select(x => x.Name); } }
#endif
    static readonly HashSet<string> AUSSER = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "Windows", "Windows.old", "$Recycle.Bin", "System Volume Information", "ProgramData", "AppData", "WindowsApps", "Recovery", "node_modules", ".git" };

    static ZipArchive Paket() { return new ZipArchive(Assembly.GetExecutingAssembly().GetManifestResourceStream("wm2010"), ZipArchiveMode.Read); }
    // Name im Paket -> SHA-256
    static readonly Lazy<Dictionary<string, string>> liste = new Lazy<Dictionary<string, string>>(() => { if (!Dabei) return new Dictionary<string, string>(); using (var z = Paket()) using (var r = new StreamReader(z.GetEntry("dateien.txt").Open(), Encoding.UTF8)) return r.ReadToEnd().Split('\n').Where(x => x.Length > 66).ToDictionary(x => x.Substring(66), x => x.Substring(0, 64)); });
    static bool Programm(string name) { return name.EndsWith(".exe") || name.EndsWith(".dll"); }
    static string Pfad(string ordner, string name) { return Path.Combine(ordner, name.Replace('/', '\\')); }
    static bool Stimmt(string p, string summe)
    {
        if (!File.Exists(p)) return false;
        using (var h = new SHA256Cng()) using (var s = new FileStream(p, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, 1 << 20)) return BitConverter.ToString(h.ComputeHash(s)).Replace("-", "").ToLower() == summe;
    }
    static bool Ist(string o) { return File.Exists(Path.Combine(o, EXE)) && Encoding.ASCII.GetString(File.ReadAllBytes(Path.Combine(o, EXE))).Contains(KENNUNG); }
    static bool Eigen { get { return Ordner != null && File.Exists(Path.Combine(Ordner, MERKER)); } }      // vom Patcher eingerichtet
    public static bool Laeuft
    {
        get
        {
            var o = Ordner; if (o == null) return false; o = o.TrimEnd('\\') + "\\";
            return new[] { "fifawc10", "Launcher" }.Any(n => Process.GetProcessesByName(n).Any(p => { try { return p.MainModule.FileName.StartsWith(o, StringComparison.OrdinalIgnoreCase); } catch { return false; } }));
        }
    }

    // einmal beim Start, nebenher. Gibt es das Spiel mehrmals, gilt das zuletzt gespielte
    public static void Suche()
    {
        try
        {
            var g = Zettel.FirstOrDefault() ?? "";
            Ordner = g != "" && Ist(g) ? g : Ist(Neu) ? Neu : Kopien().OrderByDescending(Zuletzt).FirstOrDefault(); Pruefe();
        }
        catch (Exception) { }
        finally { Bereit = true; }
    }
    static void Pruefe() { var o = Ordner; Alt = o != null && Fassung(Path.Combine(o, "fifawc10_fifadllzf.dll")) != Patch.FASSUNG; if (!Dabei) { Aktuell = true; return; } Aktuell = o != null && liste.Value.Where(x => Programm(x.Key)).All(x => Stimmt(Pfad(o, x.Key), x.Value)); }
    // die Zahl aus "GET /frei/%s/%s/%s/%s/1.03 HTTP" in der Spieldatei (fifa_online.h), "" = keine
    static string Fassung(string p)
    {
        const string VOR = "/frei/%s/%s/%s/%s/"; const int UEBER = 64; if (!File.Exists(p)) return ""; var b = new byte[(1 << 22) + UEBER]; int da = 0;
        using (var s = new FileStream(p, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            for (int n; (n = s.Read(b, da, b.Length - da)) > 0;)
            {
                da += n; var t = Encoding.GetEncoding(28591).GetString(b, 0, da); var i = t.IndexOf(VOR, StringComparison.Ordinal);
                if (i >= 0 && i + VOR.Length + 12 < da) return Regex.Match(t.Substring(i + VOR.Length, 12), @"^[0-9.]+").Value;
                var rest = Math.Min(UEBER, da); Buffer.BlockCopy(b, da - rest, b, 0, rest); da = rest;
            }
        return "";
    }
    static DateTime Zuletzt(string o) { var t = Path.Combine(o, @"userdata\fifawc10.toml"); return File.Exists(t) ? File.GetLastWriteTimeUtc(t) : File.GetCreationTimeUtc(Path.Combine(o, EXE)); }
    static IEnumerable<string> Kopien()
    {
        var reihe = new Queue<KeyValuePair<string, int>>(Laufwerke.Select(x => new KeyValuePair<string, int>(x, 0)));
        for (var bis = DateTime.UtcNow.AddMinutes(1); reihe.Count > 0 && DateTime.UtcNow < bis;)
        {
            var o = reihe.Dequeue(); if (File.Exists(Path.Combine(o.Key, EXE))) { if (Ist(o.Key)) yield return o.Key; continue; }
            if (o.Value == 6) continue;
            DirectoryInfo[] drin; try { drin = new DirectoryInfo(o.Key).GetDirectories(); } catch (UnauthorizedAccessException) { continue; } catch (IOException) { continue; }
            foreach (var d in drin) if ((d.Attributes & FileAttributes.ReparsePoint) == 0 && !AUSSER.Contains(d.Name)) reihe.Enqueue(new KeyValuePair<string, int>(d.FullName, o.Value + 1));
        }
    }

    // erst alles daneben legen und pruefen, dann umbenennen. Geht etwas schief, ist danach alles wie vorher
    public static void An()
    {
        if (!Dabei) return;
        var neu = Ordner == null; var ziel = Ordner ?? Neu; var eigen = neu || Eigen; var war = Directory.Exists(ziel); var dazu = Dazu; var offen = new List<string>(); var zurueck = new Stack<Action>();
        try
        {
            using (var z = Paket())
                foreach (var d in liste.Value.Where(x => eigen || Programm(x.Key)))
                {
                    var p = Pfad(ziel, d.Key); if (Stimmt(p, d.Value)) continue;
                    Directory.CreateDirectory(Path.GetDirectoryName(p)); offen.Add(p); if (!eigen && !File.Exists(p) && !File.Exists(p + ORIGINAL)) dazu.Add(d.Key);
                    using (var von = z.GetEntry(d.Key).Open()) using (var nach = File.Create(p + NEU)) von.CopyTo(nach, 1 << 20);
                    if (!Stimmt(p + NEU, d.Value)) throw new IOException(Patch.BLOCKIERT);
                }
            foreach (var p in offen)
            {
                var alt = p + (eigen || File.Exists(p + ORIGINAL) || dazu.Any(x => Pfad(ziel, x) == p) ? ALT : ORIGINAL);
                if (File.Exists(p)) { File.Delete(alt); File.Move(p, alt); zurueck.Push(() => File.Move(alt, p)); }
                File.Move(p + NEU, p); zurueck.Push(() => File.Delete(p));
            }
            if (offen.Any(p => !File.Exists(p))) throw new IOException(Patch.BLOCKIERT);
            if (neu)
            {
                foreach (var y in Symbole) { zurueck.Push(() => File.Delete(y)); Verknuepfe(y, Path.Combine(ziel, "Launcher.exe")); }
                File.WriteAllText(Path.Combine(ziel, MERKER), "Bring Back Gaming hat diesen Ordner angelegt. Unpatchen entfernt ihn wieder, deine Spielstände bleiben.\r\n", Encoding.UTF8);
            }
            File.WriteAllText(Gemerkt, string.Join("\r\n", new[] { ziel }.Concat(dazu)), new UTF8Encoding(false));
        }
        catch (Exception)
        {
            foreach (var w in zurueck) try { w(); } catch (Exception) { }
            foreach (var p in offen) try { File.Delete(p + NEU); } catch (Exception) { }
            if (!war) try { Directory.Delete(ziel, true); } catch (Exception) { }
            throw;
        }
        foreach (var p in offen) try { File.Delete(p + ALT); } catch (Exception) { }
        Ordner = ziel; Aktuell = true; Alt = false;
    }
    public static void Verknuepfe(string wo, string exe)
    {
        dynamic s = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell")), l = s.CreateShortcut(wo); l.TargetPath = exe; l.WorkingDirectory = Path.GetDirectoryName(exe); l.Save();
    }
    public static void Weg()
    {
        var o = Ordner; if (o == null || !Dabei) return;
        if (Eigen)
        {
            foreach (var y in Symbole) File.Delete(y);
            foreach (var n in liste.Value.Keys) if (Directory.Exists(Path.GetDirectoryName(Pfad(o, n)))) File.Delete(Pfad(o, n));
            File.Delete(Path.Combine(o, MERKER));
            foreach (var d in liste.Value.Keys.Select(n => Path.GetDirectoryName(Pfad(o, n))).Distinct().OrderByDescending(x => x.Length)) if (Directory.Exists(d) && !Directory.EnumerateFileSystemEntries(d).Any()) Directory.Delete(d);
            Ordner = null;
        }
        else
        {
            foreach (var n in Dazu) File.Delete(Pfad(o, n));
            foreach (var p in liste.Value.Keys.Where(Programm).Select(n => Pfad(o, n)).Where(p => File.Exists(p + ORIGINAL))) { File.Delete(p); File.Move(p + ORIGINAL, p); }
        }
        if (File.Exists(Gemerkt)) File.Delete(Gemerkt);
        Pruefe();
    }
}
