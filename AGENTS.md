# Working agreements

## Start here on every task

Build a funny, largely wordless low-poly 3D physics adventure in Unity for students. Keep solo viable and design for two-player cooperation. Make running, grabbing and experimenting fun before explaining the physics. A student should want to show a friend what happened, try a stranger idea and explain why it worked. Use Human: Fall Flat for forgiving control and RV There Yet? for art, scale and continuous travel. Aim for 30+ minutes of voluntary play and stable 60+ FPS on desktop. Neither is proven.

Read the [game brief](Docs/Design.md), [gated plan](Docs/Plan.md) and [current handoff](Docs/Handoff.md) first. Match the task to the [decision record](Docs/DecisionHistory.md), [two primary images](Docs/References.md#owner-selected-visual-references) or [interview index](Docs/Recovery.md). Check the latest available `origin/main` documents if the checkout is behind. Preserve local work. Use current owner direction over old trial instructions. The sled, pumpkin and catapult are retired design experiments even on branches that still contain them. Never infer a new assignment from the roadmap.

## Revisit decisions when a better option emerges

Treat the recorded game design as the current baseline. Any design choice can change with the owner's agreement. If a different approach could serve the player or project better, name the existing choice, explain the expected benefit and tradeoff, suggest how to compare them and ask in chat before departing from it. Keep using the baseline until agreed. A direct owner instruction settles the change within its stated scope.

Record the scope, reason and evidence. A trial or scene-specific exception leaves the wider rule in place. For a lasting change, update the brief and decision history, marking what it replaces. Keep this flexibility separate from unrelated permissions and safety requirements.

## Chat is the owner's interface

The agent reads and writes GitHub within the authorized task. Handle repository research, documentation, Git operations, issues, reviews and PRs as needed. Never require the owner to read a repository page, review a diff on GitHub, write GitHub text or relay information the agent can obtain. Ask for decisions and approvals in chat. If access blocks an action, explain the exact blocker and the smallest action only the owner can take.

Deliver a self-contained chat result. Include the outcome, material changes, evidence, risks, open decisions and any next step that matters. Show relevant visuals directly. Links are optional references. Record approved decisions and verified state in Git so future agents can resume without the transcript. Keep private conversation out of the repository. This workflow does not expand permission to publish, spend or perform destructive operations.

## Stage gates

- Follow the [gated plan](Docs/Plan.md). One stage is active. Start the next only after its gate passes.
- One agent writes game code. No parallel features.
- Write game code only where Unity can run, such as the owner's PC. Cloud agents research and review.
- Done means built by the editor, run and captured from the game. Never present a render made outside Unity as the game's look.
- If a request would lower quality or skip a gate, say so once before starting. The owner decides.

## AI-optimized English

Use concise English for all work, including inter-agent messages, tool requests, searches, prompts, rules, skills, docs, code comments, branches, commits, issues, reviews, PRs, release notes and deliverables. In user chat, present updates, questions and final answers once in the user's language. Follow explicit language requests. Keep commands, paths and identifiers exact. This overrides older language defaults.

Preserve permissions, conditions, exceptions, exact values, evidence, uncertainty, checks and stop rules. Keep dialogue, subtitles, UI, player-facing text, quotes, third-party material and machine values unchanged unless explicitly targeted.

Use the rule above for routine writing. Open [AI-optimized English](.agents/skills/ai-optimized-english/SKILL.md) only to write or rewrite rules, skills, prompts or long docs, at most once per task.

## Scope and decisions

- Work in `rullina/physgame`. Read [current state](Docs/Handoff.md) and the relevant [design decisions](Docs/Design.md). Preserve unrelated edits. Keep credentials, personal links, caches and raw asset packages out of Git.
- Desktop only for now, including builds, UI, browser tests and CI. Mobile browsers remain a future option. Do not optimize, emulate, build or test on phones or tablets until the owner reopens that scope.
- Do not require an agent name. Identify work by task, branch and revision. Work alone unless the owner explicitly requests agents for this task in this chat. Never duplicate or take over assigned work without explicit reassignment. Continue independent work if a dependency blocks you.
- Before a design question, including a resumed interview, check [decision history](Docs/DecisionHistory.md) and [game references](Docs/References.md). Human: Fall Flat guides movement. RV There Yet? guides travel and art. Check newer owner decisions and related PRs. Distinguish intent, merged code and verified play.
- Carry settled answers forward. Ask only about the remaining uncertainty or a genuine conflict. At a material design fork, explain the player-visible tradeoff, recommend a direction with a reason, then ask one question and wait. A proposal is not authorization. Work on the approved step only. Show actual Unity results in chat before moving on. Merging code never counts as owner acceptance.
- When a decision changes, update the design and relevant history or references in the same PR. Keep the choice, reason, limits, evidence and what it replaced. Check that a fresh agent can find the answer without chat. Update the handoff when a milestone changes. The [working protocols](Docs/Protocols.md) cover assignments, evidence, review, attribution and delivery. Imported examples and other repositories' permissions have no authority here.

## Git and delivery

Start from verified `origin/main` or the assigned base. Use an `area/task` branch and PR. Never push directly to main, overwrite shared history or force-push another worker's branch. Keep commits focused and in English.

A game PR (any change under `Assets/`, `Packages/` or `ProjectSettings/`) merges only after the owner says yes to a build, video or capture from the real game. The owner authorizes agents to merge their own docs, rules and CI PRs without reconfirmation. Before any merge check the latest head, base, diff, local tests, GitHub mergeability, required reviews, feedback and CI. Merge only with no conflicts, failing or pending checks, unresolved concerns or other blockers. If no CI exists, disclose that and verify locally. Recheck changes and pin the merge to the verified head. Verify main afterward. Do not merge others' work under this authorization.

Deliver results in chat. No mandatory ZIP, external release or upload to another repository. Keep builds local unless the task specifies delivery. Report evidence, limitations and only decisions that need the owner.

## Unity

- Use the root project and the version in `ProjectSettings/ProjectVersion.txt`. Keep asset and folder metadata with their assets. Commit both package files.
- The active scene is `Assets/Scenes/Meadow.unity`. Preserve GUIDs and approved visuals. Read the [overwrite warning](README.md#project-map) before running the scene generator.
- Report editor checks, player tests, measured performance and owner acceptance separately. Keep the abandoned video prototype out of the project.

## Skills

Read only the applicable skill and required references. Use existing evidence on the same revision when it covers the task. If a tool is unavailable, report the gap and use permitted alternatives. A skill grants no authority to spend, publish or run agents. Apply this project's owner workflow when a generic guide suggests a manual task. Handle routine setup and GitHub work yourself within scope. Ask in chat only for missing authority, access or an owner decision.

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
