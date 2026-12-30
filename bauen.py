"""Baut und veroeffentlicht das Programm BringBackGaming.exe (Windows, C#-Compiler aus Windows).
  python bauen.py                    bau/BringBackGaming.exe, oeffentliche Fassung, ohne Dateien von FIFA WM 2010
  python bauen.py freigeben          baut, unterschreibt und stellt es auf bringbackgaming.com bereit; alle Installierten melden dann das Update
  python bauen.py privat <Paket>     bau/privat/BringBackGaming.exe mit wm2010.paket. NIE veroeffentlichen
  python bauen.py einladung          Zugangsdaten des Spielservers neu holen (nach neuem Zertifikat oder Code)
  python bauen.py symbol             symbol.ico neu aus logo/symbol.svg
  python bauen.py schluessel         einmalig: Schluesselpaar fuer die Unterschrift. Der geheime Teil liegt nur auf diesem PC (GEHEIM), geht er verloren, muessen alle das Programm einmal neu herunterladen
Neue Version: VERSION in spiele.cs hochsetzen, oben in neuigkeiten.txt und news.txt je ein Abschnitt, dann freigeben. FASSUNG nur aendern, wenn auch dinput8.dll und FIFA WM 2010 neu gebaut sind."""
import hashlib, pathlib, re, shutil, struct, subprocess, sys, tempfile, zlib
HIER = pathlib.Path(__file__).resolve().parent; BAU = HIER / 'bau'; CLIENT = HIER.parent.parent / 'fifa-online-server' / 'client'; NAME = 'BringBackGaming.exe'
CSC = r'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'; GEHEIM = pathlib.Path.home() / '.bringbackgaming' / 'unterschrift.xml'; VPS = ['ssh', '-o', 'BatchMode=yes', 'bringbackgaming']; WEB = '/var/www/bbg-download'
QUELLEN = 'programm.cs', 'spiele.cs', 'haus.cs', 'fenster.cs'


def ps(text): return subprocess.run(['powershell', '-NoProfile', '-NonInteractive', '-Command', '$ErrorActionPreference="Stop";' + text], capture_output=True, text=True, check=True).stdout.strip()
def version(): return re.search(r'VERSION = "([0-9.]+)", FASSUNG = "([0-9.]+)"', (HIER / 'spiele.cs').read_text(encoding='utf-8')).groups()


def bauen(ziel, einladung, schluessel, test=False, paket=None):
    ziel = pathlib.Path(ziel); ziel.parent.mkdir(parents=True, exist_ok=True)
    teile = {'einladung': einladung, 'dll': CLIENT / 'dinput8.dll', 'neuigkeiten': HIER / 'neuigkeiten.txt', 'news': HIER / 'news.txt', 'schluessel': schluessel, 'symbol': HIER / 'symbol.ico', **({'wm2010': paket} if paket else {})}
    r = subprocess.run([CSC, '/nologo', '/codepage:65001', '/target:winexe', '/optimize+', '/win32icon:symbol.ico', *(['/define:TEST'] if test else ['/win32manifest:app.manifest']), *['/resource:%s,%s' % (p, n) for n, p in teile.items()],
                        '/r:System.IO.Compression.dll', '/r:System.Windows.Forms.dll', '/r:System.Drawing.dll', '/out:' + str(ziel), *QUELLEN], cwd=HIER, capture_output=True)
    if r.returncode or b'warning' in r.stdout: print(r.stdout.decode('cp850', 'replace'))
    if r.returncode: sys.exit('Nicht gebaut.')
    return ziel


def pruefe():
    v, f = version(); neu = [(HIER / d).read_text(encoding='utf-8').split('\n', 1)[0] for d in ('neuigkeiten.txt', 'news.txt')]
    if any(not n.startswith('# %s | ' % v) for n in neu): sys.exit('neuigkeiten.txt und news.txt brauchen oben einen Abschnitt fuer %s.' % v)
    if ('/' + f + ' HTTP').encode() not in (CLIENT / 'dinput8.dll').read_bytes(): sys.exit('dinput8.dll hat nicht die Fassung %s.' % f)
    return v


def unterschrift(text, geheim=GEHEIM):
    with tempfile.TemporaryDirectory() as t:
        p = pathlib.Path(t) / 't'; p.write_bytes(text)
        return ps("$r=New-Object Security.Cryptography.RSACryptoServiceProvider;$r.PersistKeyInCsp=$false;$r.FromXmlString([IO.File]::ReadAllText('%s'));[Convert]::ToBase64String($r.SignData([IO.File]::ReadAllBytes('%s'),'SHA256'))" % (geheim, p))


def versionsdatei(exe, v, geheim=GEHEIM):
    b = pathlib.Path(exe).read_bytes(); text = ('%s\nBringBackGaming-%s.exe\n%d\n%s\n' % (v, v, len(b), hashlib.sha256(b).hexdigest())).encode(); return unterschrift(text, geheim).encode() + b'\n' + text


def schluessel(geheim=GEHEIM, offen=HIER / 'schluessel.xml'):
    if geheim.exists(): sys.exit('Es gibt schon einen Schluessel: %s' % geheim)
    geheim.parent.mkdir(exist_ok=True)
    ps("$r=New-Object Security.Cryptography.RSACryptoServiceProvider 3072;$r.PersistKeyInCsp=$false;[IO.File]::WriteAllText('%s','');icacls '%s' /inheritance:r /grant:r ($env:USERNAME+':F') '*S-1-5-18:F' | Out-Null;[IO.File]::WriteAllText('%s',$r.ToXmlString($true));[IO.File]::WriteAllText('%s',$r.ToXmlString($false))" % (geheim, geheim, geheim, offen))


