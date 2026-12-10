"""Add the 1.0.0 license and notices without replacing gameplay payloads."""
from hashlib import sha256
from pathlib import Path
from shutil import copytree
import subprocess
import sys
import xml.etree.ElementTree as ET

FROZEN = '7585d53b2b3fe22170bd07f36fadaa3d1afcc94f84f3d547d94d452c21c7fa9d'
ARCHIVE = 'BuyNotTalkv1.0.0.7z'
NOTICES = ('LICENSE.txt', 'DISTRIBUTION-NOTICE.txt', 'THIRD-PARTY-NOTICES.txt')

def main(input_archive, output):
    source = input_archive.resolve(strict=True)
    output = output.resolve()
    if sha256(source.read_bytes()).hexdigest() != FROZEN:
        raise ValueError('The input must be the frozen 1.0.0 production archive')
    output.mkdir()
    baseline = output / 'baseline'
    package = output / 'package'
    subprocess.run(['7z', 'x', str(source), f'-o{baseline}'], check=True)
    copytree(baseline, package)

    notices = Path(__file__).resolve().parent.parent / "distribution" / "1.0.0"
    for name in NOTICES:
        notice = (notices / name).read_text(encoding='utf-8')
        (package / name).write_text(notice, encoding='utf-8', newline='\n')

    info = package / 'fomod/info.xml'
    metadata = ET.parse(info)
    if metadata.findtext('Version') != '1.0.0':
        raise ValueError('Unexpected FOMOD version')
    metadata.find('Author').text = 'InsaneGizzardSauce'
    metadata.find('Description').text = (
        'Source-available noncommercial freeware. See LICENSE.txt in the archive.'
    )
    metadata.write(info, encoding='utf-8', xml_declaration=False)

    paths = sorted(p.relative_to(package).as_posix() for p in package.rglob('*') if p.is_file())
    archive = output / ARCHIVE
    subprocess.run(['7z', 'a', '-t7z', '-mx=9', '-mmt=1', '-mtm=off', '-mtc=off', '-mta=off',
                    str(archive), *paths], cwd=package, check=True)
    subprocess.run(['7z', 't', str(archive)], check=True)
    subprocess.run(['7z', 'x', str(archive), f'-o{output / "extracted"}'], check=True)
    print(f'{sha256(archive.read_bytes()).hexdigest().upper()}  {archive.name}')

if __name__ == '__main__':
    main(*map(Path, sys.argv[1:]))
