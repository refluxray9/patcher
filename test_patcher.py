"""BringBackGaming.exe von Anfang bis Ende gegen den echten Server mit nachgestelltem Discord. Oeffnet Fenster, laeuft deshalb nur auf dem gaming-pc in der SSH-Sitzung: test_patcher.sh"""
import functools, hashlib, http.server, json, os, pathlib, re, shutil, socket, ssl, subprocess, sys, threading, time, winreg
if os.environ.get('COMPUTERNAME') != 'GAMING-SERVER': sys.exit('FEHLER: laeuft nur auf dem gaming-pc (test_patcher.sh).')
W = os.path.dirname(os.path.abspath(__file__)); SRV = os.path.abspath(os.path.join(W, '..', '..', 'fifa-online-server')); T = os.path.join(W, 'test_pg'); BILD = os.path.join(W, 'test_bilder'); sys.path[:0] = [SRV, W]
shutil.rmtree(T, ignore_errors=True); G = T + r'\Game'; os.makedirs(G); os.makedirs(BILD, exist_ok=True); CODE = 'testcode-testcode-123456'; os.environ['FIFA_DB'] = T + r'\fifa.db'; os.chdir(SRV)
import fifa_db, fifa_konten as n, bauen, test_dcserver as dc
fehler = 0
def soll(was, ok, info=''):
    global fehler; fehler += not ok; print('ok     ' if ok else 'FALSCH ', was, '' if ok else info, flush=True)
def lege(ordner, dateien):
    for name, b in dateien.items(): os.makedirs(os.path.dirname(os.path.join(ordner, name)), exist_ok=True); open(os.path.join(ordner, name), 'wb').write(b)
def baum(ordner): return {os.path.relpath(os.path.join(w, x), ordner): open(os.path.join(w, x), 'rb').read() for w, _, nn in os.walk(ordner) for x in nn}
json.dump({'lan': '127.0.0.2', 'eingang': 0, 'blaze': 53742, 'http': 53781, 'code': CODE}, open(T + r'\netz.json', 'w')); fifa_db.konten_einlesen({'1000': {'name': 'Alex', 'von': '127.0.0.1', 'discord': '1' * 18}})
pem = open('test_zertifikat.pem').read(); PIN = hashlib.sha256(ssl.PEM_cert_to_DER_cert(pem[pem.index('-----BEGIN CERT'):])).hexdigest()
# --- bauen: Testfassung, eine neuere und eine aeltere, eigener Testschluessel
P, NEU, ALT, HAUS, NETZ = T + r'\BringBackGaming.exe', T + r'\neu.exe', T + r'\alt.exe', T + r'\Programme\Bring Back Gaming', T + r'\netz'; os.makedirs(NETZ); EXE = HAUS + r'\BringBackGaming.exe'; V = bauen.version()[0]; HOCH = '%s.%02d' % (V.split('.')[0], int(V.split('.')[1]) + 1)
open(T + r'\e.txt', 'w').write('code=%s\nport=53781\nadressen=127.0.0.2\npin=%s\n' % (CODE, PIN)); GEH, OFFEN = pathlib.Path(T, 'geheim', 'g.xml'), pathlib.Path(T, 'offen.xml'); bauen.schluessel(GEH, OFFEN); FREMD = pathlib.Path(T, 'fremd', 'g.xml'); bauen.schluessel(FREMD, pathlib.Path(T, 'fremd.xml'))
q = pathlib.Path(W, 'spiele.cs'); text = q.read_text(encoding='utf-8'); bauen.bauen(P, T + r'\e.txt', OFFEN, True)
try:
    for z, v in ((NEU, HOCH), (ALT, '1.01')): q.write_text(text.replace('VERSION = "%s"' % V, 'VERSION = "%s"' % v), encoding='utf-8', newline='\n'); bauen.bauen(z, T + r'\e.txt', OFFEN, True)
finally: q.write_text(text, encoding='utf-8', newline='\n')
class Still(http.server.SimpleHTTPRequestHandler):
    def log_message(s, *_): pass
    def do_GET(s): return s.send_error(401) if s.path.endswith('.exe') and not n.wer(s.headers.get('X-BBG-Marke', '')) else super().do_GET()      # wie nginx mit /konto/darf
