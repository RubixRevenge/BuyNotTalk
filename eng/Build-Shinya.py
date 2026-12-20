"""Reproduce the optional Shinya scene override from a local Starfield master."""
from pathlib import Path
from struct import pack, unpack_from
from hashlib import sha256
import sys

MASTER_HASH = '1dabed00c3f4282dd3bb54d2e9601e40b577d8742d078b7ccef203adbfef0da7'
PLUGIN = 'BuyNotTalk-Shinya.esm'
SCENE = 0x0022EEFE
QUEST = 0x000192D2


def u32(data, offset):
    return unpack_from('<I', data, offset)[0]

def records(data, start, stop):
    while start < stop:
        code = data[start:start + 4]
        size = u32(data, start + 4)
        end = start + size if code == b'GRUP' else start + 24 + size
        if end <= start or end > stop:
            raise ValueError('Invalid record or group extent')
        yield code, start, end
        start = end

def subrecord(code, payload):
    return code + pack('<H', len(payload)) + payload

def group(label, kind, payload):
    return pack('<4sI4sIII', b'GRUP', 24 + len(payload), label, kind, 0, 0) + payload

def read_scene(data):
    for code, start, end in records(data, 0, len(data)):
        if code != b'GRUP' or data[start + 8:start + 12] != b'QUST':
            continue
        for code, start, end in records(data, start + 24, end):
            if code != b'GRUP' or u32(data, start + 8) != QUEST or u32(data, start + 12) != 10:
                continue
            for code, start, end in records(data, start + 24, end):
                if code == b'SCEN' and u32(data, start + 12) == SCENE:
                    return data[start:start + 24], data[start + 24:end]
    raise ValueError('Shinya scene missing under CF02')

def create_plugin(master):
    if sha256(master).hexdigest() != MASTER_HASH:
        raise ValueError('Installed master differs from the audited input')
    header, original = read_scene(master)
    if u32(header, 8) & 0x40000:
        raise ValueError('Unexpected compressed SCEN')
    # Replace only the first dialogue action on the pinned master.
    start, end = 1395, 1530
    opening = original[start:end]
    if sha256(opening).hexdigest() != 'f93a42121717a7d21ac1d22a8a4eea1a414eb1813c5ed67c2b10d32a7b6c76c9':
        raise ValueError('Unexpected opening action')
    link = (subrecord(b'ANAM', pack('<H', 4)) + opening[8:65]
            + subrecord(b'LCEP', pack('<I', SCENE))
            + subrecord(b'INTT', pack('<H', 7))
            + subrecord(b'CITC', bytes(4)) + subrecord(b'ANAM', b''))
    scene = original[:start] + link + original[end:]
    edid = subrecord(b'EDID', b'CF02\0')
    parent = pack('<4sIIIIHH', b'QUST', len(edid), 0x4000, QUEST, 0, 582, 8) + edid
    payload = (subrecord(b'HEDR', pack('<fII', 0.96, 4, 0x800))
               + subrecord(b'CNAM', b'Henry\0')
               + subrecord(b'MAST', b'Starfield.esm\0')
               + subrecord(b'ONAM', pack('<I', SCENE))
               + subrecord(b'INCC', pack('<I', 0)))
    tes4 = pack('<4sIIIIHH', b'TES4', len(payload), 0x101, 0, 0, 0x240, 0) + payload
    override = header[:4] + pack('<I', len(scene)) + header[8:] + scene
    return tes4 + group(b'QUST', 0, parent + group(pack('<I', QUEST), 10, override))

if __name__ == '__main__':
    import mmap
    master_path, output = map(Path, sys.argv[1:])
    with master_path.open('rb') as f, mmap.mmap(f.fileno(), 0, access=mmap.ACCESS_READ) as master:
        plugin = create_plugin(master)
    if sha256(plugin).hexdigest() != 'deeaef9521cb972882c6465530a519940471ca63bdacd4f883209d2eb706f58a':
        raise ValueError('Shinya plugin differs from release')
    with output.open('xb') as f:
        f.write(plugin)
