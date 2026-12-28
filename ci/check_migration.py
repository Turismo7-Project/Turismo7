"""FEAT-RT-301: exercise file migration without launching either executable."""
import hashlib
import json
from pathlib import Path
import subprocess
import sys
import tempfile
import zipfile

ROOT = Path(__file__).resolve().parents[1]
BASE = '519739799e626fe2f79d96502d53b0a826321f6008208f0ec62251f5e6680c78'


def check(archive, candidate=None):
    with archive.open('rb') as stream:
        if hashlib.file_digest(stream, 'sha256').hexdigest() != BASE:
            raise ValueError('Wrong 2.0.1 archive')
    with tempfile.TemporaryDirectory() as tmp:
        old, new, backup = [Path(tmp) / d for d in ('old', 'new', 'backup')]
        old.mkdir()
        new.mkdir()
        manifest = 'Turismo7-BuildManifest.json'
        with zipfile.ZipFile(archive) as z:
            for name in ('Turismo7.exe', manifest):
                (old / name).write_bytes(z.read('Turismo7-2.0.1-Windows-x64/' + name))
        if candidate:
            for name in ('Turismo7.exe', manifest):
                (new / name).write_bytes((candidate / name).read_bytes())
        else:
            print('Fixture destination, no production binary')
            data = b'only for file copy tests'
            (new / 'Turismo7.exe').write_bytes(data)
            (new / manifest).write_text(json.dumps(dict(
                product='Turismo7', version='1.0.0', generation='turismo7-relaunch',
                platform='Windows x64', flavor='Release',
                launcher_sha256=hashlib.sha256(data).hexdigest())))
        save = Path('user/savedata/slot [1]/save.bin')
        ini = Path('CUSA24769.RyGT.ini')
        (old / save).parent.mkdir(parents=True)
        (old / save).write_bytes(bytes(range(256)))
        (old / ini).write_bytes(b'[General]\r\n')
        (old / 'extra.dll').write_bytes(b'not data')

        def run(expected, target=new):
            result = subprocess.run(['pwsh', '-NoProfile', '-File', ROOT / 'tools/Migrate-Turismo7.ps1',
                                     old, target, backup], capture_output=True, text=True)
            if (result.returncode == 0) != expected:
                raise RuntimeError(result.stdout + result.stderr)

        # DIAG-RT-304: reject mismatched installations before touching player data.
        def reject_change(path, payload):
            original = path.read_bytes()
            try:
                path.write_bytes(payload)
                run(False)
                if backup.exists() or (new / save).exists() or (new / ini).exists():
                    raise RuntimeError('Invalid installation changed player files')
            finally:
                path.write_bytes(original)

        for folder in (old, new):
            exe = folder / 'Turismo7.exe'
            reject_change(exe, exe.read_bytes() + b'changed')
        metadata = json.loads((new / manifest).read_text(encoding='utf-8-sig'))
        for key, value in [('generation', 'legacy'), ('version', '2.0.1'),
                           ('flavor', 'Diagnostics'), ('platform', 'Linux')]:
            reject_change(new / manifest, json.dumps({**metadata, key: value}).encode())

        # FIX-RT-303: refuse overlap in either direction before writing.
        run(False, old / 'nested')
        run(False, old)
        run(False, backup)
        rogue = old / save.parent / 'unexpected.EXE'
        rogue.write_bytes(b'program')
        run(False)
        rogue.unlink()
        if backup.exists() or (new / save).exists():
            raise RuntimeError('Rejected input created files')
        (new / ini).write_bytes(b'keep')
        run(False)
        if (new / ini).read_bytes() != b'keep' or backup.exists() or (new / save).exists():
            raise RuntimeError('Conflict modified files')
        (new / ini).unlink()
        # A file occupying the destination directory makes the write fail.
        obstruction = new / 'user'
        obstruction.write_bytes(b'keep')
        run(False)
        if obstruction.read_bytes() != b'keep' or (new / ini).exists():
            raise RuntimeError('Failed write touched destination files')
        if (backup / save).read_bytes() != (old / save).read_bytes():
            raise RuntimeError('Backup was not complete before the write')
        obstruction.unlink()
        run(True)
        run(True)
        for dest in (backup, new):
            for name in (save, ini):
                if (dest / name).read_bytes() != (old / name).read_bytes():
                    raise RuntimeError('Lost data')
            if (dest / 'extra.dll').exists():
                raise RuntimeError('Unexpected library')
        # A partially populated destination may be safely completed.
        (new / save).unlink()
        run(True)
        if (new / save).read_bytes() != (old / save).read_bytes():
            raise RuntimeError('Missing file was not recovered')
        if list(Path(tmp).rglob('.turismo7-*.tmp')):
            raise RuntimeError('Migration left temporary files')
        (new / save).unlink()
        (backup / save).write_bytes(b'corrupt')
        run(False)
        if (new / save).exists():
            raise RuntimeError('Corrupt backup accepted')
        print('16 migration scenarios passed')


if __name__ == '__main__':
    check(*map(Path, sys.argv[1:]))
