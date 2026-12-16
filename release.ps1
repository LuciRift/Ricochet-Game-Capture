<#
.SYNOPSIS
  Builds and publishes a Ricochet Game Capture release to GitHub Releases.

.DESCRIPTION
  1. Checks tools, git state and the tag
  2. Builds Windows + Linux players with your local Unity (version stamped in)
  3. Packages the portable Windows zip, the Linux tar.gz and the Linux .deb
  4. Builds the Windows installer (Inno Setup)
  5. Commits the version bump, tags, pushes, and creates the GitHub Release with every file

  Nothing is pushed or published until all files - including the installer - exist.
  No secrets are needed: Unity uses your local license, GitHub uses your `gh` login.

.EXAMPLE
  .\release.ps1 -Version 0.1.0            # full release
.EXAMPLE
  .\release.ps1 -Version 0.1.0 -DryRun    # build + package only; no git or GitHub changes
.EXAMPLE
  .\release.ps1 -Version 0.2.0-beta.1     # published as a pre-release
#>
[CmdletBinding()]
param(
  [Parameter(Mandatory = $true)][string]$Version,
  # Build and package only; leaves git and GitHub untouched.
  [switch]$DryRun,
  # Publish as a draft release (visible only to you until you publish it on GitHub).
  [switch]$Draft,
  # Reuse a tag that already exists but has no release (moves it to the release commit).
  [switch]$Force,
  # Reuse the files from the last build of this version in Build\Release\dist.
  [switch]$SkipBuild
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$Root = $PSScriptRoot
Set-Location $Root

$Repo = 'LuciRift/Ricochet-Game-Capture'
$ReleaseDir = Join-Path $Root 'Build\Release'
$Dist = Join-Path $ReleaseDir 'dist'
$LinuxExe = 'RicochetGameCapture.x86_64'
$Tag = "v$Version"

function Step($text) { Write-Host "`n==> $text" -ForegroundColor Cyan }
function Fail($text) { Write-Host "`nRelease stopped: $text" -ForegroundColor Red; exit 1 }
function Invoke-Native {
  param([string]$What, [scriptblock]$Command)
  $ErrorActionPreference = 'Continue'   # native tools write progress to stderr; judge by exit code
  & $Command
  if ($LASTEXITCODE -ne 0) { Fail "$What failed (exit code $LASTEXITCODE)." }
}
function Test-Native {
  param([scriptblock]$Command)
  $ErrorActionPreference = 'Continue'
  & $Command *> $null
  return ($LASTEXITCODE -eq 0)
}

# ---------------------------------------------------------------------------------------------
if ($Version -notmatch '^\d+\.\d+\.\d+(-[0-9A-Za-z.-]+)?$') { Fail "Version '$Version' must look like 1.2.3 or 1.2.3-beta.1 (no leading v)." }
Step "Checking release $Tag"
$Prerelease = $Version.Contains('-')

$unityVersion = (Select-String -Path 'ProjectSettings\ProjectVersion.txt' -Pattern '^m_EditorVersion:\s*(\S+)').Matches[0].Groups[1].Value
$Unity = if ($env:RGC_UNITY) { $env:RGC_UNITY } else { "C:\Program Files\Unity\Hub\Editor\$unityVersion\Editor\Unity.exe" }
if (-not (Test-Path $Unity)) { Fail "Unity $unityVersion not found at '$Unity'. Install it with Unity Hub or set RGC_UNITY to Unity.exe." }
$engines = Join-Path (Split-Path $Unity) 'Data\PlaybackEngines'
if (-not (Test-Path (Join-Path $engines 'LinuxStandaloneSupport'))) {
  Fail "Linux Build Support is not installed. In Unity Hub: Installs > $unityVersion > (gear) Add modules > Linux Build Support (Mono)."
}

$Iscc = @("${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe", "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe", "$env:ProgramFiles\Inno Setup 6\ISCC.exe") |
  Where-Object { Test-Path $_ } | Select-Object -First 1
if (-not $Iscc) { Fail "Inno Setup 6 not found. Install it: winget install JRSoftware.InnoSetup" }
if (-not (Get-Command py -ErrorAction SilentlyContinue)) { Fail "Python launcher 'py' not found (needed to package the Linux tarball and .deb)." }

if (-not $DryRun) {
  if (-not (Get-Command gh -ErrorAction SilentlyContinue)) { Fail "GitHub CLI 'gh' not found." }
  if (-not (Test-Native { gh auth status })) { Fail "Not logged in to GitHub. Run: gh auth login" }

  $branch = (git rev-parse --abbrev-ref HEAD).Trim()
  if ($branch -ne 'main') { Fail "Releases are made from main (you are on '$branch')." }
  if (git status --porcelain) { Fail "You have uncommitted changes. Commit or stash them first." }
  Invoke-Native 'git fetch' { git fetch --quiet --tags --force origin main }
  $local = (git rev-parse HEAD).Trim(); $remote = (git rev-parse origin/main).Trim()
  if ($local -ne $remote) { Fail "Local main and origin/main differ. Pull or push first." }

  if (Test-Native { gh release view $Tag --repo $Repo }) { Fail "Release $Tag already exists on GitHub. Choose a new version." }
  $tagExists = [bool](git ls-remote --tags origin "refs/tags/$Tag")
  if ($tagExists -and -not $Force) { Fail "Tag $Tag already exists on GitHub but has no release. Rerun with -Force to reuse it." }
}

# ---------------------------------------------------------------------------------------------
if (-not $SkipBuild) {
  $lock = Join-Path $Root 'Temp\UnityLockfile'
  if (Test-Path $lock) {
    try { $fs = [IO.File]::Open($lock, 'Open', 'ReadWrite', 'None'); $fs.Close() }
    catch { Fail "The project is open in the Unity Editor. Close it and rerun." }
  }

  Step "Building Windows + Linux with Unity $unityVersion (this takes a few minutes)"
  New-Item -ItemType Directory -Force $ReleaseDir | Out-Null
  $log = Join-Path $ReleaseDir 'unity-build.log'
  $p = Start-Process -FilePath $Unity -PassThru -Wait -NoNewWindow -ArgumentList @(
    '-batchmode', '-quit', '-projectPath', "`"$Root`"", '-buildTarget', 'Win64',
    '-executeMethod', 'RgcBuild.BuildRelease', '-rgcVersion', $Version, '-logFile', "`"$log`"")
  Select-String -Path $log -Pattern '\[RGC Build\]' | ForEach-Object { '  ' + $_.Line.Trim() }
  if ($p.ExitCode -ne 0) {
    Select-String -Path $log -Pattern 'error CS|\[RGC Build\].*(not installed|Failed)|Error building' | Select-Object -First 15 | ForEach-Object { '  ' + $_.Line.Trim() }
    Fail "Unity build failed. Full log: $log"
  }

  Step "Packaging"
  if (Test-Path $Dist) { Remove-Item -Recurse -Force $Dist }
  Invoke-Native 'Packaging' {
    py -3 -I (Join-Path $Root 'Tools\package_release.py') --version $Version `
      --windows-dir (Join-Path $ReleaseDir 'Windows') --linux-dir (Join-Path $ReleaseDir 'Linux') `
      --linux-exe $LinuxExe --branding-dir (Join-Path $Root 'Branding') --out $Dist
  }

  Step "Building the Windows installer"
  Invoke-Native 'Inno Setup' {
    & $Iscc /Q "/DAppVersion=$Version" "/DSourceDir=$(Join-Path $ReleaseDir 'Windows')" "/DOutputDir=$Dist" (Join-Path $Root 'Installer\RicochetGameCapture.iss')
  }
}

# ---------------------------------------------------------------------------------------------
Step "Verifying release files"
$expected = @(
  "RicochetGameCapture-$Version-Windows-Setup.exe",
  "RicochetGameCapture-$Version-Windows-Portable.zip",
  "RicochetGameCapture-$Version-Linux-x86_64.tar.gz",
  "RicochetGameCapture-$Version-Linux-amd64.deb")
foreach ($name in $expected) {
  if (-not (Test-Path (Join-Path $Dist $name))) { Fail "Missing $name - not publishing a release without it." }
}
$sums = foreach ($name in $expected) { '{0}  {1}' -f (Get-FileHash (Join-Path $Dist $name) -Algorithm SHA256).Hash.ToLower(), $name }
[IO.File]::WriteAllLines((Join-Path $Dist 'SHA256SUMS.txt'), [string[]]$sums)
$files = @($expected | ForEach-Object { Join-Path $Dist $_ }) + (Join-Path $Dist 'SHA256SUMS.txt')
Get-Item $files | ForEach-Object { '  {0,-58} {1,8:N1} MB' -f $_.Name, ($_.Length / 1MB) }

if ($DryRun) {
  Write-Host "`nDry run complete. Files are in $Dist - nothing was pushed or published." -ForegroundColor Green
  exit 0
}

# ---------------------------------------------------------------------------------------------
Step "Committing version $Version and tagging $Tag"
$settingsPath = Join-Path $Root 'ProjectSettings\ProjectSettings.asset'
$text = [IO.File]::ReadAllText($settingsPath)
$updated = [regex]::Replace($text, '(?m)^(  bundleVersion: ).*$', "`${1}$Version")
if ($updated -ne $text) {
  [IO.File]::WriteAllText($settingsPath, $updated, (New-Object Text.UTF8Encoding($false)))
  Invoke-Native 'git commit' { git commit --quiet -m "Release $Tag" -- ProjectSettings/ProjectSettings.asset }
  Invoke-Native 'git push' { git push --quiet origin main }
}
if ($Force) {
  Invoke-Native 'git tag' { git tag -f $Tag }
  Invoke-Native 'git push tag' { git push --quiet -f origin "refs/tags/$Tag" }
} else {
  Invoke-Native 'git tag' { git tag $Tag }
  Invoke-Native 'git push tag' { git push --quiet origin "refs/tags/$Tag" }
}

Step "Publishing GitHub Release $Tag"
$ghArgs = @('release', 'create', $Tag) + $files + @('--repo', $Repo, '--title', "Ricochet Game Capture $Version", '--generate-notes', '--verify-tag')
if ($Prerelease) { $ghArgs += '--prerelease' }
if ($Draft) { $ghArgs += '--draft' }
Invoke-Native 'gh release create' { gh @ghArgs }

$assets = (gh release view $Tag --repo $Repo --json assets --jq '.assets[].name') -split "`n"
if ($assets -notcontains "RicochetGameCapture-$Version-Windows-Setup.exe") {
  Fail "The release was created but the installer is not attached. Upload it with: gh release upload $Tag `"$(Join-Path $Dist $expected[0])`""
}
$url = (gh release view $Tag --repo $Repo --json url --jq '.url').Trim()
Write-Host "`nReleased $Tag with $($assets.Count) files: $url" -ForegroundColor Green
