# Releasing

1. Set the new version in `thunderstore/manifest.json` (the DLLs take it from there) and add a `## X.Y.Z` entry to `thunderstore/CHANGELOG.md`.
2. Check: `pwsh build/check-version.ps1 X.Y.Z`
3. Merge to `main`, then `git tag X.Y.Z` and `git push origin main X.Y.Z`.

The Release workflow attaches `TrapUtils-X.Y.Z.zip` to a GitHub release.

## Stub DLLs

CI has no game install, so it compiles against `lib/`: copies of the game and BepInEx DLLs with all code removed. After a game or BepInEx update, or a new `<Reference>`, run `pwsh build/make-stubs.ps1` and commit `lib/`. They are derived from game files: review this before making the repository public.

## Turning on Thunderstore publishing

1. On thunderstore.io, sign in, then Settings > Teams: create (or pick) a team. Its name is the package namespace and is permanent.
2. In that team, add a service account and copy its token.
3. In the GitHub repo, Settings > Secrets and variables > Actions:
   - Secret `THUNDERSTORE_TOKEN`: the token.
   - Variable `THUNDERSTORE_NAMESPACE`: the team name.
   - Variable `THUNDERSTORE_PUBLISH`: `true`. Set this last; anything else leaves publishing off.

Publishing applies to tags pushed afterwards, and a published version cannot be replaced.
