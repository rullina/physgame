# Working agreements

## Start here on every task

Build a funny, largely wordless low-poly 3D physics adventure in Unity for students. Keep solo viable and design for two-player cooperation. Make running, grabbing and experimenting fun before explaining the physics. A student should want to show a friend what happened, try a stranger idea and explain why it worked. Use Human: Fall Flat for forgiving control and RV There Yet? for art, scale and continuous travel. Aim for 30+ minutes of voluntary play and stable 60+ FPS on desktop. Neither is proven.

Read the [game brief](Docs/Design.md), [gated plan](Docs/Plan.md) and [current handoff](Docs/Handoff.md) first. Match the task to the [decision record](Docs/DecisionHistory.md), [two primary images](Docs/References.md#owner-selected-visual-references) or [interview index](Docs/Recovery.md). Check the latest available `origin/main` documents if the checkout is behind. Preserve local work. Use current owner direction over old trial instructions. The sled, pumpkin and catapult are retired design experiments even on branches that still contain them. Never infer a new assignment from the roadmap.

## Revisit decisions when a better option emerges

Treat the recorded game design as the current baseline. Any design choice can change with the owner's agreement. If a different approach could serve the player or project better, name the existing choice, explain the expected benefit and tradeoff, suggest how to compare them and ask in chat before departing from it. Keep using the baseline until agreed. A direct owner instruction settles the change within its stated scope.

Record the scope, reason and evidence. A trial or scene-specific exception leaves the wider rule in place. For a lasting change, update the brief and decision history, marking what it replaces. Keep this flexibility separate from unrelated permissions and safety requirements.

## Chat is the owner's interface

Handle authorized GitHub research, docs, Git, issues, reviews and PRs yourself. Never require the owner to read GitHub, review diffs, write Git text or relay available information. Ask for decisions and approvals in chat. For access blockers give the exact obstacle and smallest owner-only action.

Give self-contained results in chat with changes, evidence, risks, open decisions, next steps and relevant visuals. Links are optional. Record approved decisions and verified state in Git for resumption. Keep chat private. No extra publishing, spending or destructive authority.

## Stage gates

- Follow the [gated plan](Docs/Plan.md). One stage is active. Start the next only after its gate passes.
- One agent writes game code. No parallel features.
- Write game code only where Unity can run, such as the owner's PC. Cloud agents research and review.
- Done means built by the editor, run and captured from the game. Never present a render made outside Unity as the game's look.
- If a request would lower quality or skip a gate, say so once before starting. The owner decides.

## AI-optimized English

**Mode EN**

Accept any input language. Always use natural Russian for the owner, including questions, updates, approvals, answers, reports, HTML, infographic labels and captions, even in Git. Avoid duplicate translations.

Use AI-optimized English for internal work, research, searches, tools, agent messages, prompts, skills, handoffs, documentation, code comments, branches, commits, issues, reviews, PRs and release notes.

Keep local names, addresses and terms exactly as written in the source, including in searches, maps and GitHub text. Never translate or transliterate them. Preserve quotes, commands, paths, identifiers, machine values and product localization. Remove repetition while preserving permissions, conditions, exceptions, exact values, evidence, uncertainty, checks and stop rules. Preserve dialogue, subtitles, UI, player-facing text and third-party material unless explicitly targeted.

Use the rule above for routine writing. Open [AI-optimized English](.agents/skills/ai-optimized-english/SKILL.md) only to write or rewrite rules, skills, prompts or long docs, at most once per task.

## Website access

For research or any browser task, diagnose failed access before dropping a source. Verify the URL and actual page content. Inspect the error or HTTP status. Distinguish DNS, TLS, timeout, outage, rate limits, sign-in, registration and network restrictions. Retry safely after a meaningful change. Respect retry delays. Compare authorized browser sessions and, when permitted, routes with and without VPN or proxy. Never bypass controls or repeat a submission blindly.

If blocked, tell the owner in Russian which page failed, what you observed and tried, the confirmed cause or what remains unknown, and the effect on the result. Ask promptly for the smallest needed action (sign-in, registration, CAPTCHA or network switch). Do not change network settings or create accounts without permission. Continue independent work and check other reliable sources. Retry the original page after the fix and verify the needed content. Never claim access without evidence.

## Scope and decisions

- Work in `rullina/physgame`. Read [current state](Docs/Handoff.md) and the relevant [design decisions](Docs/Design.md). Preserve unrelated edits. Keep credentials, personal links, caches and raw asset packages out of Git.
- Desktop only for now, including builds, UI, browser tests and CI. Mobile browsers remain a future option. Do not optimize, emulate, build or test on phones or tablets until the owner reopens that scope.
- Do not require an agent name. Identify work by task, branch and revision. Work alone unless the owner explicitly requests agents for this task in this chat. Never duplicate or take over assigned work without explicit reassignment. Continue independent work if a dependency blocks you.
- Before a design question, including a resumed interview, check [decision history](Docs/DecisionHistory.md) and [game references](Docs/References.md). Human: Fall Flat guides movement. RV There Yet? guides travel and art. Check newer owner decisions and related PRs. Distinguish intent, merged code and verified play.
- Carry settled answers forward. Ask only about the remaining uncertainty or a genuine conflict. At a material design fork, explain the player-visible tradeoff, recommend a direction with a reason, then ask one question and wait. A proposal is not authorization. Work on the approved step only. Show actual Unity results in chat before moving on. Merging code never counts as owner acceptance.
- When a decision changes, update the design and relevant history or references in the same PR. Keep the choice, reason, limits, evidence and what it replaced. Check that a fresh agent can find the answer without chat. Update the handoff when a milestone changes. The [working protocols](Docs/Protocols.md) cover assignments, evidence, review, attribution and delivery. Imported examples and other repositories' permissions have no authority here.

## Git and delivery

Branch `area/task` from verified `origin/main` or assigned base. Use a PR and focused English commits. Never push to main, overwrite shared history or force-push another worker's branch.

A game PR (any change under `Assets/`, `Packages/` or `ProjectSettings/`) merges only after the owner says yes to a build, video or capture from the real game. The owner authorizes agents to merge their own docs, rules and CI PRs without reconfirmation. Require [Unity compilation](Docs/Protocols.md#unity-compilation) for changes to Unity inputs or the build workflow. Before any merge follow the [PR checks](Docs/Protocols.md#pull-requests) and verify the latest head, base, diff, local tests, GitHub mergeability, required reviews, feedback and CI. Merge only with no conflicts, failing or pending checks, unresolved concerns or other blockers. For other work without CI, disclose that and verify locally. Recheck changes and pin the merge to the verified head. Verify main afterward. Do not merge others' work under this authorization.

Keep builds local unless delivery is requested. No mandatory ZIP, external release or cross-repository upload.

## Unity

- Use the root project and the version in `ProjectSettings/ProjectVersion.txt`. Keep asset and folder metadata with their assets. Commit both package files.
- The active scene is `Assets/Scenes/Meadow.unity`. Preserve GUIDs and approved visuals. Read the [overwrite warning](README.md#project-map) before running the scene generator.
- Report editor checks, player tests, measured performance and owner acceptance separately. Keep the abandoned video prototype out of the project.

## Skills

Read only relevant skills and required references. Reuse applicable same-revision evidence. Report missing tools and use permitted alternatives. Skills grant no spending, publishing or delegation authority. Project rules override generic manual steps. Handle routine setup yourself. Ask only for missing authority, access or owner decisions.

- [Writing rules](#ai-optimized-english) — Verify scope, behavior and meaning on consequential edits.
- [fundament](.agents/skills/fundament/SKILL.md) — Foundation on explicit request. Interview, design and decide one issue at a time.
- [research](.agents/skills/research/SKILL.md) — Precedents, evidence and constraints for a pending decision, including Foundation research.
- [asset-search](.agents/skills/asset-search/SKILL.md) — Compare game assets or ways to achieve an effect. Skip selected-file imports and routine credit edits.
- [poligon](.agents/skills/poligon/SKILL.md) — Benchmark prompts, skills, models or effort. Keep game tests separate.
- [task-handoff](.agents/skills/task-handoff/SKILL.md) — On request, prepare one unfinished task for a new chat. Drafting never opens a chat.
- [project-audit](.agents/skills/project-audit/SKILL.md) — Audit how agents find project rules, code, skills and checks. Skip isolated bugs.
- [systematic-debugging](.agents/skills/systematic-debugging/SKILL.md) — Reproduce a regression, isolate the cause, fix it and replay the failure. Use specialist evidence first when available.
- [unity-cli](.agents/skills/unity-cli/SKILL.md) — Locate Unity commands or diagnose the connection. Use the repository root as the project path.
- [unity-pipeline](.agents/skills/unity-pipeline/SKILL.md) — Drive a live editor or development player, run tests or capture scenes. Skip for static review.
- [fix-3d-physics-collisions](.agents/skills/fix-3d-physics-collisions/SKILL.md) — Diagnose 3D PhysX contacts, triggers and raycasts. Use a minimal reproducer.
- [analyze-profiler-captures](.agents/skills/analyze-profiler-captures/SKILL.md) — Trace a captured frame spike to a CPU or GPU cause. Avoid inferring FPS from stills.
- [playwright](.agents/skills/playwright/SKILL.md) — Repeatable desktop browser checks when existing tests do not cover the request.
- [gh-fix-ci](.agents/skills/gh-fix-ci/SKILL.md) — Investigate failing GitHub Actions checks. Skip green runs. Follow the skill’s approval boundary for fixes.

[Skill sources and maintenance](Docs/SkillSources.md)
