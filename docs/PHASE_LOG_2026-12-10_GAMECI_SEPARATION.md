# Phase Log — GameCI isolation and Personal activation preflight

Date: 2026-12-10

Repository: `live-egypt/ArenaStrike`
Working branch: `import/phase2-source`
Pull request: #4 (draft; not merged)

## Changes committed

- `6538fd7c5902c9074b068dbd27ea09696d8877c1` — refactored `.github/workflows/arenastrike-unity-mobile.yml` so Unity EditMode/PlayMode tests are a distinct `unity-test` job and Android/iOS export jobs depend on that job.
- The Unity Personal preflight now requires all three repository secrets: `UNITY_LICENSE`, `UNITY_EMAIL`, and `UNITY_PASSWORD`. It tests only whether values are present and never prints secret values.
- Removed the duplicated .NET test step from the Unity workflow. The separate `.github/workflows/arenastrike-ci.yml` remains responsible for .NET build/test, repository invariants, and real WebSocket smoke testing without Unity credentials.
- `9aa16d3ae05e926acc50dd3d027f2ece629de264` — added `docs/GITHUB_ACTIONS_UNITY_SETUP.md` with exact secret names, GitHub settings path, supported Unity Hub Personal activation process, phone workflow limitations, and completion criteria.
- `d6c015a30ab1331881777adc97af219f6a3f98b1` — linked the setup guide from `README.md`.

## Verification state

- GitHub API confirms PR #4 remains OPEN and DRAFT, with head `d6c015a30ab1331881777adc97af219f6a3f98b1`; it is not merged.
- The updated workflow and setup guide were fetched back from the branch and their contents matched the committed changes.
- At the time of this log, no workflow runs or combined status checks were returned for the updated PR head or its current synthetic merge commit. Therefore the workflow YAML and job behavior are **NOT YET VERIFIED BY A RUN**.
- Unity activation, Unity tests, Android APK, and iOS Xcode export remain blocked until all three Personal secrets are added by the repository owner and a Unity-capable run succeeds.
- Do not claim the Unity gate passes merely because the secret names exist. Require non-zero EditMode and PlayMode test counts, then successful mobile export jobs.

## Safety / release gates retained

- No secret values were accessed, requested, or written to Git.
- No changes were made to `main`.
- PR #4 remains draft and unmerged.
- No release, package publication, or production deployment was performed.
- Physical Android/iOS device testing, signing/distribution, security review closure, ingress policy, and load/soak testing remain separate release gates.
