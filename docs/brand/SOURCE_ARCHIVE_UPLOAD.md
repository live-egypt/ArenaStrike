# Source archive upload checkpoint

The original archive was verified in the current ChatGPT execution workspace but is not yet present in GitHub.

## Required repository path
`docs/brand/source/QARAR_Full_Brand_Kit.zip`

## Expected archive integrity
- Size: 7,603,696 bytes.
- SHA-256: `d0d8c2ede88bb3d604f153b82aba5084aa534a54acae69553a602645c5f6aa4f`.
- Contents: 13 PNG files and `QARAR_Brand_Profile.pdf`.

## Mobile GitHub upload procedure
Repeat this in each repository:
1. Open the repository in GitHub and switch to branch `docs/brand-system-completion` (not `main`).
2. Open `docs/brand/`. Use **Add file → Upload files** and upload the unchanged ZIP into a new `source` folder. If the UI does not allow creating a folder during upload, first create `source/.gitkeep`, commit it to the same branch, then upload the ZIP.
3. Keep the exact filename `QARAR_Full_Brand_Kit.zip`; do not rename, re-save, optimize or recompress it.
4. Commit with message `chore(brand): add original QARAR source kit` to `docs/brand-system-completion`.
5. Confirm the Brand asset verification workflow reports `BRAND SOURCE VERIFICATION PASSED: 14 files`.

## Local verification
```bash
python tools/brand/verify_brand_assets.py /path/to/QARAR_Full_Brand_Kit.zip
# CI uses the committed fixed path and needs no argument.
```
Expected output:
```
BRAND SOURCE VERIFICATION PASSED: 14 files
```

Do not upload to `main`. The CI workflow verifies the archive automatically when present at the required path.
