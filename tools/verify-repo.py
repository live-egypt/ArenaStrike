#!/usr/bin/env python3
"""Static repository guardrails; intentionally not a substitute for tests/SAST."""
from pathlib import Path
import re
import sys

ROOT = Path(__file__).resolve().parents[1]
failures = []

def check(condition: bool, message: str) -> None:
    if condition:
        print(f"VERIFY OK: {message}")
    else:
        print(f"VERIFY FAIL: {message}")
        failures.append(message)

def code_only(text: str) -> str:
    # Strip comments and literals before checking code-level forbidden symbols.
    text = re.sub(r'/\*.*?\*/', ' ', text, flags=re.S)
    text = re.sub(r'//[^\n]*', ' ', text)
    text = re.sub(r'@"(?:""|[^"])*"', ' ', text, flags=re.S)
    text = re.sub(r'"(?:\\.|[^"\\])*"', ' ', text, flags=re.S)
    text = re.sub(r"'(?:\\.|[^'\\])*'", ' ', text, flags=re.S)
    return text

# Workflow policy.
workflow_dir = ROOT / '.github/workflows'
# Scope project policy checks to ArenaStrike-owned workflows. Existing repository
# workflows are preserved and audited separately under the repository workflow review.
project_workflows = sorted(workflow_dir.glob('arenastrike-*.yml'))
workflow_text = '\n'.join(p.read_text(errors='replace') for p in project_workflows)
check('pull_request_target' not in workflow_text, 'no pull_request_target in ArenaStrike-owned workflows')
check('ubuntu-latest' not in workflow_text, 'ArenaStrike-owned runners are explicitly versioned')
uses = []
for path in project_workflows:
    for line_no, line in enumerate(path.read_text(errors='replace').splitlines(), 1):
        m = re.match(r'^\s*uses:\s*([^\s#]+)(?:\s+#\s*(.*))?\s*$', line)
        if m:
            uses.append((path.relative_to(ROOT), line_no, m.group(1), m.group(2) or ''))
unpinned = [(p, n, ref, comment) for p, n, ref, comment in uses
            if not re.search(r'@[0-9a-f]{40}$', ref) or not re.match(r'v\d', comment)]
check(not unpinned, 'ArenaStrike-owned workflow actions pinned to full SHA with version comments')
for p, n, ref, comment in unpinned:
    print(f'  -> {p}:{n}: {ref} # {comment}')

# Code-only policy checks. Comments and strings are not executable references.
source_files = []
for folder in ('src', 'tests', 'UnityClient/Assets', 'tools'):
    source_files.extend((ROOT / folder).rglob('*.cs'))
code = {p: code_only(p.read_text(errors='replace')) for p in source_files}
networking = re.compile(r'\b(?:FishNet|MirrorNetworking|Photon|Unity\.Netcode|Netcode\s+for\s+GameObjects)\b', re.I)
network_hits = [str(p.relative_to(ROOT)) for p, text in code.items() if networking.search(text)]
check(not network_hits, 'no rejected networking stack referenced in executable C# code')

# Unity WebSocket client backpressure and fragmented-message safety.
ws_client = ROOT / 'UnityClient/Assets/Scripts/Net/UnityWebSocketClient.cs'
ws_text = ws_client.read_text(errors='replace') if ws_client.exists() else ''
check('MaxIncomingControlMessages' in ws_text and 'MaxOutgoingControlMessages' in ws_text,
      'Unity WebSocket control queues have explicit hard limits')
# Both slots must still exist; the input slot may be assigned from the
# decoder/encoder path (event latching) instead of the raw json string.
check('_latestSnapshot = json' in ws_text and '_latestInput = ' in ws_text,
      'Unity WebSocket coalesces replaceable snapshots and input state')
check('message.Length + result.Count > GameConfig.MaxSnapshotMessageBytes' in ws_text,
      'Unity WebSocket enforces fragmented-message byte cap before buffering')
check('Encoding.UTF8.GetString(message.GetBuffer()' in ws_text,
      'Unity WebSocket decodes UTF-8 only after complete fragmented message')
bootstrap = ROOT / 'UnityClient/Assets/Scripts/Game/ClientBootstrap.cs'
bootstrap_text = bootstrap.read_text(errors='replace') if bootstrap.exists() else ''
check('TryDequeueIncoming(out json)' in bootstrap_text and '.Incoming.TryDequeue' not in bootstrap_text,
      'Unity main thread consumes bounded transport receive API')
serializer = re.compile(r'\b(?:System\.Text\.Json|Newtonsoft|JsonUtility)\b')
serializer_hits = [str(p.relative_to(ROOT)) for p, text in code.items() if serializer.search(text)]
check(not serializer_hits, 'single wire serializer; no competing JSON serializer in executable C# code')
core = ROOT / 'src/ArenaStrike.Core'
core_code = '\n'.join(code[p] for p in code if core in p.parents)
non_integer = re.compile(r'\b(?:float|double|Random|DateTime|Guid\.NewGuid)\b')
check(not non_integer.search(core_code), 'Core remains deterministic and integer-only')

# Secret-shaped strings are a tripwire only; gitleaks is authoritative.
secret_re = re.compile(r'AKIA[0-9A-Z]{16}|ghp_[A-Za-z0-9]{20,}|sk-[A-Za-z0-9]{20,}|password\s*=\s*"[^"]+"')
scan_roots = [ROOT / 'src', ROOT / 'tests', ROOT / 'UnityClient/Assets', ROOT / 'tools', ROOT / '.github']
secret_hits = []
for folder in scan_roots:
    for p in folder.rglob('*'):
        if p.is_file() and p.suffix in {'.cs', '.json', '.yml', '.sh', '.py', '.ps1'}:
            text = p.read_text(errors='replace')
            for line_no, line in enumerate(text.splitlines(), 1):
                if secret_re.search(line) and not re.search(r'password\s*=\s*""', line):
                    secret_hits.append(f'{p.relative_to(ROOT)}:{line_no}')
check(not secret_hits, 'no obvious secret-shaped strings (gitleaks remains authoritative)')
for hit in secret_hits:
    print(f'  -> {hit}')

# One decision record; avoid find's ambiguous -o precedence.
decisions = [p for p in (ROOT / 'docs').rglob('*') if p.is_file() and ('adr' in p.name.lower() or 'decision' in p.name.lower())]
check(len(decisions) == 1 and decisions[0].name == 'DECISIONS.md', 'single source of architectural decisions')
legacy = [p.name for p in (ROOT / 'docs').iterdir() if re.search(r'legacy|old|backup|copy|final-v2', p.name, re.I)]
check(not legacy, 'no legacy or duplicate documentation files')

if failures:
    print(f'VERIFY FAILED: {len(failures)} invariant(s)')
    sys.exit(1)
print('VERIFY PASSED')
