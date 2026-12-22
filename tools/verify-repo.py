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

# Workflow policy applies to every active repository workflow, not only
# files carrying the ArenaStrike prefix. GitHub Actions loads every workflow
# in this directory, so every one must satisfy the same repository policy.
workflow_dir = ROOT / '.github/workflows'
repository_workflows = sorted(
    path
    for pattern in ('*.yml', '*.yaml')
    for path in workflow_dir.glob(pattern)
    if path.is_file()
)
workflow_text = '\n'.join(p.read_text(errors='replace') for p in repository_workflows)
# Ignore YAML comments when enforcing executable workflow policy. This avoids
# rejecting documentation that explains why a runner/action is not used.
workflow_code = '\n'.join(
    re.sub(r'(^|\s)#.*$', '', line)
    for line in workflow_text.splitlines()
)
check('pull_request_target' not in workflow_code, 'no pull_request_target in repository workflows')
check('ubuntu-latest' not in workflow_code, 'repository workflow runners are explicitly versioned')
uses = []
for path in repository_workflows:
    for line_no, line in enumerate(path.read_text(errors='replace').splitlines(), 1):
        m = re.match(r'^\s*uses:\s*([^\s#]+)(?:\s+#\s*(.*))?\s*$', line)
        if m:
            uses.append((path.relative_to(ROOT), line_no, m.group(1), (m.group(2) or '').strip()))
def has_auditable_version_comment(comment: str) -> bool:
    # Prefer a full semantic version. Accept shorter upstream tags when that
    # is the release format actually published by the action maintainer.
    if re.fullmatch(r'v\d+(?:\.\d+){0,2}', comment):
        return True
    # Some upstream actions publish no semantic release; those pins must be
    # explicitly marked and justified in docs/INTEGRATIONS.md.
    return comment.startswith('commit-only: ') and len(comment) > len('commit-only: ')
unpinned = [(p, n, ref, comment) for p, n, ref, comment in uses
            if not re.search(r'@[0-9a-f]{40}$', ref) or not has_auditable_version_comment(comment)]
check(not unpinned, 'all repository workflow actions pinned to full SHA with auditable version comments')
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
check('_latestSnapshot = json' in ws_text and '_latestInput = json' in ws_text,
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
, '', line)
    for line in workflow_text.splitlines()
)
check('pull_request_target' not in workflow_code, 'no pull_request_target in repository workflows')
check('ubuntu-latest' not in workflow_code, 'repository workflow runners are explicitly versioned')
uses = []
for path in repository_workflows:
    for line_no, line in enumerate(path.read_text(errors='replace').splitlines(), 1):
        m = re.match(r'^\s*uses:\s*([^\s#]+)(?:\s+#\s*(.*))?\s*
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
check('_latestSnapshot = json' in ws_text and '_latestInput = json' in ws_text,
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
, line)
        if m:
            uses.append((path.relative_to(ROOT), line_no, m.group(1), (m.group(2) or '').strip()))
def has_auditable_version_comment(comment: str) -> bool:
    # Prefer a full semantic version. Accept shorter upstream tags when that
    # is the release format actually published by the action maintainer.
    if re.fullmatch(r'v\d+(?:\.\d+){0,2}', comment):
        return True
    # Some upstream actions publish no semantic release; those pins must be
    # explicitly marked and justified in docs/INTEGRATIONS.md.
    return comment.startswith('commit-only: ') and len(comment) > len('commit-only: ')
unpinned = [(p, n, ref, comment) for p, n, ref, comment in uses
            if not re.search(r'@[0-9a-f]{40}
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
check('_latestSnapshot = json' in ws_text and '_latestInput = json' in ws_text,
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
, ref) or not has_auditable_version_comment(comment)]
check(not unpinned, 'all repository workflow actions pinned to full SHA with auditable version comments')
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
check('_latestSnapshot = json' in ws_text and '_latestInput = json' in ws_text,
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
