"""Reproduce the 1.0.0 Wen optional Small Master from the qualified game master."""
from pathlib import Path
from struct import pack, unpack_from
from hashlib import sha256
import sys

MASTER_HASH = '1dabed00c3f4282dd3bb54d2e9601e40b577d8742d078b7ccef203adbfef0da7'
PLUGIN = 'BuyNotTalk-Wen.esm'
SCENE = 0x002A0F08
QUEST = 0x00013497
ACTOR = 0x00012489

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
    raise ValueError('Wen greeting not found under DialogueUCNewAtlantis')

def create_plugin(master):
    if sha256(master).hexdigest() != MASTER_HASH:
        raise ValueError('Installed master differs from the audited input')
    header, original = read_scene(master)
    if u32(header, 8) & 0x40000:
        raise ValueError('Unexpected compressed SCEN')
    cursor = 0
    conditions = []
    while cursor < len(original):
        code = original[cursor:cursor + 4]
        size = unpack_from('<H', original, cursor + 4)[0]
        if code == b'XXXX':
            raise ValueError('Unexpected extended SCEN subrecord')
        end = cursor + 6 + size
        if code == b'CTDA':
            conditions.append((end, original[cursor + 6:end]))
        cursor = end
    if cursor != len(original) or len(conditions) != 1:
        raise ValueError('Unexpected original scene conditions')
    insertion, condition = conditions[0]
    if condition != pack('<IfIIIIII', 0, 1.0, 72, ACTOR, 0, 0, 0, 0xffffffff):
        raise ValueError('Expected a single exact Wen identity condition')
    # Keep GetIsID(Wen) == 1 and AND it with GetIsID(Wen) == 0.
    # No actor satisfies both. This does not persist any changes to dialogue history.
    exclusion = subrecord(b'CTDA', condition[:4] + pack('<f', 0.0) + condition[8:])
    scene = original[:insertion] + exclusion + original[insertion:]
    payload = (subrecord(b'HEDR', pack('<fII', 0.96, 3, 0x800))
               + subrecord(b'CNAM', b'Henry\0')
               + subrecord(b'MAST', b'Starfield.esm\0')
               + subrecord(b'ONAM', pack('<I', SCENE))
               + subrecord(b'INCC', pack('<I', 0)))
    tes4 = pack('<4sIIIIHH', b'TES4', len(payload), 0x101, 0, 0, 0x240, 0) + payload
    override = header[:4] + pack('<I', len(scene)) + header[8:] + scene
    return tes4 + group(b'QUST', 0, group(pack('<I', QUEST), 10, override))

if __name__ == '__main__':
    master_path, output = map(Path, sys.argv[1:])
    with output.open('xb') as plugin:
        plugin.write(create_plugin(master_path.read_bytes()))
