# Unity CI License Activation (GameCI Personal)

Status verified 2026-12-19 against `arenastrike-unity-mobile.yml` and CI logs.

## Current state
- `UNITY_EMAIL` and `UNITY_PASSWORD` are configured as Actions secrets.
- `UNITY_LICENSE` is **missing**, so the job `Validate Unity Personal activation secrets`
  fails before any Unity EditMode/PlayMode test or mobile build runs.
- The workflow consumes `UNITY_LICENSE` + `UNITY_EMAIL` + `UNITY_PASSWORD`
  via `game-ci/unity-builder` / `game-ci/unity-test-runner`.

## Recommended path (GameCI Personal, no workflow changes)
Sources: [GameCI activation docs](https://game.ci/docs/github/activation/),
[game-ci/documentation #408](https://github.com/game-ci/documentation/issues/408),
[game-ci/unity-license-activate](https://github.com/game-ci/unity-license-activate).

> Note: the `license.unity3d.com` portal flow no longer supports Personal
> licenses (see #408). Use the CLI path below with the existing email/password
> secrets instead of the web portal.

1. Obtain a Unity activation file (`.alf`) for the pinned editor version
   (`6000.3.30f1`) via Unity Hub or the GameCI manual-activation-file flow.
2. Install the CLI locally: `npm install --global unity-license-activate`.
3. Run `unity-license-activate <email> <password> <alf-file>` to acquire the
   license file (`.ulf`). Use the same account behind `UNITY_EMAIL` /
   `UNITY_PASSWORD`. **Never paste real credentials or the `.ulf` content into
   issues, PRs, logs, or chat.**
4. In GitHub: **Settings → Secrets and variables → Actions → New repository
   secret**, name `UNITY_LICENSE`, value = the `.ulf` file content.
5. Re-run the Unity workflow on any PR. The validation step should pass and
   EditMode/PlayMode tests plus Android/iOS jobs will execute.

## Operational notes
- Personal licenses have activation-seat limits and can expire; re-run the
  activation step periodically when CI reports a license error.
- GameCI does not acquire or store your Unity email, password, or license
  contents; store them only in the repository secret store.
- Do not commit `.alf`/`.ulf` files or secrets to the repository.

## Alternative
- Complete the Buildalon migration (open PR #56 / `unity-license.yml`), which
  activates at runner time using `UNITY_EMAIL` / `UNITY_PASSWORD` only.
- Unity Pro (`UNITY_SERIAL`) is paid and unnecessary for the current prototype
  stage; not recommended.
