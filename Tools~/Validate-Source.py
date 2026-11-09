"""Read-only local release checks; Unity and native acceptance remain separate evidence."""
from pathlib import Path
import hashlib
import json
import re
import sys
import tomllib

root = Path(__file__).resolve().parent.parent
package = json.loads((root / 'package.json').read_text(encoding='utf-8'))
capabilities = json.loads((root / 'ForgeCapabilities.json').read_text(encoding='utf-8'))
release = json.loads((root / 'ReleaseDocumentation.json').read_text(encoding='utf-8'))
assert package['name'] == capabilities['packageId'] == release['packageId'] == 'com.geurts.gameforge.archangels'
assert package['displayName'] == 'Geurts Game Forge Archangels'
assert package['version'] == capabilities['packageVersion'] == release['packageVersion'] == '0.1.0'
assert package['dependencies'] == {'com.geurts.gameforge.god': '0.44.0'}
assert capabilities['operations'] == []
assert package['unity'] == '6000.6' and package['unityRelease'] == '3f1'
validation = json.loads((root / 'Documentation~/Validation.json').read_text(encoding='utf-8'))
for item in validation['evidence']:
    artifact = root / item['path']
    assert artifact.is_file() and hashlib.sha256(artifact.read_bytes()).hexdigest() == item['sha256'], item['path'] + ': evidence drift'
for item in validation['compilerDiagnostics']['currentOwnSourceCompile']['sourceFiles']:
    assert hashlib.sha256((root / item['path']).read_bytes()).hexdigest() == item['sha256'], item['path'] + ': compiled source changed'
for document in release['currentDocuments']:
    assert (root / document).is_file(), document
fingerprint = hashlib.sha256()
for path in sorted(root.rglob('*')):
    relative = path.relative_to(root)
    if '.git' in relative.parts or '__pycache__' in relative.parts or not path.is_file():
        continue
    assert len(str(path)) <= 259, str(path)
    raw = path.read_bytes()
    if relative.parts[:2] == ('Documentation~', 'Evidence'):
        continue  # Preserve generated acceptance artifacts byte-for-byte.
    assert b'\n' not in raw.replace(b'\r\n', b''), str(relative) + ': mixed/LF authoring'
    text = raw.decode('utf-8')
    if path.suffix == '.cs':
        assert 'IMPORTANT:' in text and '/// <summary>' in text, str(relative)
    if relative.parts[0] in {'Editor', 'RoleDefinitions~'} and path.suffix in {'.cs', '.asmdef', '.xml', '.md'}:
        fingerprint.update(relative.as_posix().encode() + b'\0' + raw.replace(b'\r\n', b'\n') + b'\0')
    if path.suffix == '.toml':
        header, payload = raw.split(b'\r\n', 1)
        assert header == b'# GEURTS-ARCHANGELS format=1 sha256=' + hashlib.sha256(payload).hexdigest().encode(), str(relative)
        data = tomllib.loads(payload.decode())
        assert 'model' not in data and 'model_reasoning_effort' not in data
        assert 'GeurtsGameForgeCommandments/AGENTS.md' in data['developer_instructions']
        assert not {'mcp_servers', 'sandbox_mode', 'approval_policy', 'model_provider'} & data.keys()
    if path.suffix == '.md':
        for target in re.findall(r'\]\(([^)]+)\)', text):
            if '://' in target or target.startswith('#'):
                continue
            assert (path.parent / target.split('#', 1)[0]).exists(), str(relative) + ': ' + target
native = root / 'ReadyToUse~/.codex/agents'
assert len(list(native.glob('*.toml'))) == 5, 'Five ready-to-use core files required'
assert (root / 'ReadyToUse~/Optional/geurts_gitflow_queue_steward.toml').is_file()
print(json.dumps({'package': package['name'], 'version': package['version'], 'sourceFingerprint': fingerprint.hexdigest(), 'sourceChecks': 'passed', 'nativeRoleFiles': 6}))
