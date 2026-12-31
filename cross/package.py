import io
import os
import plistlib
import subprocess
import sys
import tarfile
import zipfile

HERE = os.path.dirname(os.path.abspath(__file__))
dotnet, out = sys.argv[1:3]
targets = sys.argv[3:] or ["linux-x64", "linux-arm64", "osx-arm64", "osx-x64"]
os.makedirs(out, exist_ok=True)

INSTALL = """#!/bin/sh
set -e
cd "$(dirname "$0")"
bin="$HOME/.local/bin"
apps="${XDG_DATA_HOME:-$HOME/.local/share}/applications"
icons="${XDG_DATA_HOME:-$HOME/.local/share}/icons/hicolor/256x256/apps"
mkdir -p "$bin" "$apps" "$icons"
pkill -u "$(id -u)" -x klaybou 2>/dev/null && sleep 1 || true
install -m 755 Klaybou "$bin/klaybou"
install -m 644 klaybou.png "$icons/klaybou.png"
printf '[Desktop Entry]\\nType=Application\\nName=Klaybou\\nComment=See what your Claude Code sessions are doing\\nExec="%s/klaybou"\\nIcon=klaybou\\nTerminal=false\\nCategories=Utility;\\n' "$bin" > "$apps/klaybou.desktop"
echo "Klaybou is installed. Start it from your applications menu, or run: $bin/klaybou"
"""

PLIST = {
    "CFBundleName": "Klaybou", "CFBundleDisplayName": "Klaybou", "CFBundleIdentifier": "io.github.klaybou", "CFBundleExecutable": "Klaybou",
    "CFBundlePackageType": "APPL", "CFBundleIconFile": "klaybou", "CFBundleShortVersionString": "1.4.4", "CFBundleVersion": "9", "LSMinimumSystemVersion": "14.0",
    "LSUIElement": True, "NSHighResolutionCapable": True, "NSAppleEventsUsageDescription": "Klaybou checks whether music is playing so it can dance.",
}

def icon(kind):
    return open(os.path.join(HERE, "..", "art", "icon", "klaybou." + kind), "rb").read()


# Sans signature de toute l'app, macOS la dit endommagée et refuse de l'ouvrir.
def sign(parts, app, archive):
    for part, data, mode in parts:
        path = os.path.join(app, "Contents", part)
        os.makedirs(os.path.dirname(path), exist_ok=True)
        with open(path, "wb") as file:
            file.write(data)
        os.chmod(path, mode)
    subprocess.run(["codesign", "--force", "--sign", "-", app], check=True)
    subprocess.run(["ditto", "-c", "-k", "--keepParent", app, archive], check=True)


LICENSES = [(name, open(os.path.join(HERE, path), "rb").read()) for name, path in (("LICENSE", "../LICENSE"), ("THIRD-PARTY-NOTICES.txt", "THIRD-PARTY-NOTICES.txt"))]

for target in targets:
    folder = os.path.join(out, "publish", target)
    subprocess.run([dotnet, "publish", os.path.join(HERE, "Klaybou.csproj"), "-c", "Release", "-r", target, "-o", folder, "--artifacts-path", os.path.join(out, "build")], check=True, stdout=subprocess.DEVNULL)
    program = open(os.path.join(folder, "Klaybou"), "rb").read()
    if target.startswith("linux"):
        name = f"Klaybou-{target}.tar.gz"
        with tarfile.open(os.path.join(out, name), "w:gz") as archive:
            for path, data, mode in (("Klaybou", program, 0o755), ("install.sh", INSTALL.encode(), 0o755), ("klaybou.png", icon("png"), 0o644), *((name, text, 0o644) for name, text in LICENSES)):
                entry = tarfile.TarInfo(f"klaybou/{path}")
                entry.size, entry.mode = len(data), mode
                archive.addfile(entry, io.BytesIO(data))
    else:
        name = f"Klaybou-{target.replace('osx', 'macos')}.zip"
        path = os.path.join(out, name)
        parts = [("Info.plist", plistlib.dumps(PLIST), 0o644), ("MacOS/Klaybou", program, 0o755), ("Resources/klaybou.icns", icon("icns"), 0o644)]
        parts += [(f"Resources/{file}", text, 0o644) for file, text in LICENSES]
        if sys.platform == "darwin":
            sign(parts, os.path.join(folder, "Klaybou.app"), path)
        else:
            with zipfile.ZipFile(path, "w", zipfile.ZIP_DEFLATED) as archive:
                for part, data, mode in parts:
                    entry = zipfile.ZipInfo(f"Klaybou.app/Contents/{part}")
                    entry.create_system, entry.external_attr, entry.compress_type = 3, (0o100000 | mode) << 16, zipfile.ZIP_DEFLATED
                    archive.writestr(entry, data)
    print(name, round(os.path.getsize(os.path.join(out, name)) / 1e6, 1), "Mo", sorted(os.listdir(folder)))
