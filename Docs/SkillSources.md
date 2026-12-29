# Skill library

Follow the [project rules](../AGENTS.md) and [local skill index](../AGENTS.md#skills). Keep one package per skill. The Unity CLI guide uses the project root. Keep the Pipeline guide aligned with the installed Unity package.

## Maintainer notes

- [Unity Technologies](https://github.com/Unity-Technologies/skills/tree/e1193de643289528359b5a59369f51e9ec9e2db5/skills) supplies Unity CLI, Pipeline, profiler and 3D collision guidance. Check package compatibility and security notices before upgrading.
- [Superpowers](https://github.com/obra/superpowers/tree/522986dabe61efd8bee711a6ffe30df679cf6195/skills/systematic-debugging) supplies systematic debugging under MIT. The local adaptation keeps reproduction and regression checks self-contained.
- [OpenAI](https://github.com/openai/skills/tree/49f948faa9258a0c61caceaf225e179651397431/skills/.curated) supplies Playwright and GitHub Actions diagnostics under Apache 2.0.

Local adaptations separate live operations from static diagnosis. Preserve targeted Profiler cleanup, consent before replacing history, and verification of competing physics causes. Reject automatic package installs and arbitrary cutoffs that force a diagnosis.

Before a refresh, compare upstream revisions and local adaptations. Inspect new scripts before running them. Preserve the owner’s chat workflow, desktop scope, no required names, no mandatory ZIP and PR merge conditions. Keep product-specific story, geography, private links, identities, access grants, release destinations, prompts and CI configuration out of shared rules.

Run `python Tools/check_skills.py` from the repository root. It checks package discovery, references, helper syntax, notices and project routing. It does not exercise a live editor, GitHub Actions, a browser or human judgment. [The Check skills workflow](../.github/workflows/check-skills.yml) runs it on every pull request.
