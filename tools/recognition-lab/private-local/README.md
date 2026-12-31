# Private Local-Only Recognition Corpus Dropzone (`ADR-004`)

Place private real author score PDFs, photos, crops, private manifests, and private ground truth files inside this directory.

## Rules

- Everything in `tools/recognition-lab/private-local/` except this `README.md` is gitignored.
- Do **not** upload, commit, or send any file from this directory to an online recognition provider or cloud service (`LocalOnlyPrivate` / `LocalOnlyRestricted` under `ADR-004`).
- Hash new local files with:
  `dotnet run --project tools/recognition-lab/ByzWrite.RecognitionLab.csproj -c Release -- hash-file --path <file>`
- Audit private manifests locally without committing them:
  `dotnet run --project tools/recognition-lab/ByzWrite.RecognitionLab.csproj -c Release -- audit --manifest tools/recognition-lab/private-local/manifest.local.json --repo-root . --verify-files`
