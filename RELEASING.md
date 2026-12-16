# Releasing Ricochet Game Capture

Releases are built on your own PC with `release.ps1` and published to GitHub Releases.
No secrets are stored anywhere: Unity uses your local license and GitHub uses your `gh` login.

Every release contains:

| File | What it is |
|---|---|
| `RicochetGameCapture-<version>-Windows-Setup.exe` | Windows installer (per-user by default, upgrades in place, keeps settings) |
| `RicochetGameCapture-<version>-Windows-Portable.zip` | Windows build without installing |
| `RicochetGameCapture-<version>-Linux-x86_64.tar.gz` | Linux build (x86_64) |
| `RicochetGameCapture-<version>-Linux-amd64.deb` | Debian/Ubuntu package (installs to `/opt/ricochet-game-capture`, adds a menu entry and the `ricochet-game-capture` command) |
| `SHA256SUMS.txt` | Checksums for the four files above |

The script refuses to publish unless all of them, including the installer, were built.

## Publishing a release

Close the project in the Unity Editor, then from the repository folder:

```powershell
.\release.ps1 -Version 0.1.0
```

It will:

1. Check your tools, that you are on an up-to-date, clean `main`, and that the version is new
2. Build Windows and Linux with Unity, with the version stamped in (the in-app update checker uses it)
3. Package the zip, tar.gz and .deb and build the installer
4. Commit the version bump (`Release v0.1.0`), push it, tag `v0.1.0`
5. Create the GitHub Release with all files and auto-generated notes

Useful options:

| Option | Effect |
|---|---|
| `-DryRun` | Build and package only. Nothing is committed, pushed or published. Files land in `Build\Release\dist`. |
| `-Draft` | Publish as a draft you can review and publish on GitHub. |
| `-Force` | Reuse a tag that already exists on GitHub without a release (it is moved to the release commit). |
| `-SkipBuild` | Reuse the files already in `Build\Release\dist` for this version (e.g. after a network error while publishing). |

Versions with a suffix such as `0.2.0-beta.1` are published as pre-releases.

## One-time setup

| Tool | How to get it |
|---|---|
| Unity 6000.7.0f1 + **Linux Build Support (Mono)** | Unity Hub → Installs → 6000.7.0f1 → gear → Add modules |
| Inno Setup 6 | `winget install JRSoftware.InnoSetup` |
| GitHub CLI, logged in | `winget install GitHub.cli`, then `gh auth login` |
| Python launcher (`py`) | Comes with Python from python.org (used to package the Linux tarball and .deb with the right permissions) |

## Building the installer by itself

Build the Windows player (menu **RGC → Build Windows (x64)**), then:

```powershell
& "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe" /DAppVersion=0.1.0 Installer\RicochetGameCapture.iss
```

(Inno Setup installed for all users lives in `C:\Program Files (x86)\Inno Setup 6\` instead.)
The installer is written to `Build\Installer\`.

## Installing the .deb

```bash
sudo apt install ./RicochetGameCapture-0.1.0-Linux-amd64.deb
```

Installing a newer .deb upgrades in place. `sudo apt remove ricochet-game-capture` uninstalls it.
Since `/opt` is read-only for users, the app keeps `Settings.json` in `~/.config/unity3d/LuciRift/Ricochet Game Capture/`.
Pre-release versions such as `0.2.0-beta.1` get the package version `0.2.0~beta.1`, so they sort before `0.2.0`.
