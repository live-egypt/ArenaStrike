# Docs

Read in this order:

| File | What it answers |
| --- | --- |
| `ARCHITECTURE.md` | How does the whole thing fit together? (Core / Server / Client, data flow, one tick) |
| `PROTOCOL.md` | What bytes go over the wire? (v1, frozen, message table, rules) |
| `DECISIONS.md` | Why was it built this way? (ADRs, the ONLY decision file) |
| `SECURITY.md` | What is the threat model, and what is NOT protected in v1? |
| `RUNBOOK.md` | How do I run, deploy, and debug it? (local, Docker, production checklist) |
| `CONTRIBUTING.md` | How do I contribute? (one branch, PR gate, code rules) |
| `WORKFLOW.md` | What is the runtime data flow and release process? |
| `ROADMAP.md` | What is deliberately NOT in v1, and in what order will it arrive? |
| `IMPROVEMENT_ROADMAP.md` | **Canonical operating roadmap** — policy, architecture ownership, and delivery sequence. |
| `COMMERCIAL-ROADMAP.md` | What is the commercial store-release plan? |
| `TESTING.md` | How do I test it? (unit, verify, smoke, Unity EditMode) |
| `INITIAL-AUDIT.md` | Historical audit of the earlier source archive; superseded by the 2026-12-09 engineering report. |
| `ARABIC-ENGINEERING-AUDIT-2026-12-09.md` | Detailed audit of the latest uploaded production archive and evidence-backed release gates. |
| `ARABIC-IMPLEMENTATION-PLAN.md` | Execution checklist broken into small PR units; `ROADMAP.md` remains the canonical product roadmap. |

Rules:

- `DECISIONS.md` is the only decision file. Do not create `docs/adr/`, `docs/decisions/`, or a second decision document.
- `IMPROVEMENT_ROADMAP.md` is the canonical operating roadmap (policy + delivery sequence); `ROADMAP.md` is the product feature roadmap; `COMMERCIAL-ROADMAP.md` is the commercial release plan. Do not create additional roadmap documents (`TODO.md`, `FUTURE.md`, or duplicates).
- If a decision is not in `DECISIONS.md`, it has not been made.
