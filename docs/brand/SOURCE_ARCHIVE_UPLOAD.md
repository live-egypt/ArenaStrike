# Source archive upload checkpoint

The original archive was verified in the current ChatGPT execution workspace but is not yet present in GitHub.

## Required repository path
`docs/brand/source/QARAR_Full_Brand_Kit.zip`

## Expected archive integrity
- Size: 7,314,? bytes on disk (archive size is recorded by the execution environment; do not use this line as an integrity check).
- SHA-256: `d0d8c2ede88bb3d604f153b82aba5084aa534a54acae69553a602645c5f6aa4f`.
- Contents: 13 PNG files and `QARAR_Brand_Profile.pdf`.

## After upload
Run:
```bash
python tools/brand/verify_brand_assets.py docs/brand/source/QARAR_Full_Brand_Kit.zip
```
Expected output:
```
BRAND SOURCE VERIFICATION PASSED: 14 files
```

Do not re-save, optimize, rename or recompress the ZIP. Upload the original bytes. The CI workflow automatically verifies the archive when present at the required path.
