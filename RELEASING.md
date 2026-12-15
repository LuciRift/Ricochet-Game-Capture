# Releasing Ricochet Game Capture

Releases are built in the cloud by GitHub Actions (`.github/workflows/release.yml`).
Every release automatically gets:

| File | What it is |
|---|---|
| `RicochetGameCapture-<version>-Windows-Setup.exe` | Windows installer (per-user by default, upgrades in place, keeps settings) |
| `RicochetGameCapture-<version>-Windows-Portable.zip` | Windows build without installing |
| `RicochetGameCapture-<version>-Linux-x86_64.tar.gz` | Linux build (x86_64) |
| `SHA256SUMS.txt` | Checksums for all of the above |

The workflow will not publish a release without the installer.

## Publishing a release

```powershell
git tag v0.1.0
git push origin v0.1.0
```

Or open **Actions → Release → Run workflow** and type a tag (it is created on the selected branch).
The version (`0.1.0`) is written into the build, so the in-app update checker compares against it.
Tags with a suffix such as `v0.2.0-beta.1` are published as pre-releases.

## One-time setup: Unity license secrets

The cloud build needs a Unity license. The workflow stops right away with a clear error if these are missing.

**1. Create the license file (Unity Personal).** Unity Hub 3 does not create it on its own:
open **Unity Hub → Preferences (gear) → Licenses → Add → Get a free personal license**.
This writes `C:\ProgramData\Unity\Unity_lic.ulf`.

**2. Add the secrets** (each `gh secret set NAME` prompts for the value, so it stays out of your shell history):

```powershell
Get-Content -Raw "C:\ProgramData\Unity\Unity_lic.ulf" | gh secret set UNITY_LICENSE
gh secret set UNITY_EMAIL
gh secret set UNITY_PASSWORD
```

Or add them under **Settings → Secrets and variables → Actions**:

| Secret | Value |
|---|---|
| `UNITY_LICENSE` | Contents of `Unity_lic.ulf` |
| `UNITY_EMAIL` | Your Unity account email |
| `UNITY_PASSWORD` | Your Unity account password |

Unity Plus/Pro: use `UNITY_SERIAL` (your serial key) instead of `UNITY_LICENSE`.
GameCI's guide: <https://github.com/game-ci/documentation/blob/main/docs/03-github/02-activation.mdx>.

**3. Retry a failed release.** A tag runs the workflow file as it was at that commit, so after fixing
things either push a new tag (`v0.1.1`), or move the existing one to the latest commit:

```powershell
git tag -f v0.1.0
git push -f origin v0.1.0
```

## Building the installer locally

Install [Inno Setup 6](https://jrsoftware.org/isinfo.php), build the Windows player (menu **RGC → Build Windows (x64)**), then:

```powershell
& "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe" /DAppVersion=0.1.0 Installer\RicochetGameCapture.iss
```

The installer is written to `Build\Installer\`.
