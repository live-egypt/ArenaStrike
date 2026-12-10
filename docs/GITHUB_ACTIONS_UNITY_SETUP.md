# Unity GitHub Actions setup — ArenaStrike

This guide configures the existing GameCI workflow for the Unity project. It does not store license material in Git.

## Current project settings

- Unity project: `UnityClient/`
- Editor version: `6000.3.30f1` (from `UnityClient/ProjectSettings/ProjectVersion.txt`)
- GameCI actions: `game-ci/unity-test-runner@v4` and `game-ci/unity-builder@v4`
- Workflow: `.github/workflows/arenastrike-unity-mobile.yml`
- .NET build, unit tests, repository checks, and WebSocket smoke test remain independent in `.github/workflows/arenastrike-ci.yml`.

## Required repository secrets — Unity Personal

In GitHub, open:

`live-egypt/ArenaStrike → Settings → Secrets and variables → Actions → New repository secret`

Create these three **Repository secrets**, with the exact names:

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
4. Add or activate a Unity Personal license for the same Unity Editor version used by this project.
5. Locate the generated `.ulf` license file and copy its complete contents into the GitHub `UNITY_LICENSE` secret.
6. Add `UNITY_EMAIL` and `UNITY_PASSWORD` as repository secrets as described above.

**Important:** The old GitHub Actions `.alf` artifact → `license.unity3d.com` manual Personal activation workflow is not a supported workaround for current Unity Personal licensing. Do not rely on it. The supported GameCI Personal flow uses a license activated through Unity Hub and the resulting `.ulf` file. If Unity changes the Editor version or invalidates the license, repeat the supported activation process and update the secret.

## What runs

### Independent .NET CI

`.github/workflows/arenastrike-ci.yml` runs the .NET Release build, .NET tests, repository invariant checks, and the real server/WebSocket smoke test. It does not require Unity secrets, so these checks can continue while Unity activation is unavailable.

### Unity tests and mobile exports

`.github/workflows/arenastrike-unity-mobile.yml` has a separate Unity test gate:

1. Builds `ArenaStrike.Core.dll` for the Unity client.
2. Checks that all three Personal-license secrets are present without printing their values.
3. Runs Unity EditMode and PlayMode tests through `unity-test-runner@v4`.
4. Uploads Unity test artifacts.
5. Only after Unity tests pass, builds the Android APK and exports the iOS Xcode project through `unity-builder@v4`.

Android and iOS builds are dependent on the Unity test job. They are not expected to run when activation is missing or tests fail.

Pull requests from forks do not receive repository secrets. The Unity test/build steps are therefore skipped for fork-originated pull requests; the independent .NET CI remains available.

## Running from a phone

You can manage repository secrets, inspect workflow runs, and download build artifacts from the GitHub mobile app or a mobile browser. GitHub Actions executes the jobs on hosted runners, not on the phone.

The one-time Unity Personal license activation still requires Unity Hub. GitHub Actions cannot create a valid Personal `.ulf` license from repository secrets alone. Once the three secrets are configured, future tests/builds can run in the cloud.

## Completion criteria

Do not mark Unity CI as passed merely because the workflow file is committed or the secret names exist. Require a successful Unity test run with non-zero EditMode and PlayMode test counts, then successful Android and iOS export jobs. Physical-device testing, Android signing, and iOS signing/distribution remain separate release gates.
