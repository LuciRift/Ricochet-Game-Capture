"""Package Unity release builds for GitHub Releases (called by release.ps1).

Creates in --out:
  RicochetGameCapture-<version>-Windows-Portable.zip   (folder "Ricochet Game Capture")
  RicochetGameCapture-<version>-Linux-x86_64.tar.gz    (folder "RicochetGameCapture", executable bit set)

Written in Python because the tarball must carry Unix permissions, which Windows tools drop.
"""
import argparse
import os
import sys
import tarfile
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
            info.mode = 0o755 if name == executable or name.endswith(".so") else 0o644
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


def main():
    p = argparse.ArgumentParser()
    p.add_argument("--version", required=True)
    p.add_argument("--windows-dir", required=True)
    p.add_argument("--linux-dir", required=True)
    p.add_argument("--linux-exe", required=True)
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


if __name__ == "__main__":
    main()
