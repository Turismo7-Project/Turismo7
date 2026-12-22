"""FEAT-RT-297: regressions in the active delivery path."""
import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]


class RelaunchTests(unittest.TestCase):
    def test_no_legacy_repository_in_active_build(self):
        files = [ROOT / '.gitmodules', *ROOT.glob('.github/workflows/*.yml'),
                 *ROOT.glob('ci/*.py'), *ROOT.glob('ci/*.ps1')]
        for path in files:
            with self.subTest(path=path):
                self.assertNotIn('rygt-team/', path.read_text().lower())

    def test_generation_matches_launcher(self):
        version = (ROOT / 'loader/Version.cs').read_text()
        generation = re.search(r'const string Generation = "([^"]+)"', version)[1]
        self.assertEqual(generation, 'turismo7-relaunch')
        self.assertIn(f"generation='{generation}'", (ROOT / 'ci/package.py').read_text())

    def test_distribution_requires_draft(self):
        script = (ROOT / '.github/workflows/publish-release.yml').read_text()
        self.assertIn('options=(--draft)', script)
        self.assertIn('"${options[@]}"', script)
        self.assertNotIn('gh release edit', script)
