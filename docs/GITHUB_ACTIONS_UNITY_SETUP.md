# Unity GitHub Actions setup — ArenaStrike

This guide documents the two distinct Unity CI checks: Buildalon account-based Personal activation/Editor initialization and GameCI tests/mobile exports. Neither stores license material in Git.

## Current project settings

- Unity project: `UnityClient/`
- Editor version: `6000.3.30f1` (from `UnityClient/ProjectSettings/ProjectVersion.txt`)
- GameCI actions: `game-ci/unity-test-runner@v4` and `game-ci/unity-builder@v4`
- Workflow: `.github/workflows/arenastrike-unity-mobile.yml`
- .NET build, unit tests, repository checks, and WebSocket smoke test remain independent in `.github/workflows/arenastrike-ci.yml`.

## Required repository secrets — Unity Personal

In GitHub, open:

`live-egypt/ArenaStrike → Settings → Secrets and variables → Actions → New repository secret`

Create these three **Repository secrets**, with the exact names. The same `UNITY_EMAIL` and `UNITY_PASSWORD` names are also used by the Buildalon activation check; its `username` input expects the Unity account email.

| Secret name | Value |
| --- | --- |
| `UNITY_LICENSE` | The complete text contents of the Unity Personal `.ulf` license file. Paste the entire file, including its XML content. |
| `UNITY_EMAIL` | The email address used to sign in to the Unity account that owns the Personal license. |
| `UNITY_PASSWORD` | The password for that Unity account. |

Do not add quotes around values. Do not commit the `.ulf` file, credentials, or a populated `.env` file. Never paste secret values into issues, pull requests, logs, or chat.

### Obtaining the Personal license

1. Install/open Unity Hub on a computer where Unity Hub can run.
2. Sign in using the Unity account that will be used by CI.
3. Open Unity Hub → Preferences/Settings → Licenses.
4. In Unity Hub → Preferences/Settings → Licenses, click **Add** and choose **Get a free Personal license**. Complete the activation and confirm that the license is listed.
5. Locate the Unity license file (`Unity_lic.ulf`) and copy its complete contents into the GitHub `UNITY_LICENSE` secret. GameCI documents common locations: Windows `C:\\ProgramData\\Unity\\Unity_lic.ulf`, macOS `/Library/Application Support/Unity/Unity_lic.ulf`, Linux `~/.local/share/unity3d/Unity/Unity_lic.ulf`.
6. Add `UNITY_EMAIL` and `UNITY_PASSWORD` as repository secrets as described above.
7. After copying the file, sign out of Unity Hub if the Personal seat must be released for CI. GameCI notes that signing out returns a Personal license on Unity Hub 3.7.0 and later.

**Important:** Do not use the obsolete GitHub Actions `.alf` artifact → `license.unity3d.com` manual conversion flow for Personal licensing. The current GameCI Personal workflow is: activate Personal in Unity Hub, use the resulting `.ulf`, and supply all three secrets (`UNITY_LICENSE`, `UNITY_EMAIL`, `UNITY_PASSWORD`). If the license is invalidated or Unity changes the activation requirements, repeat the current Unity Hub activation process and update the secret.

## Buildalon license verification

The separate `.github/workflows/unity-license.yml` workflow uses Buildalon to authenticate with the Unity account and verify Editor initialization. It uses `UNITY_EMAIL` and `UNITY_PASSWORD`; the action input is named `username`, but the value is the account email. This route does not require a manually generated `.ulf` file. Keep this workflow restricted to trusted repository events and do not expose credentials to fork code.

## What runs

### Independent .NET CI

`.github/workflows/arenastrike-ci.yml` runs the .NET Release build, .NET tests, repository invariant checks, and the real server/WebSocket smoke test. It does not require Unity secrets, so these checks can continue while Unity activation is unavailable.

### Unity tests and mobile exports

`.github/workflows/arenastrike-unity-mobile.yml` has a separate Unity test gate:

1. Builds `ArenaStrike.Core.dll` for the Unity client.
2. Checks that all three Personal-license secrets are present without printing their values.
3. Runs Unity EditMode and PlayMode tests through `unity-test-runner@v4`.
4. Uploads Unity test artifacts.
5. Only after Unity tests pass, builds the Android APK on an Ubuntu runner and exports the iOS Xcode project on an Ubuntu runner through `unity-builder@v4`. GameCI supports generating the iOS Xcode project on Linux; a Mac is required later to run Xcode, sign, and produce an installable iOS app.

Android and iOS builds are dependent on the Unity test job. They are not expected to run when activation is missing or tests fail.

Pull requests from forks do not receive repository secrets. The Unity test/build steps are therefore skipped for fork-originated pull requests; the independent .NET CI remains available.

## Running from a phone

You can manage repository secrets, inspect workflow runs, and download build artifacts from the GitHub mobile app or a mobile browser. GitHub Actions executes the jobs on hosted runners, not on the phone.

The one-time Unity Personal license activation still requires Unity Hub on a computer where Hub can run; GitHub Actions cannot create the license from the phone alone. You can still manage the repository and Actions from the phone. Once the three secrets are configured, tests and builds run on hosted cloud runners.

## Completion criteria

Do not mark Unity CI as passed merely because the workflow file is committed or the secret names exist. Require a successful Unity test run with non-zero EditMode and PlayMode test counts, then successful Android and iOS export jobs. Physical-device testing, Android signing, and iOS signing/distribution remain separate release gates.