web = http.server.ThreadingHTTPServer(('127.0.0.1', 0), functools.partial(Still, directory=NETZ)); threading.Thread(target=web.serve_forever, daemon=True).start()
def stelle(exe, v, geheim=GEH, inhalt=None, aendern=lambda b: b): open(NETZ + r'\version.txt', 'wb').write(aendern(bauen.versionsdatei(exe, v, geheim))); open(NETZ + r'\BringBackGaming-%s.exe' % v, 'wb').write(inhalt or open(exe, 'rb').read())
# --- Spiele in klein
open(T + r'\s.cs', 'w').write('class S{static void Main(){System.Threading.Thread.Sleep(3000);}}'); subprocess.run([bauen.CSC, '/nologo', '/out:' + T + r'\s.exe', T + r'\s.cs'], check=True, capture_output=True); SCHLAF = open(T + r'\s.exe', 'rb').read(); shutil.copy(T + r'\s.exe', G + r'\fifa.exe')
PLATTE = T + r'\platte'; WM = PLATTE + r'\Spiele\FIFA WM 2010'; DLL = 'fifawc10_fifadllzf.dll'; STAND = lambda v: b'x' * 5000000 + b'GET /frei/%s/%s/%s/%s/' + v + b' HTTP/1.1' + b'y' * 100
WMDATEIEN = {'fifawc10.exe': SCHLAF + b'FIFA World Cup 2010 Recompiled DE', DLL: STAND(n.FASSUNG.encode()), 'Launcher.exe': b'Launcher', 'userdata\\saves\\stand': b'mein Spielstand'}; lege(WM, WMDATEIEN)
D = T + r'\daten'; A = D + r'\FIFA-Online'; INI = A + r'\konto.ini'; os.makedirs(D)
umg = dict(os.environ, FIFA12_TEST=G, FIFA12_ERGEBNIS=T + r'\ergebnis', ProgramData=D, TEMP=T, TMP=T, FIFA_WM_SUCHE=PLATTE, FIFA_WM_NEU=T + r'\nix', FIFA_WM_SYMBOL=T + r'\nix.lnk', BBG_HAUS=HAUS, BBG_SEITE='http://127.0.0.1:%d/' % web.server_port)
def patcher(*a, p=P, bild=None, en=False):
    if os.path.exists(T + r'\ergebnis'): os.remove(T + r'\ergebnis')
    subprocess.run([p, *a], env=dict(umg, BBG_SPRACHE='en' if en else 'de', **({'FIFA12_BILD': os.path.join(BILD, bild)} if bild else {})), timeout=60); return open(T + r'\ergebnis', encoding='utf-8').read()
def run():
    try:
        with winreg.OpenKey(winreg.HKEY_CURRENT_USER, r'Software\BBG-Test\Run') as k: return winreg.QueryValueEx(k, 'Bring Back Gaming')[0]
    except FileNotFoundError: return None
