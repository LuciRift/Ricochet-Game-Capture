"""Package Unity release builds for GitHub Releases (called by release.ps1).

Creates in --out:
  RicochetGameCapture-<version>-Windows-Portable.zip   (folder "Ricochet Game Capture")
  RicochetGameCapture-<version>-Linux-x86_64.tar.gz    (folder "RicochetGameCapture", executable bit set)
  RicochetGameCapture-<version>-Linux-amd64.deb        (installs to /opt/ricochet-game-capture, adds a
                                                        menu entry and the `ricochet-game-capture` command)

Written in Python because the archives must carry Unix permissions, which Windows tools drop,
and because dpkg-deb is not available on Windows (a .deb is just an ar archive of two tarballs).
"""
import argparse
import io
import os
import sys
import tarfile
import time
import zipfile

SKIP_DIR_SUFFIXES = ("_DoNotShip", "_ButDontShipItWithYourGame")


def walk(root):
    """Yield (absolute path, relative path) for shippable files, sorted for reproducible archives."""
    for dirpath, dirnames, filenames in os.walk(root):
        dirnames[:] = sorted(d for d in dirnames if not d.endswith(SKIP_DIR_SUFFIXES))
        for name in sorted(filenames):
            full = os.path.join(dirpath, name)
            yield full, os.path.relpath(full, root).replace(os.sep, "/")


def make_zip(src, dest, top):
    count = 0
    with zipfile.ZipFile(dest, "w", zipfile.ZIP_DEFLATED, compresslevel=9) as z:
        for full, rel in walk(src):
            z.write(full, f"{top}/{rel}")
            count += 1
    return count


def make_tar(src, dest, top, executable):
    count = 0

    def mode_filter(info):
        info.uid = info.gid = 0
        info.uname = info.gname = ""
        if info.isdir():
            info.mode = 0o755
        else:
            name = info.name.rsplit("/", 1)[-1]
            info.mode = 0o755 if name == executable or (name.endswith(".so") or ".so." in name) else 0o644
        return info

    with tarfile.open(dest, "w:gz", compresslevel=9) as t:
        t.add(src, arcname=top, recursive=False, filter=mode_filter)
        added_dirs = set()
        for full, rel in walk(src):
            parts = rel.split("/")[:-1]
            for i in range(1, len(parts) + 1):
                d = "/".join(parts[:i])
                if d not in added_dirs:
                    added_dirs.add(d)
                    t.add(os.path.join(src, *parts[:i]), arcname=f"{top}/{d}", recursive=False, filter=mode_filter)
            t.add(full, arcname=f"{top}/{rel}", recursive=False, filter=mode_filter)
            count += 1
    return count


DEB_PACKAGE = "ricochet-game-capture"
DEB_INSTALL_DIR = "opt/" + DEB_PACKAGE
DEB_MAINTAINER = "LuciRift <LuciRift@users.noreply.github.com>"
DEB_HOMEPAGE = "https://github.com/LuciRift/Ricochet-Game-Capture"


def deb_version(version):
    """1.2.3-beta.1 -> 1.2.3~beta.1 so pre-releases sort before the final release in dpkg."""
    return version.replace("-", "~", 1)


class _TarBuilder:
    """Builds an in-memory tar with root ownership, explicit modes and every parent directory."""

    def __init__(self, compression, mtime):
        self.buf = io.BytesIO()
        self.tar = tarfile.open(fileobj=self.buf, mode="w:" + compression, format=tarfile.GNU_FORMAT)
        self.mtime = mtime
        self.dirs = set()

    def _info(self, name, kind, mode, size=0):
        info = tarfile.TarInfo("./" + name if name else ".")
        info.type, info.mode, info.size, info.mtime = kind, mode, size, self.mtime
        info.uid = info.gid = 0
        info.uname = info.gname = "root"
        return info

    def dir(self, path):
        parts = path.split("/") if path else []
        for i in range(len(parts) + 1):
            d = "/".join(parts[:i])
            if d not in self.dirs:
                self.dirs.add(d)
                self.tar.addfile(self._info(d, tarfile.DIRTYPE, 0o755))

    def data(self, path, payload, mode=0o644):
        self.dir(path.rsplit("/", 1)[0] if "/" in path else "")
        self.tar.addfile(self._info(path, tarfile.REGTYPE, mode, len(payload)), io.BytesIO(payload))

    def file(self, path, full, mode):
        self.dir(path.rsplit("/", 1)[0])
        with open(full, "rb") as f:
            self.tar.addfile(self._info(path, tarfile.REGTYPE, mode, os.path.getsize(full)), f)

    def close(self):
        self.tar.close()
        return self.buf.getvalue()


def _ar_member(name, payload, mtime):
    header = f"{name:<16}{mtime:<12}{0:<6}{0:<6}{0o100644:<8o}{len(payload):<10}`\n".encode("ascii")
    assert len(header) == 60
    return header + payload + (b"\n" if len(payload) % 2 else b"")


