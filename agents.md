## Spec workflow
- Never create spec or proposal files at the repo root.
- All specs live under `openspec/`. Create changes with `openspec new <name>`.
- Before writing an artifact, run `openspec instructions <artifact>` and follow its template.
- After any spec edit, run `openspec validate` and fix until it passes.
