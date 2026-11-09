"""Independently parse actual generated Codex definitions and verify escaping/ownership."""
import hashlib
import json
from pathlib import Path
import sys
import tomllib

root = Path(sys.argv[1]).resolve()
roles = ["lead_developer", "programmer", "forge_specialist", "tester", "reviewer", "gitflow_queue_steward"]
for role in roles:
    path = root / ("geurts_" + role + ".toml")
    raw = path.read_bytes()
    header, payload = raw.split(b"\r\n", 1)
    assert header == b"# GEURTS-ARCHANGELS format=1 sha256=" + hashlib.sha256(payload).hexdigest().encode()
    data = tomllib.loads(payload.decode("utf-8"))
    assert set(data) == {"name", "description", "developer_instructions", "model", "model_reasoning_effort"}
    assert data["name"] == "geurts_" + role
    assert data["model"] == "gpt-6.1-sol" and data["model_reasoning_effort"] == "high"
    assert "GeurtsGameForgeCommandments/AGENTS.md" in data["developer_instructions"]
    assert "TDLR" in data["developer_instructions"] and "Fun Fact" in data["developer_instructions"]
    assert b"\n" not in raw.replace(b"\r\n", b"")
escaped = tomllib.loads((root / "escaping.toml").read_text(encoding="utf-8"))
expected = (root / "expected-rules.txt").read_text(encoding="utf-8")
assert "\nProject rules:\n" + expected + "\nAdditional role direction:" in escaped["developer_instructions"]
assert escaped["name"] == "geurts_lead_developer"
print(json.dumps({"parsed_roles": len(roles), "escaping": "passed", "ownership": "passed", "crlf": "passed"}))
