# ArenaStrike Asset Agent Roles and Orchestration

## Manager

**Asset Production Lead** owns backlog order, branch scope, task IDs, dependencies, evidence and acceptance. It delegates one bounded work package at a time and integrates results only after independent checks.

## Specialist roles

| Agent role | Owns | Must not do |
|---|---|---|
| Art Director | Art bible, silhouettes, palettes, faction readability, concept approval | Claim a concept is a finished asset |
| Character & Costume Artist | Body variants, clothing, footwear, headgear, wearable modules | Change gameplay rules or copy protected designs |
| Environment & Architecture Artist | Modular buildings, interiors, streets, terrain, props and scene kits | Place ambient scenery inside the deterministic combat perimeter if world rules prohibit it |
| Hard-Surface Artist | Fictional equipment, props, vehicle shells and mechanical set dressing | Provide operational real-world weapon construction instructions |
| Animator / Rigging Artist | Skeletons, retargeting, locomotion, interaction and animation clips | Change authoritative movement/combat simulation |
| Audio Designer | Original SFX, ambience, UI feedback, voice assets and mix metadata | Use unlicensed samples, clone voices without consent, or ship unreviewed generated audio |
| Technical Artist | Naming, pivots, scale, topology, UVs, LODs, materials, compression, import settings | Add packages or runtime dependencies without ADR |
| Rights & Provenance Reviewer | Source, license, attribution, restrictions, checksum and manifest completeness | Assume a site's general license applies to every file |
| Unity Integration Engineer | Import, prefab assembly, materials, animation controllers, VFX and build validation | Change Core/server authority from an asset task |
| QA / Performance Engineer | Readability, clipping, importer checks, device budgets, regression and visual QA | Mark unrun device tests as passing |

## Work package contract

Every assignment must contain:

- Work package ID and parent phase.
- Exact output paths and allowed file types.
- Reference brief and prohibited lookalikes.
- Target platform and measured budget.
- Source/license requirements.
- Dependencies and required upstream approvals.
- Test commands and acceptance criteria.
- Expected evidence and rollback method.

## Orchestration flow

`Manager → Art Director → Domain Specialist → Technical Artist → Rights Review → Unity Integration → QA → Manager Acceptance`

Parallel work is permitted only for independent assets with stable interfaces. Shared character rigs, materials, skeletons, faction marks and modular environment dimensions require one owner and a versioned contract to prevent merge conflicts.

## Permission tiers

- **Research:** read-only; may search public documentation and candidate assets.
- **Concept:** may create briefs and concept images; cannot write production files.
- **Authoring:** may write only assigned asset folders in an isolated worktree/branch.
- **Integration:** may import and validate in a disposable Unity project/scene.
- **Acceptance:** separate reviewer; read-only over candidate output and evidence.
- **Release:** human maintainer only. No agent can merge, publish, deploy, change infrastructure, rotate secrets or bypass release gates.

## Review and traceability

Record agent/tool name, model/tool version where available, task prompt or brief ID, input references, generated output checksums, human changes, review decisions and test evidence. Provider job success is not QA acceptance.

## Tool selection policy

Use the smallest tool set for each task. The connected Figma and Descript capabilities can support their specific design/media tasks; other providers are available only when the account is actually connected and the capability is relevant. The optional `fal` integration is a candidate for image/video/audio/3D generation but must be connected by the owner before use. Blender and Unity remain the authoring/integration ground truth. Do not send repository secrets, private player data or unreleased credentials to generation providers.