def make_deb(src, dest, version, executable, branding):
    mtime = int(os.environ.get("SOURCE_DATE_EPOCH", time.time()))
    data = _TarBuilder("xz", mtime)
    count = installed = 0
    for full, rel in walk(src):
        name = rel.rsplit("/", 1)[-1]
        mode = 0o755 if name == executable or (name.endswith(".so") or ".so." in name) else 0o644
        data.file(f"{DEB_INSTALL_DIR}/{rel}", full, mode)
        installed += os.path.getsize(full)
        count += 1

    launcher = f'#!/bin/sh\nexec /{DEB_INSTALL_DIR}/{executable} "$@"\n'.encode()
    data.data(f"usr/bin/{DEB_PACKAGE}", launcher, 0o755)
    desktop = (
        "[Desktop Entry]\n"
        "Type=Application\n"
        "Name=Ricochet Game Capture\n"
        "GenericName=Capture Card Viewer\n"
        "Comment=Low-latency viewer for game capture cards\n"
        f"Exec={DEB_PACKAGE}\n"
        f"Icon={DEB_PACKAGE}\n"
        "Terminal=false\n"
        "Categories=AudioVideo;Video;\n"
        "Keywords=capture;capture card;hdmi;console;stream;\n"
    ).encode()
    data.data(f"usr/share/applications/{DEB_PACKAGE}.desktop", desktop)
    icons = {
        "ricochet-logo.svg": f"usr/share/icons/hicolor/scalable/apps/{DEB_PACKAGE}.svg",
        "ricochet-logo-1024.png": f"usr/share/pixmaps/{DEB_PACKAGE}.png",
    }
    for src_name, path in icons.items():
        full = os.path.join(branding, src_name)
        if not os.path.isfile(full):
            sys.exit(f"Icon not found: {full}")
        data.file(path, full, 0o644)
        installed += os.path.getsize(full)
    data.data(f"usr/share/doc/{DEB_PACKAGE}/copyright",
              f"Ricochet Game Capture\nSource: {DEB_HOMEPAGE}\n".encode())
    data_tar = data.close()

    control_text = (
        f"Package: {DEB_PACKAGE}\n"
        f"Version: {deb_version(version)}\n"
        "Architecture: amd64\n"
        f"Maintainer: {DEB_MAINTAINER}\n"
        f"Installed-Size: {(installed + 1023) // 1024}\n"
        # Linked directly by the player and its plugins (UnityPlayer.so needs glibc 2.34), plus the
        # X11/GL libraries Unity loads at runtime. The Recommends are for audio output (FMOD) and for
        # window decorations on Wayland (libdecor-cairo.so).
        "Depends: libc6 (>= 2.34), libgcc-s1, libstdc++6, zlib1g, libgl1, libx11-6, libxext6, libxrender1\n"
        "Recommends: libasound2t64 | libasound2, libpulse0, libwayland-client0, libwayland-cursor0,"
        " libcairo2, libpangocairo-1.0-0, libdbus-1-3\n"
        "Section: video\n"
        "Priority: optional\n"
        f"Homepage: {DEB_HOMEPAGE}\n"
        "Description: Low-latency viewer for game capture cards\n"
        " Ricochet Game Capture shows the video and audio of a capture card\n"
        " (consoles, cameras, other PCs) in a window with minimal latency.\n"
    ).encode()
    control = _TarBuilder("gz", mtime)
    control.data("control", control_text)
    control_tar = control.close()

    with open(dest, "wb") as f:
        f.write(b"!<arch>\n")
        f.write(_ar_member("debian-binary", b"2.0\n", mtime))
        f.write(_ar_member("control.tar.gz", control_tar, mtime))
        f.write(_ar_member("data.tar.xz", data_tar, mtime))
    return count


def main():
    p = argparse.ArgumentParser()
    p.add_argument("--version", required=True)
    p.add_argument("--windows-dir", required=True)
    p.add_argument("--linux-dir", required=True)
    p.add_argument("--linux-exe", required=True)
    p.add_argument("--branding-dir", required=True)
    p.add_argument("--out", required=True)
    a = p.parse_args()

    for d in (a.windows_dir, a.linux_dir):
        if not os.path.isdir(d):
            sys.exit(f"Build folder not found: {d}")
    if not os.path.isfile(os.path.join(a.linux_dir, a.linux_exe)):
        sys.exit(f"Linux executable not found: {os.path.join(a.linux_dir, a.linux_exe)}")

    os.makedirs(a.out, exist_ok=True)
    win = os.path.join(a.out, f"RicochetGameCapture-{a.version}-Windows-Portable.zip")
    lin = os.path.join(a.out, f"RicochetGameCapture-{a.version}-Linux-x86_64.tar.gz")
    n = make_zip(a.windows_dir, win, "Ricochet Game Capture")
    print(f"  {os.path.basename(win)}  ({n} files)")
    n = make_tar(a.linux_dir, lin, "RicochetGameCapture", a.linux_exe)
    print(f"  {os.path.basename(lin)}  ({n} files)")
    deb = os.path.join(a.out, f"RicochetGameCapture-{a.version}-Linux-amd64.deb")
    n = make_deb(a.linux_dir, deb, a.version, a.linux_exe, a.branding_dir)
    print(f"  {os.path.basename(deb)}  ({n} files)")


if __name__ == "__main__":
    main()
