"""FIX-RT-302: bind draft assets to the trusted workflow and exact tag."""
import hashlib
import json
from pathlib import Path
import re
import sys
import zipfile

REPO = 'Turismo7-Project/Turismo7'


def verify_run(run, run_id, commit, tag):
    expected = dict(id=int(run_id), head_sha=commit, head_branch=tag,
                    path='.github/workflows/ci-package-release.yml',
                    event='workflow_dispatch', status='completed', conclusion='success')
    for key, value in expected.items():
        if run.get(key) != value:
            raise ValueError('Unexpected workflow field: ' + key)
    if run['head_repository']['full_name'] != REPO:
        raise ValueError('Unexpected source repository')


# FIX-RT-305: require full coverage before creating any GitHub draft.
def verify_contents(z, prefix):
    index = prefix + 'SHA256SUMS.txt'
    expected = {index}
    for line in z.read(index).decode('utf-8-sig').splitlines():
        digest, sep, path = line.partition('  ')
        name = prefix + path
        if (not sep or not re.fullmatch('[0-9a-f]{64}', digest)
                or name in expected or '\\' in path or ':' in path
                or any(part in ('', '.', '..') or part.endswith((' ', '.'))
                       for part in path.split('/'))):
            raise ValueError('Invalid checksum entry')
        expected.add(name)
        with z.open(name) as stream:
            if hashlib.file_digest(stream, 'sha256').hexdigest() != digest:
                raise ValueError('Content mismatch: ' + path)
    if expected != set(z.namelist()):
        raise ValueError('Unlisted ZIP entry')


def verify_package(folder, commit, tag, run_id):
    version = tag.removeprefix('v')
    package = folder / f'Turismo7-{version}-Windows-x64.zip'
    checksum = (folder / 'Turismo7-SHA256.txt').read_text(encoding='utf-8-sig')
    with package.open('rb') as f:
        digest = hashlib.file_digest(f, 'sha256').hexdigest()
    if checksum.splitlines() != [digest + '  ' + package.name]:
        raise ValueError('Checksum must identify exactly the selected ZIP')
    filename = 'Turismo7-BuildManifest.json'
    manifest = (folder / filename).read_bytes()
    expected = dict(product='Turismo7', platform='Windows x64', flavor='Release',
                    commit=commit, renderer_commit=commit, version=version,
                    launcher_version=version, generation='turismo7-relaunch',
                    run_id=run_id, pipeline=f'https://github.com/{REPO}/actions/runs/{run_id}')
    info = json.loads(manifest)
    for key, value in expected.items():
        if info.get(key) != value:
            raise ValueError('Unexpected manifest field: ' + key)
    with zipfile.ZipFile(package) as z:
        prefix = package.stem + '/'
        names = z.namelist()
        if len(names) != len(set(n.casefold() for n in names)):
            raise ValueError('Duplicate ZIP paths')
        verify_contents(z, prefix)
        if z.read(prefix + filename) != manifest:
            raise ValueError('Embedded manifest differs')
        for path, key in [('Turismo7.exe', 'launcher_sha256'),
                          ('libs/libSceVideoOut.prx', 'renderer_sha256')]:
            with z.open(prefix + path) as f:
                if hashlib.file_digest(f, 'sha256').hexdigest() != info[key]:
                    raise ValueError('Unexpected component hash: ' + path)


if __name__ == '__main__':
    run_id, commit, tag = sys.argv[1:]
    if not re.fullmatch('[1-9][0-9]*', run_id) or tag != 'v1.0.0':
        raise ValueError('Invalid release selection')
    verify_run(json.load(sys.stdin), run_id, commit, tag)
    verify_package(Path('release'), commit, tag, run_id)
