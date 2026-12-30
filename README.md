# BringBackGaming Patcher

Reconnects **FIFA 12** and **2010 FIFA World Cup** to community-run servers after EA shut down the official ones.

One small program — patch, log in with Discord, play. Sits in the system tray and updates itself.

## How it works

The patcher redirects the game's network calls to our server at [bringbackgaming.com](https://bringbackgaming.com). No game files are modified — it uses DLL redirection (`dinput8.dll`), the standard technique for game mods on Windows.

## Why antivirus scanners flag it

DLL redirection, WMI calls and debug-environment detection are techniques that both legitimate game mods and actual malware use. Machine-learning-based scanners can't tell the difference from behavior alone, so they flag it as suspicious. The detections are generic heuristic labels, not real malware signatures. You can read the source code right here and verify for yourself.

## Building

Requires the C# compiler from .NET Framework 4 (ships with Windows):

```
python bauen.py
```

The output goes to `bau/BringBackGaming.exe`.

Releasing a signed update to the server:

```
python bauen.py freigeben
```

This signs the binary with the private key (not in this repo) and uploads it. Installed patchers verify the signature before applying any update.

## Files

| File | What it does |
|------|-------------|
| `programm.cs` | Entry point, language detection, elevation |
| `spiele.cs` | Patching, Discord login, FIFA World Cup 2010 launcher integration |
| `haus.cs` | Installation, auto-update, system tray |
| `fenster.cs` | UI (custom-drawn Windows Forms) |
| `bauen.py` | Build and release script |
| `schluessel.xml` | Public key for update signature verification |
| `test_patcher.py` | End-to-end test against a local server |

## Project

- Website: [bringbackgaming.com](https://bringbackgaming.com)
- Discord: [bringbackgaming.com/discord](https://bringbackgaming.com/discord)
- Privacy: [bringbackgaming.com/privacy](https://bringbackgaming.com/privacy)
