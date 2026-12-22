"""FEAT-RT-300: offline review archive with pinned dependency sources."""
import hashlib
import json
from pathlib import Path
import shutil
import subprocess
import sys
from zipfile import ZipFile, ZIP_DEFLATED

BASE = 'd38130f8777c22bd7073cd52d031d93886412018'
DIGEST = 'd5c26966be0aebd37c44d28f84b9be0aa71176750c7cd299052e0572397122b9'


def snapshot(archive, dest):
    with archive.open('rb') as f:
        if hashlib.file_digest(f, 'sha256').hexdigest() != DIGEST:
            raise ValueError('Unexpected baseline archive')
    commit = subprocess.check_output(['git', 'rev-parse', 'HEAD'], text=True).strip()
    tree = subprocess.check_output(['git', 'ls-tree', '-rz', commit]).decode()
    links = {}
    for entry in tree.strip('\0').split('\0'):
        meta, path = entry.split('\t', 1)
        if meta.startswith('160000'):
            links['Turismo7/' + path] = meta.split()[2]
    with ZipFile(archive) as source:
        metadata = json.loads(source.read('SOURCE-MANIFEST.json').decode('utf-8-sig'))
        revisions = {r['path']: r['commit'] for r in metadata['source_revisions']}
        if revisions['Turismo7'] != BASE or len(links) != 51 or any(
                revisions.get(k) != v for k, v in links.items()):
            raise ValueError('Refresh dependency sources before building this revision')
        prefixes = tuple(k + '/' for k in links)
        with dest.open('xb') as stream:
            subprocess.run(['git', 'archive', '--format=zip', '--prefix=Turismo7/', commit],
                           stdout=stream, check=True)
        with ZipFile(dest, 'a', ZIP_DEFLATED) as out:
            for entry in source.infolist():
                name = entry.filename
                if entry.is_dir():
                    continue
                if name.startswith(prefixes) or not name.startswith('Turismo7/'):
                    target = name if name.startswith(prefixes) else 'baseline/' + name
                    with source.open(entry) as src, out.open(target, 'w') as dst:
                        shutil.copyfileobj(src, dst)
            out.writestr('REVISION.json', json.dumps(dict(commit=commit, gitlinks=links,
                         baseline_sha256=DIGEST, purpose='internal review only'), indent=2))
    with ZipFile(dest) as result:
        names = result.namelist()
        if len(names) != len(set(names)) or result.testzip() or any(
                not any(n.startswith(p) and n != p for n in names) for p in prefixes):
            raise ValueError('Incomplete archive')
        print(commit, len(names), 'entries verified')
    with dest.open('rb') as f:
        print(hashlib.file_digest(f, 'sha256').hexdigest(), dest.name)


if __name__ == '__main__':
    snapshot(Path(sys.argv[1]), Path(sys.argv[2]))
