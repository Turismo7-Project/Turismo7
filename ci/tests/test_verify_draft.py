"""FIX-RT-302: local draft checks, never publish test assets."""
import hashlib
import json
from pathlib import Path
import tempfile
import unittest
import zipfile

from ci.verify_draft import REPO, verify_package, verify_run


class DraftChecks(unittest.TestCase):
    def setUp(self):
        tmp = tempfile.TemporaryDirectory()
        self.addCleanup(tmp.cleanup)
        self.root = Path(tmp.name)
        self.sha = 'a' * 40
        self.tag = 'v1.0.0'
        self.run = dict(id=123, head_sha=self.sha, head_branch=self.tag,
                        path='.github/workflows/ci-package-release.yml',
                        event='workflow_dispatch', status='completed', conclusion='success',
                        head_repository={'full_name': REPO})
        self.zip = self.root / 'Turismo7-1.0.0-Windows-x64.zip'
        self.sums = self.root / 'Turismo7-SHA256.txt'
        self.manifest = self.root / 'Turismo7-BuildManifest.json'

    def build(self, launcher=b'app', extra=False, corrupt=False, **fields):
        info = dict(product='Turismo7', platform='Windows x64', flavor='Release',
                    version='1.0.0', launcher_version='1.0.0', generation='turismo7-relaunch',
                    commit=self.sha, renderer_commit=self.sha, run_id='123',
                    pipeline=f'https://github.com/{REPO}/actions/runs/123',
                    launcher_sha256=hashlib.sha256(b'app').hexdigest(),
                    renderer_sha256=hashlib.sha256(b'gpu').hexdigest())
        info.update(fields)
        self.manifest.write_text(json.dumps(info))
        prefix = self.zip.stem + '/'
        with zipfile.ZipFile(self.zip, 'w') as z:
            z.writestr(prefix + self.manifest.name, self.manifest.read_bytes())
            z.writestr(prefix + 'Turismo7.exe', launcher)
            z.writestr(prefix + 'libs/libSceVideoOut.prx', b'gpu')
            # FIX-RT-305: cover a component outside the two primary hashes.
            z.writestr(prefix + 'data.txt', b'data')
            sums = ''.join(hashlib.sha256(z.read(n)).hexdigest() + '  ' +
                           n[len(prefix):] + '\n' for n in z.namelist())
            if corrupt:
                sums = sums.replace(hashlib.sha256(b'data').hexdigest(), '0' * 64)
            z.writestr(prefix + 'SHA256SUMS.txt', sums)
            if extra:
                z.writestr(prefix + 'unexpected.txt', b'extra')
        self.sums.write_text(hashlib.sha256(self.zip.read_bytes()).hexdigest() + '  ' + self.zip.name + '\n')

    def check(self):
        verify_run(self.run, '123', self.sha, self.tag)
        verify_package(self.root, self.sha, self.tag, '123')

    def test_full_inventory(self):
        for option in ('extra', 'corrupt'):
            with self.subTest(option=option):
                self.build(**{option: True})
                with self.assertRaises(ValueError):
                    self.check()

    def test_valid(self):
        self.build()
        self.check()

    def test_wrong_run(self):
        self.build()
        for field, value in [('id', 456), ('head_branch', 'main'), ('path', 'other.yml'),
                             ('head_sha', 'b' * 40), ('conclusion', 'failure'),
                             ('head_repository', {'full_name': 'fork/test'})]:
            with self.subTest(field=field), self.assertRaises(ValueError):
                verify_run(dict(self.run, **{field: value}), '123', self.sha, self.tag)

    def test_extra_checksum(self):
        self.build()
        self.sums.write_text(self.sums.read_text() * 2)
        with self.assertRaises(ValueError):
            self.check()

    def test_manifest_substitution(self):
        self.build()
        self.manifest.write_bytes(self.manifest.read_bytes() + b' ')
        with self.assertRaises(ValueError):
            self.check()

    def test_replaced_launcher(self):
        self.build(launcher=b'changed')
        with self.assertRaises(ValueError):
            self.check()

    def test_wrong_generation(self):
        self.build(generation='old')
        with self.assertRaises(ValueError):
            self.check()
