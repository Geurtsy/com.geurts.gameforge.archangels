"""Read-only local release checks; Unity and native acceptance remain separate evidence."""
from pathlib import Path
import hashlib
import json
import re
import subprocess
from xml.etree import ElementTree
import tomllib

root = Path(__file__).resolve().parent.parent
package = json.loads((root / 'package.json').read_text(encoding='utf-8'))
capabilities = json.loads((root / 'ForgeCapabilities.json').read_text(encoding='utf-8'))
release = json.loads((root / 'ReleaseDocumentation.json').read_text(encoding='utf-8'))
assert package['name'] == capabilities['packageId'] == release['packageId'] == 'com.geurts.gameforge.archangels'
assert package['displayName'] == 'Geurts Game Forge Archangels'
assert package['version'] == capabilities['packageVersion'] == release['packageVersion'] == '0.1.1'
assert package['dependencies'] == {'com.geurts.gameforge.god': '0.44.0'}
assert capabilities['operations'] == []
assert package['unity'] == '6000.6' and package['unityRelease'] == '3f1'
validation = json.loads((root / 'Documentation~/Validation.json').read_text(encoding='utf-8'))
assert validation['packageId'] == package['name'] and validation['packageVersion'] == package['version']
assert validation['publicationReady'] is True
candidate = validation['testedSourceCommit']
assert re.fullmatch(r'[0-9a-f]{40}', candidate)
tested = validation['testedPackage']
assert tested == {'commit': candidate, 'version': package['version'],
                  'gitUrl': package['repository']['url'] + '#' + candidate}
subprocess.run(['git', 'merge-base', '--is-ancestor', candidate, 'HEAD'], cwd=root, check=True)
subprocess.run(['git', 'diff', '--exit-code', candidate, '--', 'package.json', 'Editor', 'Tests', 'RoleDefinitions~', 'ReadyToUse~', 'Tools~/QueueWorker'],
               cwd=root, check=True)

def evidence_file(relative):
    path = (root / relative).resolve(strict=True)
    assert path.is_relative_to(root / 'Documentation~' / 'Evidence') and path.is_file(), relative
    return path

nunit = ElementTree.parse(evidence_file(validation['testResult'])).getroot()
assert nunit.tag == 'test-run' and nunit.attrib['result'] == 'Passed'
assert all(nunit.attrib[key] == '0' for key in ('failed', 'skipped', 'inconclusive'))
assert int(nunit.attrib['passed']) == validation['passed'] > 0
passed = {item.attrib['fullname'] for item in nunit.findall('.//test-case[@result="Passed"]')}
assert set(validation['passedTests']) == passed and len(passed) == validation['passed']
compiler = json.loads(evidence_file(validation['compilerReport']).read_bytes())
assert compiler['testedSourceCommit'] == candidate and compiler['unityVersion'] == validation['unityVersion']
assert compiler['diagnosticPolicy'] == 'native-default-diagnostics-v1'
assert compiler['diagnostics'] == 0 and compiler['inputsUnchanged'] is True and compiler['policyCopiesUnchanged'] is True
assert {'Geurts.GameForge.Archangels.Editor', 'Geurts.GameForge.Archangels.Editor.Tests'}.issubset(compiler['assemblies'])
assert len(set(compiler['assemblies'])) == compiler['assemblyCount'] > 0
worker = evidence_file(validation['workerTestReport']).read_text(encoding='utf-8-sig')
assert re.search(r'(?m)^OK\s*$', worker), 'Worker regression evidence lacks a passing outcome'
for document in (*release['currentDocuments'], *release['historicalDocuments']):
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
