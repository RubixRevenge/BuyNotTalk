"""Create the v1.1.0 distribution from the exact runtime-qualified archive."""
import hashlib
import json
from pathlib import Path
import shutil
import subprocess
import sys
import xml.etree.ElementTree as ET

CANDIDATE = '765053592F777C760C6C9880673CFF7EC7C78587E61EF42D63CEDE14413F06D0'
VERSION = '1.1.0'
METADATA = 'fomod/info.xml'


def digest(file):
    return hashlib.sha256(file.read_bytes()).hexdigest().upper()


def inventory(root):
    return {p.relative_to(root).as_posix(): (p.stat().st_size, digest(p))
            for p in sorted(root.rglob('*')) if p.is_file()}


def build(candidate, output):
    candidate = candidate.resolve(strict=True)
    output = output.resolve()
    if digest(candidate) != CANDIDATE:
        raise ValueError('Expected the runtime-qualified v1.1.0-dev.1 archive')
    output.mkdir()
    baseline = output / 'baseline'
    package = output / 'package'
    extracted = output / 'extracted'
    subprocess.run(['7z', 'x', str(candidate), f'-o{baseline}'], check=True)
    shutil.copytree(baseline, package)

    metadata = package / METADATA
    tree = ET.parse(metadata)
    version = tree.find('Version')
    if version.text != '1.1.0-dev.1':
        raise ValueError('Unexpected candidate metadata version')
    version.text = VERSION
    tree.write(metadata, encoding='utf-8')

    archive = output / f'BuyNotTalkv{VERSION}.7z'
    files = inventory(package)
    subprocess.run(['7z', 'a', '-t7z', '-mx=9', '-mmt=1', '-mtm=off', '-mtc=off',
                    '-mta=off', str(archive), *files], cwd=package, check=True)
    subprocess.run(['7z', 't', str(archive)], check=True)
    subprocess.run(['7z', 'x', str(archive), f'-o{extracted}'], check=True)
    if files != inventory(extracted):
        raise ValueError('Archive contents differ from the packaging tree')
    expected = inventory(baseline)
    expected[METADATA] = files[METADATA]
    if files != expected or ET.parse(extracted / METADATA).findtext('Version') != VERSION:
        raise ValueError('The release changed files beyond the qualified metadata version')

    manifest = {
        'version': VERSION, 'archive': archive.name, 'bytes': archive.stat().st_size,
        'sha256': digest(archive), 'qualifiedCandidateSHA256': CANDIDATE,
        'files': [{'path': name, 'bytes': size, 'sha256': sha}
                  for name, (size, sha) in files.items()],
    }
    (output / 'manifest.json').write_text(json.dumps(manifest, indent=2) + '\n', encoding='utf-8')
    print(f"{manifest['sha256']}  {archive.name}")


if __name__ == '__main__':
    build(*map(Path, sys.argv[1:]))
