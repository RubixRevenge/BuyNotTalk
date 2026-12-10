"""Compare a fresh source rebuild to the preserved distribution payloads."""
from pathlib import Path
import re
import sys

def normalize(path):
    text = path.read_text(encoding='utf-8-sig')
    text = re.sub(r'(?m)^\s*\.(?:compileTime|modifyTime)\b[^\n]*\n', '\n', text)
    tabs = {
        'userFlagsRef': r'(?m)^\s*\.flag\b[^\n]*$',
        'variableTable': r'(?ms)^\s*\.variable\b.*?^\s*\.endVariable\b',
        'propertyTable': r'(?ms)^\s*\.property\b.*?^\s*\.endProperty\b',
    }
    for table, entry in tabs.items():
        cap = table[0].upper() + table[1:]
        def reorder(match):
            body = match[2]
            blocks = re.findall(entry, body)
            assert not re.sub(entry, '', body).strip(), table
            return match[1] + '\n' + '\n'.join(sorted(block.strip() for block in blocks)) + '\n' + match[3]
        text = re.sub(rf'(?ms)^(\s*\.{table}\s*\n)(.*?)(^\s*\.end{cap}\b)', reorder, text)
    return tuple(line.strip() for line in text.splitlines() if line.strip())

accepted, release_disassembly, rebuilt = map(Path, sys.argv[1:])
for name in ('BuyNotTalk.esm', 'BuyNotTalk-Wen.esm'):
    reference = accepted / (name if name == 'BuyNotTalk.esm' else 'Wen/' + name)
    assert (rebuilt / name).read_bytes() == reference.read_bytes(), name
pex_files = sorted(p.relative_to(rebuilt) for p in rebuilt.rglob('*.disassemble.pas'))
assert len(pex_files) == 19
assert set(pex_files) == {p.relative_to(release_disassembly) for p in release_disassembly.rglob('*.disassemble.pas')}
for file in pex_files:
    assert normalize(rebuilt / file) == normalize(release_disassembly / file), file
    print('PASS:', file)
print('PASS: both source-built ESMs match accepted bytes; 19 PEX disassemblies match after normalizing timestamps and named declaration ordering.')
