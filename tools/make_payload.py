"""Build the v4 redistribution from the two verified Windows x64 executables."""
import hashlib
import json
import sys
import zipfile
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
BASE = '5523A77A5F163907E168A20CB520A10AE8F871891B2469FC1EDF1A9A136E700D'
RESULT = '3728E6AA5EF42AF96618C2B7D50D5CE1A05B1A49868A4B7C082788A1A2CC52EC'
def checked(path, digest):
    data = Path(path).read_bytes()
    if hashlib.sha256(data).hexdigest().upper() != digest:
        raise ValueError(f'Unexpected build: {path}')
    return data

old, new = checked(sys.argv[1], BASE), checked(sys.argv[2], RESULT)
chunks, blocks = bytearray(), []
for offset in range(0, len(new), 4096):
    data = new[offset:offset + 4096]
    if old[offset:offset + 4096] == data:
        continue
    if blocks and blocks[-1]['offset'] + blocks[-1]['size'] == offset:
        blocks[-1]['size'] += len(data)
    else:
        blocks.append(dict(offset=offset, size=len(data)))
    chunks.extend(data)
info = dict(format=1, version='0.4.0', upstream='v1.10.7', asset='Nextendo-1.10.7-win-x64.zip',
            archiveHash='D3CE900D7124E87DC0495982248387E6BD12F22BB84CF449DB5E8E4433CF9A52',
            baseHash=BASE, resultHash=RESULT, resultSize=len(new), blocks=blocks)
with zipfile.ZipFile(ROOT/'payload'/'MouseAimFix.zip', 'w') as archive:
    for name, data in [('manifest.json', json.dumps(info, indent=2).encode()), ('changes.bin', chunks)]:
        archive.writestr(zipfile.ZipInfo(name), data, zipfile.ZIP_DEFLATED, 9)
    for f in sorted((ROOT/'source'/'licenses').glob('*.txt')):
        archive.writestr(zipfile.ZipInfo('licenses/' + f.name), f.read_bytes(), zipfile.ZIP_DEFLATED, 9)
