// Bring Back Gaming : einmal anmelden und patchen, danach sitzt das Programm unten rechts neben der Uhr und meldet sich nur, wenn es etwas zu tun gibt.
//   BringBackGaming.exe               Fenster (fragt nach Administratorrechten, weil es in Spielordner schreibt)
//   BringBackGaming.exe --tray        neben der Uhr, ohne besondere Rechte; startet mit Windows (Klasse Wache)
//   BringBackGaming.exe --patch | --update | --unpatch | --remove    Fenster, das gleich loslegt; so rufen Wache, Aktualisierung und Windows es auf
// Dateien: spiele.cs (Patchen, Anmelden, FIFA WM 2010), haus.cs (Installieren, Aktualisieren, neben der Uhr), fenster.cs (Aussehen), diese hier (Start). Gebaut von bauen.py, C# 5.
// Zwei Nummern: VERSION ist dieses Programm. FASSUNG ist die der Spieldateien (dinput8.dll, FIFA WM 2010), nur sie prueft der Server; gleich FASSUNG in fifa_konten.py.
using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Principal;
using System.Threading;
using System.Windows.Forms;

[assembly: AssemblyTitle("Bring Back Gaming")]
[assembly: AssemblyProduct("Bring Back Gaming")]
[assembly: AssemblyDescription("Bring Back Gaming")]
[assembly: AssemblyCompany("Bring Back Gaming")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyFileVersion(Patch.VERSION)]
[assembly: AssemblyInformationalVersion(Patch.VERSION)]

class Absage : Exception { public Absage(string t) : base(t) { } }

static class L      // Englisch, auf einem deutschen Windows Deutsch
{
#if TEST
    public static readonly bool De = Environment.GetEnvironmentVariable("BBG_SPRACHE") != "en";
#else
    public static readonly bool De = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "de";
#endif
    public static string T(string en, string de) { return De ? de : en; }
    public static string Wm { get { return T("2010 FIFA World Cup", "FIFA WM 2010"); } }
}

static class Programm
{
    public const string NAME = "Bring Back Gaming";
    static bool Admin { get { using (var i = WindowsIdentity.GetCurrent()) return new WindowsPrincipal(i).IsInRole(WindowsBuiltInRole.Administrator); } }

    [STAThread]
    static int Main(string[] a)
    {
        Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
        var was = a.FirstOrDefault() ?? "";
#if TEST
        try
        {
            if (was == "--tray") { File.WriteAllText(Environment.GetEnvironmentVariable("FIFA12_ERGEBNIS"), Wache.Probe(a.Skip(1).ToArray())); return 0; }
            if (was == "--remove") { Patch.Ordner = Patch.Suche(); Wm.Suche(); Patch.Weg(true); Haus.Weg(); File.WriteAllText(Environment.GetEnvironmentVariable("FIFA12_ERGEBNIS"), "ok entfernt"); return 0; }
            if (was == "--patch") a = new[] { was };
            using (var f = new Fenster())
            {
                var bild = Environment.GetEnvironmentVariable("FIFA12_BILD"); var ok = false; var i = 0;
                foreach (var teil in string.Join("\n", a).Split(new[] { "\n+\n" }, StringSplitOptions.None)) { ok = f.Druck(teil.Split('\n')); if (bild != null) f.Bild(bild + (i++ == 0 ? "" : "-" + i) + ".png"); }
                File.WriteAllText(Environment.GetEnvironmentVariable("FIFA12_ERGEBNIS"), (ok ? "ok " : "nein ") + f.Letzte + " [" + f.Zeilen + "] v" + Patch.VERSION);
            }
        }
        catch (Exception e) { File.WriteAllText(Environment.GetEnvironmentVariable("FIFA12_ERGEBNIS"), "Absturz " + e); }
        return 0;
#else
        bool neu;
        if (was == "--tray")
        {
            Wache w = null; using (new Mutex(true, "BringBackGaming-Wache", out neu)) if (neu) Application.Run(w = new Wache());
            if (w != null && w.Neustart) Process.Start(Haus.Exe, "--tray"); return 0;
        }
        if (!Admin)
        {
            try { Process.Start(new ProcessStartInfo(Application.ExecutablePath, string.Join(" ", a)) { Verb = "runas" }); return 0; }
            catch (System.ComponentModel.Win32Exception) { MessageBox.Show(L.T("Bring Back Gaming needs your permission to patch the games. Start it again and choose Yes.", "Bring Back Gaming braucht deine Zustimmung, um die Spiele zu patchen. Starte es noch einmal und wähle Ja."), NAME, MessageBoxButtons.OK, MessageBoxIcon.Information); return 1; }
        }
        using (var m = new Mutex(false, "FIFA-Online"))      // auch das alte FIFA-Online.exe benutzt diesen Namen
        {
            bool frei; try { frei = m.WaitOne(was == "" ? 0 : 15000); } catch (AbandonedMutexException) { frei = true; }
            if (!frei) { MessageBox.Show(L.T("The program is already open.", "Das Programm ist schon offen."), NAME); return 1; }
            if (was == "--remove") return Entferne();
            Application.Run(new Fenster(was)); return 0;
        }
#endif
    }
    static int Entferne()      // aus den Windows-Einstellungen unter Apps
    {
        if (MessageBox.Show(L.T("Remove Bring Back Gaming? Your games go back to the original. Your account and everything you earned online stay on the server.", "Bring Back Gaming entfernen? Deine Spiele sind danach wieder im Original. Dein Konto und alles, was du online erspielt hast, bleiben auf dem Server."), NAME, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return 1;
        try
        {
            Patch.Ordner = Patch.Suche(); Wm.Suche();
            if (Patch.Laeuft) { MessageBox.Show(Fenster.LAEUFT, NAME); return 1; }
            Patch.Weg(true); Haus.Weg(); MessageBox.Show(L.T("Bring Back Gaming has been removed.", "Bring Back Gaming ist entfernt."), NAME); return 0;
        }
        catch (Exception e) { MessageBox.Show(L.T("That did not work: ", "Das hat nicht geklappt: ") + e.Message, NAME, MessageBoxButtons.OK, MessageBoxIcon.Error); return 1; }
    }
}
