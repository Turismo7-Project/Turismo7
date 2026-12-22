#!/usr/bin/env bash
# FEAT-RT-300: run after provisioning the build tools, from the checkout root.
set -euo pipefail
tmp=$(mktemp -d)
trap 'rm -rf -- "$tmp"' EXIT
cc -Wall -Wextra -Werror ci/offline-run.c -o "$tmp/offline"
"$tmp/offline" python3 - <<'PY'
import socket
for family in (socket.AF_INET, socket.AF_INET6):
    for kind in (socket.SOCK_STREAM, socket.SOCK_DGRAM):
        try:
            socket.socket(family, kind).close()
        except PermissionError:
            continue
        raise SystemExit("Network isolation failed")
print("IPv4/IPv6 TCP/UDP denied")
PY
"$tmp/offline" python3 -B -m unittest discover -s ci/tests -v
"$tmp/offline" pwsh -NoProfile -File ci/test-update-policy.ps1
"$tmp/offline" pwsh -NoProfile -File ci/test-player-backup.ps1
"$tmp/offline" cmake --preset linux-release-cli
"$tmp/offline" cmake --build --preset linux-release-cli --parallel 2
"$tmp/offline" ctest --test-dir build/linux-release-cli --output-on-failure --no-tests=error --output-junit "$PWD/converter-tests.xml"