wache = lambda *a, **k: patcher('--tray', *a, **k); ablage = lambda: sorted(os.listdir(A)) if os.path.exists(A) else []; dateien = lambda: sorted(os.listdir(G)); FERTIG = '[FIFA 12: Version %s, FIFA WM 2010: Version %s] v%s' % (V, V, V); ORIGINAL = '[FIFA 12: Original, FIFA WM 2010: Original] v' + V
D_ = dc.Discord(); mal = lambda i, name: (str(5 * 10 ** 17 + i), 'nutzer%d' % i, name); MAX, TIM = mal(1, 'Max M'), mal(2, 'Tim')
def an(person, **k): D_.ich = person; return patcher('an', **k)
seite = lambda: open(T + r'\ergebnis.html', encoding='utf-8').read()
srv = subprocess.Popen([sys.executable, '-X', 'utf8', 'fifa12.py', '--redir-port', '53728', '--blaze-port', '53743', '--log', T + r'\server.log'], stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL, env=dict(os.environ, FIFA12_HTTP='53782', FIFA12_HEIM='127.0.0.1,127.0.0.2', FIFA12_NETZ=T + r'\netz.json', FIFA_ANMELDUNG=T + r'\anmeldung.json', FIFA_DISCORD_TEST=D_.url, FIFA12_ZERTIFIKAT='test_zertifikat.pem'))
try:
    for _ in range(60):
        try: socket.create_connection(('127.0.0.2', 53781), 1).close(); break
        except OSError: time.sleep(.2)
    r = patcher('stand', bild='start-de'); soll('Start', r.startswith('ok Der Browser öffnet sich') and r.endswith(ORIGINAL) and not ablage(), r); r = patcher('stand', bild='start-en', en=True); soll('Start auf Englisch', r.startswith('ok Your browser opens') and '2010 FIFA World Cup: Original' in r, r)
    r = an(MAX, en=True); soll('Servertext auf Englisch', r.startswith('nein Discord login is not set up') and not ablage() and run() is None, r); D_.zugang(T + r'\anmeldung.json')
    umg['FIFA12_BROWSER'] = 'zu'; r = patcher('abbrechen', bild='warten-de'); r2 = patcher('abbrechen', bild='warten-en', en=True); umg.pop('FIFA12_BROWSER'); soll('Abbrechen', r.startswith('ok Der Browser') and r2.startswith('ok Your browser') and not ablage(), r + r2)
    D_.nein = True; r = an(MAX, en=True); D_.nein = False; soll('nicht zugestimmt', r.startswith('nein You did not approve') and 'Not logged in' in seite() and not ablage(), r)
    r = an(MAX, bild='fertig-de'); soll('Anmelden und Patchen', r.startswith('ok Fertig, Max M. Starte deine Spiele') and r.endswith(FERTIG) and dateien() == ['dinput8.dll', 'fifa.exe'] and ablage() == ['funktionen.ini', 'konto.ini'], (r, dateien(), ablage())); soll('Browserseite', 'Geschafft' in seite(), seite())
    soll('eingerichtet und im Autostart', open(EXE, 'rb').read() == open(P, 'rb').read() and run() == '"%s" --tray' % EXE and os.path.exists(T + r'\Programme\Bring Back Gaming.lnk'), run()); soll('Spieldateien von FIFA WM 2010 nicht angefasst', baum(WM) == WMDATEIEN)
    r = patcher('stand', bild='alles-de'); r2 = patcher('stand', bild='alles-en', en=True); soll('Alles eingespielt', r.startswith('ok Alles eingespielt') and r2.startswith('ok Everything is in place'), r + r2)
    r = wache('bild', BILD + r'\wache-de.png', p=EXE); soll('neben der Uhr', r == 'Angemeldet als Max M|nichts Neues|gilt|Patch da|Autostart|20', r)       # noch keine version.txt: in 20 Minuten wieder
    stelle(P, V); r = wache(p=EXE); soll('Seite erreichbar, nichts Neues', r == 'Angemeldet als Max M|nichts Neues|gilt|Patch da|Autostart|360', r)
    # --- Reparatur, Umbenennung, abgemeldet
    os.remove(G + r'\dinput8.dll'); r = wache(p=EXE); soll('fehlender Patch faellt auf', '|Patch fehlt|' in r, r); r = patcher('--patch', p=EXE); soll('neu gepatcht', r.endswith(FERTIG) and 'dinput8.dll' in dateien(), r)
    n.aendere(1001, name='Maxi'); os.remove(A + r'\funktionen.ini'); r = patcher('patchen'); soll('neuer Name vom Server kommt an', r.startswith('ok Fertig, Maxi.') and '\nname=Maxi\n' in open(INI).read(), r)
    n.aendere(1001, marken=[]); r = wache(p=EXE); soll('abgelaufene Anmeldung faellt auf', '|abgemeldet|' in r, r); os.remove(A + r'\funktionen.ini'); r = patcher('patchen'); soll('dann fragt Patchen neu bei Discord', r.startswith('ok Fertig, Maxi.') and '|gilt|' in wache(p=EXE), r)
    # --- Aktualisieren
    for name, x in (('fremde Unterschrift', dict(geheim=FREMD)), ('veraenderte Angaben', dict(aendern=lambda b: b.replace(HOCH.encode(), HOCH[:-1].encode() + b'9'))), ('keine Unterschrift', dict(aendern=lambda b: b'\n' + b.split(b'\n', 1)[1])), ('Unsinn', dict(aendern=lambda b: b'<html>'))): stelle(NEU, HOCH, **x); r = wache(p=EXE); soll(name + ' zaehlt nicht', '|nichts Neues|' in r, r)
    stelle(ALT, '1.01'); r = wache(p=EXE); soll('aeltere Version zaehlt nicht', '|nichts Neues|' in r, r)
    vorher = open(EXE, 'rb').read(); stelle(NEU, HOCH, inhalt=b'MZ' + b'x' * (os.path.getsize(NEU) - 2)); r = patcher('update', p=EXE, en=True); soll('falsche Datei verworfen', r.startswith('nein The download was damaged') and open(EXE, 'rb').read() == vorher, r); stelle(NEU, HOCH, inhalt=b'x' * (os.path.getsize(NEU) + 9)); r = patcher('update', p=EXE); soll('zu grosse Datei verworfen', r.startswith('nein Das Herunterladen') and open(EXE, 'rb').read() == vorher, r)
    stelle(NEU, HOCH); r = wache('bild', BILD + r'\wache-update-en.png', p=EXE, en=True); soll('Update gemeldet', '|Install update ' + HOCH + '|' in r, r); patcher('stand', p=EXE, bild='update-de'); patcher('stand', p=EXE, bild='update-en', en=True)
    r = patcher('update', p=EXE); soll('Update eingespielt, die laufende Datei ersetzt', open(EXE, 'rb').read() == open(NEU, 'rb').read(), r); r = patcher('--patch', p=EXE); soll('neue Version patcht weiter', r.startswith('ok Fertig, Maxi.') and r.endswith('v' + HOCH) and 'version=' + HOCH in open(A + r'\funktionen.ini').read(), r); r = patcher('stand', p=EXE); soll('danach alles aktuell, Altes aufgeraeumt', r.startswith('ok Alles eingespielt') and os.listdir(HAUS) == ['BringBackGaming.exe'], (r, os.listdir(HAUS)))
    stelle(P, V)
    # --- zurueck
    shutil.copy(P, EXE); patcher('patchen'); r = patcher('unpatchen'); soll('Unpatchen', r.startswith('ok Die Spiele sind wieder') and r.endswith(ORIGINAL) and dateien() == ['fifa.exe'] and ablage() == ['konto-ruht.ini'] and run() is None and os.path.exists(EXE), (r, ablage(), run())); r = patcher('patchen'); soll('wieder Patchen ohne neue Anmeldung', r.endswith(FERTIG) and run() is not None, r)
    p = subprocess.Popen([G + r'\fifa.exe']); time.sleep(.6); r = patcher('unpatchen'); soll('waehrend FIFA laeuft nicht', r.startswith('nein FIFA läuft') and len(dateien()) == 2 and run() is not None, r); p.wait()
    lege(WM, {DLL: STAND(b'1.02')}); r = patcher('stand'); soll('alte WM-Dateien faellt auf', 'FIFA WM 2010: Spieldateien veraltet' in r, r); shutil.rmtree(WM); r = patcher('stand'); soll('ohne WM 2010', 'FIFA WM 2010: Nicht installiert' in r and r.startswith('ok Alles eingespielt'), r)
    r = patcher('abmelden'); soll('Abmelden', r.startswith('ok Abgemeldet') and [x for w, oo, nn in os.walk(D) for x in nn or oo if os.path.relpath(os.path.join(w, x), D) not in ('Microsoft', r'Microsoft\Windows', r'Microsoft\Windows\Caches')] == [] and dateien() == ['fifa.exe'], (r, [os.path.relpath(os.path.join(w, x), D) for w, oo, nn in os.walk(D) for x in nn or oo])); umg.pop('FIFA12_TEST'); r = an(TIM); soll('kein Spiel da', r.startswith('nein Du bist angemeldet, aber keines'), r); umg['FIFA12_TEST'] = G; r = patcher('patchen'); soll('spaeter gefunden', r.startswith('ok Fertig, Tim. Starte FIFA 12'), r)
    def apps():
        try: winreg.OpenKey(winreg.HKEY_CURRENT_USER, r'Software\BBG-Test\Uninstall\BringBackGaming').Close(); return True
        except FileNotFoundError: return False
    da = apps() and run() is not None and os.path.exists(os.path.dirname(HAUS) + r'\Bring Back Gaming.lnk'); r = patcher('--remove'); soll('Deinstallieren nimmt alles zurueck', da and r == 'ok entfernt' and not os.path.exists(HAUS) and not os.path.exists(A) and run() is None and not apps() and os.listdir(os.path.dirname(HAUS)) == [] and dateien() == ['fifa.exe'], (da, r, os.path.exists(HAUS), ablage(), run(), apps(), os.listdir(os.path.dirname(HAUS)), dateien()))
    r = an(TIM); soll('danach wieder einrichten', r.startswith('ok Fertig, Tim.') and apps(), r)
    umg['FIFA12_ZOOM'] = '200'; wache('bild', BILD + r'\wache-gross-de.png'); wache('bild', BILD + r'\wache-gross-en.png', en=True); umg['FIFA12_ZOOM'] = '150'; patcher('rolle', '99999', bild='gross'); umg.pop('FIFA12_ZOOM')
    s = open(T + r'\server.log', encoding='utf-8', errors='replace').read(); soll('nichts Geheimes im Protokoll', not [x for x in (CODE, dc.GEHEIM, MAX[0], TIM[0], re.search('marke=(.*)', open(INI).read())[1]) if x in s])
    srv.kill(); srv.wait(); os.remove(A + r'\funktionen.ini'); r = patcher('patchen'); soll('Server weg: Patchen geht trotzdem', r.startswith('ok Fertig, Tim.'), r); patcher('abmelden'); r = an(MAX); soll('Server weg: Anmelden sagt es', r.startswith('nein Der Server antwortet gerade nicht'), r)
finally:
    srv.kill(); srv.wait(); web.shutdown(); subprocess.run(['reg', 'delete', r'HKCU\Software\BBG-Test', '/f'], capture_output=True)
fifa_db.schliesse(); os.chdir(W); shutil.rmtree(T, ignore_errors=True); print('ALLES OK' if not fehler else '%d Fehler' % fehler); sys.exit(bool(fehler))
