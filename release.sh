#!/usr/bin/env bash
# Builds and publishes a Ricochet Game Capture release from Linux (the Linux twin of release.ps1).
#
#   1. Checks tools, git state and the tag
#   2. Builds Windows + Linux players with your local Unity (version stamped in)
#   3. Packages the portable Windows zip, the Linux tar.gz and the .deb (built with dpkg-deb)
#   4. Builds the Windows installer with Inno Setup running under Wine
#   5. Commits the version bump, tags, pushes, and creates the GitHub Release with every file
#
# Nothing is pushed or published until all files - including the installer - exist.
#
#   ./release.sh 0.1.1               full release
#   ./release.sh 0.1.1 --dry-run     build + package only; no git or GitHub changes
#   ./release.sh 0.2.0-beta.1        published as a pre-release
#
# Options: --dry-run  --draft  --force (reuse an existing tag without a release)  --skip-build
# Environment: RGC_UNITY (path to the Unity editor binary), RGC_ISCC (path to ISCC.exe), WINEPREFIX
set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
cd "$ROOT"

REPO='LuciRift/Ricochet-Game-Capture'
RELEASE_DIR="$ROOT/Build/Release"
DIST="$RELEASE_DIR/dist"
LINUX_EXE='RicochetGameCapture.x86_64'

step() { printf '\n\033[36m==> %s\033[0m\n' "$*"; }
fail() { printf '\n\033[31mRelease stopped: %s\033[0m\n' "$*" >&2; exit 1; }

VERSION=''; DRY_RUN=0; DRAFT=0; FORCE=0; SKIP_BUILD=0
for arg in "$@"; do
  case "$arg" in
    --dry-run) DRY_RUN=1 ;;
    --draft) DRAFT=1 ;;
    --force) FORCE=1 ;;
    --skip-build) SKIP_BUILD=1 ;;
    -h|--help) sed -n '2,17p' "$0" | sed 's/^# \{0,1\}//'; exit 0 ;;
    -*) fail "Unknown option $arg" ;;
    *) [[ -z "$VERSION" ]] || fail "Only one version may be given."; VERSION="$arg" ;;
  esac
done
[[ -n "$VERSION" ]] || fail "Usage: ./release.sh <version> [--dry-run] [--draft] [--force] [--skip-build]"
[[ "$VERSION" =~ ^[0-9]+\.[0-9]+\.[0-9]+(-[0-9A-Za-z.-]+)?$ ]] || fail "Version '$VERSION' must look like 1.2.3 or 1.2.3-beta.1 (no leading v)."
TAG="v$VERSION"
PRERELEASE=0; [[ "$VERSION" == *-* ]] && PRERELEASE=1

# ---------------------------------------------------------------------------------------------
step "Checking release $TAG"
UNITY_VERSION="$(sed -n 's/^m_EditorVersion:[[:space:]]*//p' ProjectSettings/ProjectVersion.txt | tr -d '\r')"
UNITY="${RGC_UNITY:-$HOME/Unity/Hub/Editor/$UNITY_VERSION/Editor/Unity}"
if [[ $SKIP_BUILD -eq 0 ]]; then
  [[ -x "$UNITY" ]] || fail "Unity $UNITY_VERSION not found at '$UNITY'. Install it with Unity Hub or set RGC_UNITY to the Unity binary."
  ENGINES="$(dirname "$UNITY")/Data/PlaybackEngines"
  [[ -d "$ENGINES/WindowsStandaloneSupport" ]] || fail "Windows Build Support is not installed. In Unity Hub: Installs > $UNITY_VERSION > (gear) Add modules > Windows Build Support (Mono)."
  [[ -d "$ENGINES/LinuxStandaloneSupport" ]] || fail "Linux Build Support is not installed. In Unity Hub: Installs > $UNITY_VERSION > (gear) Add modules > Linux Build Support (Mono)."

  command -v wine >/dev/null || fail "Wine not found (needed to run Inno Setup). Install it: sudo apt install wine"
  export WINEPREFIX="${WINEPREFIX:-$HOME/.wine}"
  export WINEDEBUG="${WINEDEBUG:--all}"
  ISCC="${RGC_ISCC:-}"
  if [[ -z "$ISCC" ]]; then
    for c in "$WINEPREFIX/drive_c/Program Files (x86)/Inno Setup 6/ISCC.exe" \
             "$WINEPREFIX/drive_c/Program Files/Inno Setup 6/ISCC.exe" \
             "$WINEPREFIX/drive_c/users/$USER/AppData/Local/Programs/Inno Setup 6/ISCC.exe"; do
      [[ -f "$c" ]] && { ISCC="$c"; break; }
    done
  fi
  [[ -n "$ISCC" && -f "$ISCC" ]] || fail "Inno Setup 6 not found in the Wine prefix $WINEPREFIX. Install it with: wine innosetup-6.x.x.exe (or set RGC_ISCC)."
  command -v dpkg-deb >/dev/null || fail "dpkg-deb not found (needed to build the .deb)."
fi
command -v python3 >/dev/null || fail "python3 not found (needed to package the release)."

