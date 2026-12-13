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
with (out / "remove.nsh").open("w",encoding="utf-8") as script, zipfile.ZipFile(
    out / "PULSE-Portable-x64.zip","w",zipfile.ZIP_DEFLATED) as archive:
    for f in sorted(app.rglob("*"),reverse=True):
        rel = f.relative_to(app)
        if f.is_file():
            archive.write(f,rel)
        cmd = "Delete" if f.is_file() else "RMDir"
        print(f'{cmd} "$INSTDIR\\{rel.as_posix().replace("/",chr(92))}"',file=script)
subprocess.run([sys.argv[1] if len(sys.argv)>1 else "makensis","installer.nsi"],check=True)
with (out/"SHA256SUMS.txt").open("w", encoding="ascii") as sums:
    for f in sorted(out.glob("PULSE-*")):
        print(hashlib.sha256(f.read_bytes()).hexdigest(), f.name, sep="  ", file=sums)
