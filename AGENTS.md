# Working agreements

## Start here on every task

Use `rullina/physgame` and the latest available assigned base. Check revision, local edits and competing work before changing shared files. Preserve others’ work. Current owner direction overrides old trials. Work alone unless the owner explicitly requests agents for this task in this chat. No takeover or duplication without explicit reassignment. Continue independent work around blockers.

- For a narrow question, rules, tests or tools, use the relevant source and check. For changes to the skill library run `python Tools/check_skills.py`. A roadmap or handoff never assigns work.
- For gameplay, check the current section of the [handoff](Docs/Handoff.md), the active [stage and gate](Docs/Plan.md#stages) and the affected [design](Docs/Design.md). Verify later changes against `origin/main`. Keep milestone numbers distinct from stages. Sled, pumpkin and catapult trials are retired, even on old branches.
- For assignment, review, evidence, assets or delivery use the matching section of [Protocols](Docs/Protocols.md). Reuse relevant evidence from the same revision. Imported examples and grants from other projects carry no authority.

## Stage gates

Build a funny, largely wordless low-poly 3D physics adventure in Unity for students. Keep solo viable and design for two-player cooperation. Make running, grabbing and experimenting fun before explaining the physics. A student should want to show a friend what happened, try a stranger idea and explain why it worked. Use Human: Fall Flat for forgiving control and RV There Yet? for art, scale and continuous travel. Aim for 30+ minutes of voluntary play and stable 60+ FPS on desktop. Neither is proven.

Desktop only, including UI, browser tests, builds and CI. Defer all phone and tablet work, including emulation, until the owner reopens it. One stage at a time. Pass its gate before advancing. One game-code writer, no parallel features. Write game code only where Unity can run. Cloud agents research and review. Warn once before starting work that would lower quality or skip a gate. The owner decides.

## Revisit decisions when a better option emerges

Before reopening a design choice check the relevant [decision](Docs/DecisionHistory.md) and later owner directions. Use [references](Docs/References.md), [interview notes](Docs/Recovery.md) or related PRs to resolve gaps. Review both selected images before changing the opening or physics presentation. Carry settled answers forward.

Keep the baseline until the owner agrees to a change. A direct instruction settles only its stated scope. For a material fork, explain the player-visible tradeoff, recommendation and comparison test. Ask one unresolved question in chat and wait on that choice. A proposal grants no permission. Show actual Unity results before advancing.

Record changed decisions in the same PR in the brief and relevant history or references, with scope, rationale, evidence and what they replace. Keep trials local to their scope. Update handoff on milestone changes. Make the result findable without chat.

## Chat is the owner's interface

Handle authorized research, GitHub, reviews and PRs yourself. Ask in chat only for missing authority, access or decisions. Give the owner a self-contained result with evidence, relevant visuals, risks and remaining actions. Links are optional. Record verified state and decisions in Git without chat, credentials, personal links, caches or raw assets. No extra publishing, spending or destructive authority.

## AI-optimized English

**Mode EN**

Any input language. Use natural Russian without duplicate translations for all owner communication, including approvals, reports, HTML and infographic captions, even in Git. Use natural English for internal work, including research, tools, prompts, handoffs, docs, code comments, Git and GitHub.

Keep local names, addresses and terms verbatim even in searches, maps and GitHub. Preserve quotes, commands, paths, identifiers, data and localization. Retain authority, conditions, exceptions, values, evidence, uncertainty, checks and stop rules. Protect dialogue, subtitles, UI, player-facing and third-party material unless targeted.

Apply these language choices even to one-off notes. Write new material for the reader's task. Update only what was requested and check affected dependencies. Preserve what the source says and what it leaves open.

For English translations, change only the language by default. Preserve every detail, example, nuance and degree of certainty. Shorten or summarize only on explicit request. Check for omissions and additions against the source.

Use the [writing skill](.agents/skills/ai-optimized-english/SKILL.md) for AI-optimized English, translations, writing standards, reusable instructions and consequential edits. If the profile has the same skill, use the project copy once.

## Website access

Verify actual content. On failure follow the [access checks](.agents/access.md) before dropping a source. Never bypass controls. Network changes and new accounts require permission.

## Git and delivery

Branch `area/task` from verified `origin/main` or assigned base. Focused English commits and a PR. Never push directly to main, rewrite shared history or force-push another worker’s branch.

- Changes under `Assets/`, `Packages/` or `ProjectSettings/` require the owner’s yes to a build, video or capture from the real game before merge. Agent authorization to merge own docs, rules and CI PRs needs no reconfirmation. Never merge others’ work under this grant.
- Require [Unity compilation](Docs/Protocols.md#unity-compilation) for Unity inputs or the build workflow. For every merge follow [PR checks](Docs/Protocols.md#pull-requests). Check latest head, base, diff, local tests, required reviews, feedback, CI and GitHub mergeability. Stop on conflicts, failed or pending checks, unresolved concerns or missing required proof. For other work without CI disclose that and verify locally. Recheck changes, pin the verified head and confirm main afterward.
- Keep builds local unless delivery is requested. No mandatory ZIP, release or cross-repository upload.

## Unity

Root project, version in `ProjectSettings/ProjectVersion.txt`. Keep metadata with files and folders, both package files, GUIDs and approved visuals. Scene `Assets/Scenes/Meadow.unity`. Read the [overwrite warning](README.md#project-map) before running the generator.

Game changes count as done only when built by the editor, run and captured in game. Label external renders. Separate intent, merged code, editor checks, player tests, measured performance and owner acceptance.

## Skills

Prefer the local skill. Reuse matching evidence. Use permitted alternatives and report gaps. Skills grant no authority.

- Live editor or Player checks — [Unity](.agents/skills/unity-pipeline/SKILL.md). [CLI](.agents/skills/unity-cli/SKILL.md) for setup or connection only.
- [PhysX](.agents/skills/fix-3d-physics-collisions/SKILL.md) or [profiler captures](.agents/skills/analyze-profiler-captures/SKILL.md) first where relevant. [Debugging](.agents/skills/systematic-debugging/SKILL.md) optional for unresolved causes.
- Failing PR checks — [Actions](.agents/skills/gh-fix-ci/SKILL.md). Repeatable gaps in existing tests — [browser](.agents/skills/playwright/SKILL.md).
- On request — [Foundation](.agents/skills/fundament/SKILL.md), [audit](.agents/skills/project-audit/SKILL.md), [benchmark](.agents/skills/poligon/SKILL.md). [Research](.agents/skills/research/SKILL.md) on request or when evidence could change a pending decision.
- Selection only — [asset search](.agents/skills/asset-search/SKILL.md).

[Library maintenance and validation](Docs/SkillSources.md)

## Code navigation and chat handoff

Search text directly. Use [Serena for references or Graphify for dependencies](.agents/NAV.md) when useful. On request, at risk of losing unfinished work or at a major transition, offer [one continuation](.agents/skills/task-handoff/SKILL.md). Continue here until the owner explicitly approves a switch.