if [[ $DRY_RUN -eq 0 ]]; then
  command -v gh >/dev/null || fail "GitHub CLI 'gh' not found."
  gh auth status >/dev/null 2>&1 || fail "Not logged in to GitHub. Run: gh auth login"

  branch="$(git rev-parse --abbrev-ref HEAD)"
  [[ "$branch" == main ]] || fail "Releases are made from main (you are on '$branch')."
  [[ -z "$(git status --porcelain)" ]] || fail "You have uncommitted changes. Commit or stash them first."
  git fetch --quiet --tags --force origin main
  [[ "$(git rev-parse HEAD)" == "$(git rev-parse origin/main)" ]] || fail "Local main and origin/main differ. Pull or push first."

  gh release view "$TAG" --repo "$REPO" >/dev/null 2>&1 && fail "Release $TAG already exists on GitHub. Choose a new version."
  if [[ -n "$(git ls-remote --tags origin "refs/tags/$TAG")" && $FORCE -eq 0 ]]; then
    fail "Tag $TAG already exists on GitHub but has no release. Rerun with --force to reuse it."
  fi
fi

# ---------------------------------------------------------------------------------------------
if [[ $SKIP_BUILD -eq 0 ]]; then
  if pgrep -af '[Uu]nity' 2>/dev/null | grep -iF -- "$ROOT" | grep -vq 'release.sh'; then
    fail "The project is open in the Unity Editor. Close it and rerun."
  fi

  step "Building Windows + Linux with Unity $UNITY_VERSION (this takes a few minutes)"
  mkdir -p "$RELEASE_DIR"
  LOG="$RELEASE_DIR/unity-build.log"
  set +e
  "$UNITY" -batchmode -quit -projectPath "$ROOT" -buildTarget Linux64 \
    -executeMethod RgcBuild.BuildRelease -rgcVersion "$VERSION" -logFile "$LOG"
  code=$?
  set -e
  grep '\[RGC Build\]' "$LOG" | sed 's/^/  /' || true
  if [[ $code -ne 0 ]]; then
    grep -E 'error CS|\[RGC Build\].*(not installed|Failed)|Error building' "$LOG" | head -15 | sed 's/^/  /' || true
    fail "Unity build failed (exit code $code). Full log: $LOG"
  fi

  step "Packaging"
  rm -rf "$DIST"
  python3 -I "$ROOT/Tools/package_release.py" --version "$VERSION" \
    --windows-dir "$RELEASE_DIR/Windows" --linux-dir "$RELEASE_DIR/Linux" \
    --linux-exe "$LINUX_EXE" --branding-dir "$ROOT/Branding" --out "$DIST" --deb-builder dpkg-deb \
    || fail "Packaging failed."

  step "Building the Windows installer (Inno Setup under Wine)"
  wine "$ISCC" /Q "/DAppVersion=$VERSION" "/DSourceDir=$(winepath -w "$RELEASE_DIR/Windows")" \
    "/DOutputDir=$(winepath -w "$DIST")" "$(winepath -w "$ROOT/Installer/RicochetGameCapture.iss")" \
    || fail "Inno Setup failed."
fi

# ---------------------------------------------------------------------------------------------
step "Verifying release files"
EXPECTED=(
  "RicochetGameCapture-$VERSION-Windows-Setup.exe"
  "RicochetGameCapture-$VERSION-Windows-Portable.zip"
  "RicochetGameCapture-$VERSION-Linux-x86_64.tar.gz"
  "RicochetGameCapture-$VERSION-Linux-amd64.deb"
)
for name in "${EXPECTED[@]}"; do
  [[ -f "$DIST/$name" ]] || fail "Missing $name - not publishing a release without it."
done
dpkg-deb --info "$DIST/RicochetGameCapture-$VERSION-Linux-amd64.deb" >/dev/null || fail "The .deb is not a valid package."
(cd "$DIST" && sha256sum "${EXPECTED[@]}" > SHA256SUMS.txt)
FILES=()
for name in "${EXPECTED[@]}" SHA256SUMS.txt; do
  FILES+=("$DIST/$name")
  printf '  %-58s %8s\n' "$name" "$(du -h "$DIST/$name" | cut -f1)"
done

if [[ $DRY_RUN -eq 1 ]]; then
  printf '\n\033[32mDry run complete. Files are in %s - nothing was pushed or published.\033[0m\n' "$DIST"
  exit 0
fi

# ---------------------------------------------------------------------------------------------
step "Committing version $VERSION and tagging $TAG"
sed -i -E "s/^(  bundleVersion: ).*\$/\\1$VERSION/" ProjectSettings/ProjectSettings.asset
if ! git diff --quiet -- ProjectSettings/ProjectSettings.asset; then
  git commit --quiet -m "Release $TAG" -- ProjectSettings/ProjectSettings.asset
  git push --quiet origin main
fi
if [[ $FORCE -eq 1 ]]; then
  git tag -f "$TAG"
  git push --quiet -f origin "refs/tags/$TAG"
else
  git tag "$TAG"
  git push --quiet origin "refs/tags/$TAG"
fi

step "Publishing GitHub Release $TAG"
GH_ARGS=(release create "$TAG" "${FILES[@]}" --repo "$REPO" --title "Ricochet Game Capture $VERSION" --generate-notes --verify-tag)
[[ $PRERELEASE -eq 1 ]] && GH_ARGS+=(--prerelease)
[[ $DRAFT -eq 1 ]] && GH_ARGS+=(--draft)
gh "${GH_ARGS[@]}"

ASSETS="$(gh release view "$TAG" --repo "$REPO" --json assets --jq '.assets[].name')"
for name in "${EXPECTED[0]}" "${EXPECTED[3]}"; do
  grep -qxF "$name" <<<"$ASSETS" || fail "The release was created but $name is not attached. Upload it with: gh release upload $TAG \"$DIST/$name\""
done
URL="$(gh release view "$TAG" --repo "$REPO" --json url --jq '.url')"
printf '\n\033[32mReleased %s with %s files: %s\033[0m\n' "$TAG" "$(wc -l <<<"$ASSETS")" "$URL"
