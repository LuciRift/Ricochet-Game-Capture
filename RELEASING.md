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

The cloud build needs a Unity license. Add these repository secrets
(**Settings → Secrets and variables → Actions**) or with the GitHub CLI:

| Secret | Value |
|---|---|
| `UNITY_EMAIL` | Your Unity account email |
| `UNITY_PASSWORD` | Your Unity account password |
| `UNITY_LICENSE` | Contents of your license file, `C:\ProgramData\Unity\Unity_lic.ulf` on Windows |

```powershell
gh secret set UNITY_LICENSE < "C:\ProgramData\Unity\Unity_lic.ulf"
gh secret set UNITY_EMAIL
gh secret set UNITY_PASSWORD
```

(`gh secret set NAME` without input prompts for the value, so it never lands in your shell history.)
See <https://game-ci.com/docs/github/activation> for Unity Pro/Plus serial setups.

## Building the installer locally

Install [Inno Setup 6](https://jrsoftware.org/isinfo.php), build the Windows player (menu **RGC → Build Windows (x64)**), then:

```powershell
& "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe" /DAppVersion=0.1.0 Installer\RicochetGameCapture.iss
```

The installer is written to `Build\Installer\`.
