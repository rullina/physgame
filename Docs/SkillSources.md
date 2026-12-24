# Skill sources

These are source snapshots for maintainers. The [project rules](../AGENTS.md) govern this game. No dependency on another repository's live task board, CI secrets or permissions is required.

| Source at import | Reused here |
| --- | --- |
| [kvartal01](https://github.com/rullina/kvartal01/tree/965d02265164c6bf021575e4db5dc4bf1c396647/.agents/skills) | Shared skill packages, assignment and handoff criteria, Unity verification, Git workflow and PR structure. |
| [assets](https://github.com/rullina/assets/tree/ddcdacb6d5b46bad3f7efe01019ac4cb1e57005c) | Effect-based comparison, earlier candidates, demonstration evidence, test-rig decision and provenance. |
| [map](https://github.com/rullina/map/tree/e5927e243e9eac4d633f6adda1e70e30834b5042) | Source attribution, distinguish observation from hypothesis, preserve generated inputs, spatial scale and seam checks. |
| [swarmitbrowser](https://github.com/rullina/swarmitbrowser/tree/0515d0cf3676e57062bf28113bd3782ed0a2e371) | Independent first pass, counterexample review, workload boundaries, checkpoint and transfer checks. |

All four supplied identical English and handoff skills. The two asset-search copies also matched. Keep a single local package per skill. The existing English package matched the source files. The Unity CLI guide points to the root project. Asset comparison uses chat delivery. The project keeps the Pipeline guide installed with its Unity tooling, plus Unity's license and security notice.

## Maintainer notes

- [Unity Technologies](https://github.com/Unity-Technologies/skills/tree/e1193de643289528359b5a59369f51e9ec9e2db5/skills) supplies Unity CLI, Pipeline, profiler and 3D collision guidance. Retain Unity Companion License and security notices. Check package compatibility before upgrading.
- [Superpowers](https://github.com/obra/superpowers/tree/522986dabe61efd8bee711a6ffe30df679cf6195/skills/systematic-debugging) supplies systematic debugging under MIT. Its companion test-driven development and verification skills are outside these four source repositories. If unavailable, record a failing reproduction before the fix, then rerun the original and adjacent checks on the delivered revision before claiming success.
- [OpenAI](https://github.com/openai/skills/tree/49f948faa9258a0c61caceaf225e179651397431/skills/.curated) supplies Playwright and GitHub Actions diagnostics under Apache 2.0. Retain licenses and bundled notices.

Before a refresh, compare upstream revisions and local adaptations. Inspect new scripts before running them. Preserve the owner’s chat workflow, desktop scope, no required names, no mandatory ZIP and PR merge conditions. Keep product-specific story, geography, private links, identities, access grants, release destinations, prompts and CI configuration out of shared rules.

Run `python Tools/check_skills.py` from the repository root. It checks package discovery, references, helper syntax, notices and project routing. It does not exercise a live editor, GitHub Actions, a browser or human judgment.
