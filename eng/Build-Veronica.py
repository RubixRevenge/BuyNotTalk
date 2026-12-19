"""Taiyo trigger-only small master. Match Bethesda's EDID-only partial CELL containers."""
from pathlib import Path
from hashlib import sha256
from struct import pack
import sys
trigger=0x275362
cell=0x27a9a4
route=[(b'CELL',0),(pack('<I',2),2),(pack('<I',3),3),(pack('<I',cell),6),(pack('<I',cell),9)]
def sub(tag,b):
    return tag+pack('<H',len(b))+b
def record(tag,flags,i,body,version=576):
    return pack('<4sIIIIHH',tag,len(body),flags,i,0,version,0)+body
def group(level,body):
    label,kind=route[level]
    return pack('<4sI4sIII',b'GRUP',24+len(body),label,kind,0,0)+body
def source(master_path):
    import mmap
    with master_path.open('rb') as f, mmap.mmap(f.fileno(),0,access=mmap.ACCESS_READ) as master:
        key=pack('<4sIII',b'REFR',193,0,trigger)
        offset=master.find(key)
        if offset < 0: raise ValueError('Taiyo trigger missing')
        raw=master[offset:offset+217]
    assert raw[:16]==pack('<4sIII',b'REFR',193,0,trigger)
    assert sha256(raw[24:]).hexdigest()=='b4debd5db35714dd6acf2b9b2fa7a02468341e6cedfd749d77c3aec6c26898db'
    return raw
def build(master_path):
    raw=source(master_path)
    target=b'StageToSet\x03\x01'+pack('<i',100)
    assert raw.count(target)==1
    ref=raw[:16]+bytes(4)+raw[20:].replace(target,target[:-4]+pack('<i',-1))
    parent=record(b'CELL',0x4000,cell,sub(b'EDID',b'SettleTaiyoStore\0'))
    header=record(b'TES4',0x101,0,sub(b'HEDR',pack('<fII',0.96,7,0x800))+sub(b'CNAM',b'Henry\0')+
                  sub(b'MAST',b'Starfield.esm\0')+sub(b'ONAM',pack('<I',trigger))+sub(b'INCC',bytes(4)))
    return header+group(0,group(1,group(2,parent+group(3,group(4,ref)))))

if __name__ == '__main__':
    master, output = map(Path, sys.argv[1:])
    plugin = build(master)
    expected = '8cdc29e9f57ccecdce06513a14ac2b35f653ee103dc4337d351595ae300c8a29'
    if sha256(plugin).hexdigest() != expected:
        raise ValueError('Unexpected Taiyo override bytes')
    with output.open('xb') as stream:
        stream.write(plugin)
