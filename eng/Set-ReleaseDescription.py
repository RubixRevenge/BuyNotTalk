"""Apply the 1.0.0 TES4 description to a scratch source build."""
from pathlib import Path
import struct
import sys

VERSION = '1.0.0'

def set_description(plugin):
    data = plugin.read_bytes()
    if data[:4] != b'TES4':
        raise ValueError('Unexpected shared plugin signature')
    header_end = 24 + struct.unpack_from('<I', data, 4)[0]
    old = b'Private BuyNotTalk development prototype.\0'
    new = f'BuyNotTalk {VERSION}\0'.encode()
    field = b'SNAM' + struct.pack('<H', len(old)) + old
    header = data[24:header_end]
    if header.count(field) != 1:
        raise ValueError('Unexpected shared plugin description')
    header = header.replace(field, b'SNAM' + struct.pack('<H', len(new)) + new)
    plugin.write_bytes(data[:4] + struct.pack('<I', len(header)) + data[8:24] + header + data[header_end:])

if __name__ == '__main__':
    set_description(Path(sys.argv[1]))
