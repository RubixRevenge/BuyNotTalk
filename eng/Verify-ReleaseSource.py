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
    lines = (line.strip() for line in text.splitlines() if line.strip())
    text = '\n'.join(lines)

    def normalize_state(match):
        pattern = r'(?ms)^\.function\b.*?^\.endFunction\b[^\n]*'

        def normalize_labels(function):
            labels = {}

            def label(token):
                return labels.setdefault(token[0], f'_label{len(labels)}')

            return re.sub(r'\b_label\d+\b', label, function)

        functions = re.findall(pattern, match[2])
        assert not re.sub(pattern, '', match[2]).strip(), 'Unexpected state content'
        return match[1] + '\n'.join(sorted(map(normalize_labels, functions))) + '\n' + match[3]

    text = re.sub(r'(?ms)^(\.state\b[^\n]*\n)(.*?)(^\.endState\b[^\n]*)',
                  normalize_state, text)
    return tuple(re.sub(r'[ 	]+(?=;@line\b)', ' ', text).splitlines())

accepted, release_disassembly, rebuilt = map(Path, sys.argv[1:4])
expected_scripts = int(sys.argv[4]) if len(sys.argv) == 5 else 37
plugins = ['BuyNotTalk.esm', 'Wen/BuyNotTalk-Wen.esm']
if expected_scripts == 37:
    plugins.append("Shinya/BuyNotTalk-Shinya.esm")
if expected_scripts in (29, 37):
    plugins.append('Veronica/BuyNotTalk-Veronica.esm')
for relative in plugins:
    name = Path(relative).name
    reference = accepted / relative
    assert (rebuilt / name).read_bytes() == reference.read_bytes(), name
pex_files = sorted(p.relative_to(rebuilt) for p in rebuilt.rglob('*.disassemble.pas'))
assert len(pex_files) == expected_scripts
assert set(pex_files) == {p.relative_to(release_disassembly) for p in release_disassembly.rglob('*.disassemble.pas')}
for file in pex_files:
    assert normalize(rebuilt / file) == normalize(release_disassembly / file), file
    print('PASS:', file)
print(f'PASS: {len(plugins)} source-built ESMs match accepted bytes; {expected_scripts} PEX disassemblies match after normalizing timestamps and named declaration ordering.')
