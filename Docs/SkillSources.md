# Skill library

Follow the [project rules](../AGENTS.md) and [local skill index](../AGENTS.md#skills). Keep one package per skill. The Unity CLI guide uses the project root. Keep the Pipeline guide aligned with the installed Unity package and preserve its license and security notice.

## Maintainer notes

- [Unity Technologies](https://github.com/Unity-Technologies/skills/tree/e1193de643289528359b5a59369f51e9ec9e2db5/skills) supplies Unity CLI, Pipeline, profiler and 3D collision guidance. Retain Unity Companion License and security notices. Check package compatibility before upgrading.
- [Superpowers](https://github.com/obra/superpowers/tree/522986dabe61efd8bee711a6ffe30df679cf6195/skills/systematic-debugging) supplies systematic debugging under MIT. If its companion testing and verification skills are unavailable, record a failing reproduction before the fix, then rerun the original and adjacent checks on the delivered revision before claiming success.
- [OpenAI](https://github.com/openai/skills/tree/49f948faa9258a0c61caceaf225e179651397431/skills/.curated) supplies Playwright and GitHub Actions diagnostics under Apache 2.0. Retain licenses and bundled notices.

Before a refresh, compare upstream revisions and local adaptations. Inspect new scripts before running them. Preserve the owner’s chat workflow, desktop scope, no required names, no mandatory ZIP and PR merge conditions. Keep product-specific story, geography, private links, identities, access grants, release destinations, prompts and CI configuration out of shared rules.

Run `python Tools/check_skills.py` from the repository root. It checks package discovery, references, helper syntax, notices and project routing. It does not exercise a live editor, GitHub Actions, a browser or human judgment. [The Check skills workflow](../.github/workflows/check-skills.yml) runs it on every pull request.
