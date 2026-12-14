"""Build-time packaging only. Run after dotnet publish into out/app."""
import hashlib
import json
from pathlib import Path
import shutil
import subprocess
import sys
import zipfile

out = Path("out")
app = out / "app"
assert (app / "PULSE.exe").is_file()
assets = json.loads(Path("App/obj/project.assets.json").read_text(encoding="utf-8-sig"))
cache = Path(next(iter(assets["packageFolders"])))
for pack in assets["project"]["frameworks"].values():
    for dep in pack.get("downloadDependencies", []):
        name = dep["name"].lower()
        if name in ("microsoft.netcore.app.runtime.win-x64", "microsoft.windowsdesktop.app.runtime.win-x64"):
            root = cache / name / dep["version"].strip("[]").split(",")[0]
            for f in root.iterdir():
                if f.name.lower() in ("license.txt", "license", "third-party-notices.txt"):
                    shutil.copy(f, app / (name + "-" + f.name))
assert len(list(app.glob("microsoft.*-LICENSE*"))) >= 2
for f in ["LICENSE", "NOTICE.md"]:
    shutil.copy(f, app)
preview = sys.argv[1:] == ["--preview"]
archive_name = "PULSE-Portable-x64.zip"
if preview:
    marker = "receiver-preview.json".encode("utf-16le")
    if marker not in (app / "PULSE.dll").read_bytes():
        raise SystemExit("Build with -p:ReceiverPreview=true before packaging a preview")
    archive_name = "PULSE-0.1.1-preview.1-win-x64.zip"
    shutil.copy("docs/receiver-preview.md", app / "TESTING.md")
with (out / "remove.nsh").open("w",encoding="utf-8") as script, zipfile.ZipFile(
    out / archive_name,"w",zipfile.ZIP_DEFLATED) as archive:
    for f in sorted(app.rglob("*"),reverse=True):
        rel = f.relative_to(app)
        if f.is_file():
            archive.write(f,rel)
        cmd = "Delete" if f.is_file() else "RMDir"
        print(f'{cmd} "$INSTDIR\\{rel.as_posix().replace("/",chr(92))}"',file=script)
packages = [out / archive_name]
if not preview:
    packages.append(out / "PULSE-Setup-x64.exe")
    subprocess.run([sys.argv[1] if len(sys.argv)>1 else "makensis","installer.nsi"],check=True)
with (out/"SHA256SUMS.txt").open("w", encoding="ascii") as sums:
    for f in packages:
        print(hashlib.sha256(f.read_bytes()).hexdigest(), f.name, sep="  ", file=sums)