def symbol():
    with tempfile.TemporaryDirectory() as t:
        subprocess.run(['node', str(HIER / 'symbol.mjs'), t], check=True); kopf, inhalt = b'', b''; gr = 16, 20, 24, 32, 40, 48, 64, 128, 256
        for g in gr:
            b = (pathlib.Path(t) / ('s%d.png' % g)).read_bytes(); d = b if g == 256 else bmp(b, g)
            kopf += struct.pack('<BBBBHHII', g % 256, g % 256, 0, 0, 1, 32, len(d), 6 + 16 * len(gr) + len(inhalt)); inhalt += d
    (HIER / 'symbol.ico').write_bytes(struct.pack('<HHH', 0, 1, len(gr)) + kopf + inhalt)


def bmp(png, g):      # PNG mit 8 Bit RGBA oder RGB in das alte Symbolformat; das neue versteht nicht jede Stelle in Windows unter 256 Punkten
    i, roh = 8, b''
    while i < len(png):
        n, a = struct.unpack('>I4s', png[i:i + 8]); d = png[i + 8:i + 8 + n]; i += 12 + n
        if a == b'IHDR': k = {2: 3, 6: 4}[d[9]]
        if a == b'IDAT': roh += d
    roh = zlib.decompress(roh); w = g * k; vor = bytearray(w); zeilen = []
    for y in range(g):
        f, z = roh[y * (w + 1)], bytearray(roh[y * (w + 1) + 1:(y + 1) * (w + 1)])
        for x in range(w):
            a, b, c = z[x - k] if x >= k else 0, vor[x], vor[x - k] if x >= k else 0; p = a + b - c
            z[x] = (z[x] + (0, a, b, (a + b) // 2, min((a, b, c), key=lambda q: (abs(p - q), (a, b, c).index(q))))[f]) & 255
        zeilen.append(z); vor = z
    farbe = b''.join(bytes((z[x + 2], z[x + 1], z[x], z[x + 3] if k == 4 else 255)) for z in reversed(zeilen) for x in range(0, w, k))
    return struct.pack('<IiiHHIIiiII', 40, g, 2 * g, 1, 32, 0, 0, 0, 0, 0, 0) + farbe + bytes((g + 31) // 32 * 4 * g)


def einladung():
    r = subprocess.run([*VPS, r'''cd /srv/fifa-online && python3 -c "
import hashlib,json,re,ssl
e=json.load(open('netz.json')); z=open('zertifikat.pem').read(); pin=hashlib.sha256(ssl.PEM_cert_to_DER_cert(re.search('-----BEGIN CERT.*?END CERTIFICATE-----',z,re.S)[0])).hexdigest()
print('code=%s\nport=%s\nadressen=%s %s\npin=%s'%(e['code'],e['http'],e['name'],e['aussen'],pin))"'''], capture_output=True, text=True, check=True).stdout
    BAU.mkdir(exist_ok=True); (BAU / 'einladung.txt').write_text(r, encoding='utf-8', newline='\n')


def freigeben():
    v = pruefe(); exe = bauen(BAU / NAME, BAU / 'einladung.txt', HIER / 'schluessel.xml')
    if exe.stat().st_size > 5e6: sys.exit('Zu gross: steckt FIFA WM 2010 darin? Nichts veroeffentlicht.')
    da = subprocess.run([*VPS, 'cat %s/version.txt 2>/dev/null || true' % WEB], capture_output=True).stdout.split(b'\n')
    if len(da) > 1 and tuple(map(int, da[1].decode().split('.'))) > tuple(map(int, v.split('.'))): sys.exit('Auf dem Server liegt schon die neuere Version %s.' % da[1].decode())
    (BAU / 'version.txt').write_bytes(versionsdatei(exe, v)); ziel = 'BringBackGaming-%s.exe' % v
    for quelle, name in ((exe, ziel), (exe, NAME), (BAU / 'version.txt', 'version.txt')):      # version.txt zuletzt: vorher muss die Datei da sein
        subprocess.run([*VPS, 'mkdir -p {0} && cat > {0}/.neu && chmod 644 {0}/.neu && mv {0}/.neu {0}/{1}'.format(WEB, name)], input=quelle.read_bytes(), check=True)
    shutil.copy(exe, BAU / ziel); (BAU / 'frei').touch(); print('Version %s ist auf bringbackgaming.com, %d KB.' % (v, exe.stat().st_size // 1024))


if __name__ == '__main__':
    a = sys.argv[1:]
    if not a: pruefe(); print(bauen(BAU / NAME, BAU / 'einladung.txt', HIER / 'schluessel.xml'))
    elif a[0] == 'privat' and len(a) == 2: pruefe(); print(bauen(BAU / 'privat' / NAME, BAU / 'einladung.txt', HIER / 'schluessel.xml', paket=pathlib.Path(a[1]).resolve()))
    elif a[0] in ('freigeben', 'einladung', 'symbol', 'schluessel') and len(a) == 1: globals()[a[0]]()
    else: sys.exit(__doc__)
