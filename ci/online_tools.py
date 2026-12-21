"""FEAT-RT-270: assemble the private-session tools without any operator data."""
from pathlib import Path
import hashlib
import shutil
import subprocess
import sys
import urllib.request
import zipfile

VERSION = "24.22.3"
DIGEST = "e612af99f626ab415ea225af6bce5c971feb448cb5cae250bb1c3fa50c5f7d9f"


def build(out, cache):
    out.mkdir(parents=True, exist_ok=True)
    name = f"node-v{VERSION}-win-x64"
    if not cache.exists():
        cache.parent.mkdir(parents=True, exist_ok=True)
        urllib.request.urlretrieve(f"https://nodejs.org/dist/v{VERSION}/{name}.zip", cache)
    if hashlib.sha256(cache.read_bytes()).hexdigest() != DIGEST:
        raise ValueError("Node.js archive checksum mismatch")
    with zipfile.ZipFile(cache) as bundle:
        for source, target in (("node.exe", "node.exe"), ("LICENSE", "Node-LICENSE.txt")):
            (out / target).write_bytes(bundle.read(name + "/" + source))
    relay = Path("build/online-relay")
    subprocess.run(["dotnet", "publish", "server/relay/Turismo7Relay.csproj", "-c", "Release",
                    "--no-self-contained", "-o", str(relay)], check=True)
    for suffix in (".dll", ".deps.json", ".runtimeconfig.json", ".exe"):
        shutil.copyfile(relay / ("Turismo7Relay" + suffix), out / ("Turismo7Relay" + suffix))


if __name__ == "__main__":
    build(Path(sys.argv[1]), Path(sys.argv[2]) if len(sys.argv)>2 else Path(f"build/node-{VERSION}.zip"))
