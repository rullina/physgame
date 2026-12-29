# Working agreements

## Start here on every task

Use `rullina/physgame` and the latest available assigned base. Check revision, local edits and competing work before changing shared files. Preserve others’ work. Current owner direction overrides old trials. No name prompt. Identify work by task, branch and revision. Work alone unless the owner explicitly requests agents for this task in this chat. No takeover or duplication without explicit reassignment. Continue independent work around blockers.

- For a narrow question, rules, tests or tools, use the relevant source and check. For changes to the skill library run `python Tools/check_skills.py`. A roadmap or handoff never assigns work.
- For gameplay, check the current section of the [handoff](Docs/Handoff.md), the active [stage and gate](Docs/Plan.md#stages) and the affected [design](Docs/Design.md). Verify later changes against `origin/main`. Keep milestone numbers distinct from stages. Sled, pumpkin and catapult trials are retired, even on old branches.
- For assignment, review, evidence, assets or delivery use the matching section of [Protocols](Docs/Protocols.md). Reuse relevant evidence from the same revision. Imported examples and grants from other projects carry no authority.

## Stage gates

Build a funny, largely wordless low-poly 3D physics adventure in Unity for students. Keep solo viable and design for two-player cooperation. Make running, grabbing and experimenting fun before explaining the physics. A student should want to show a friend what happened, try a stranger idea and explain why it worked. Use Human: Fall Flat for forgiving control and RV There Yet? for art, scale and continuous travel. Aim for 30+ minutes of voluntary play and stable 60+ FPS on desktop. Neither is proven.

Desktop only, including UI, browser tests, builds and CI. Defer all phone and tablet work, including emulation, until the owner reopens it. One stage at a time. Pass its gate before advancing. One game-code writer, no parallel features. Write game code only where Unity can run. Cloud agents research and review. Warn once before starting work that would lower quality or skip a gate. The owner decides.

## Revisit decisions when a better option emerges

Before a design question, including resumed interviews, check [decisions](Docs/DecisionHistory.md), [references](Docs/References.md), the relevant [interview](Docs/Recovery.md), newer owner decisions and related PRs. Review both selected images before changing the opening or physics presentation. Carry settled answers forward.

Keep the baseline until the owner agrees to a change. A direct instruction settles only its stated scope. For a material fork, explain the player-visible tradeoff, recommendation and comparison test. Ask one unresolved question in chat and wait on that choice. A proposal grants no permission. Show actual Unity results before advancing.

Record changed decisions in the same PR in the brief and relevant history or references, with scope, rationale, evidence and what they replace. Keep trials local to their scope. Update handoff on milestone changes. Make the result findable without chat.

## Chat is the owner's interface

Handle authorized research, GitHub, reviews and PRs yourself. Ask in chat only for missing authority, access or decisions. Give the owner a self-contained result with evidence, relevant visuals, risks and remaining actions. Links are optional. Record verified state and decisions in Git without chat, credentials, personal links, caches or raw assets. No extra publishing, spending or destructive authority.

## AI-optimized English

**Mode EN**

Accept any input language. Use natural Russian for the owner, including questions, approvals, updates, reports, HTML and infographic labels or captions, even in Git. Avoid duplicate translations.

Use concise English for internal work, research, searches, tools, agents, prompts, skills, handoffs, docs, code comments and GitHub writing.

Keep local names, addresses and terms verbatim, including in searches and GitHub. Never translate or transliterate them. Preserve quotes, commands, paths, identifiers, machine values and localization. Keep permissions, conditions, exceptions, exact values, evidence, uncertainty, checks and stop rules intact. Preserve dialogue, subtitles, UI, player-facing and third-party material unless explicitly targeted.

Open [the writing skill](.agents/skills/ai-optimized-english/SKILL.md) only for writing or revising rules, skills, prompts or long docs, at most once per task.

## Website access

On a failed source, verify URL, content and error or HTTP status. Distinguish DNS, TLS, timeout, outage, rate limits, sign-in, registration and network restrictions. Compare authorized sessions and, if permitted, routes with and without VPN or proxy. Respect retry delays. Retry safely after meaningful changes. Never bypass controls or blindly resubmit. Network changes and new accounts require permission.

If blocked, promptly report the page, symptoms, attempts, known cause or uncertainty and impact. Request only the needed action (sign-in, registration, CAPTCHA or network switch). Continue independent work with other reliable sources. Recheck the original after the fix. Claim access only on verified content.

## Git and delivery

Branch `area/task` from verified `origin/main` or assigned base. Focused English commits and a PR. Never push directly to main, rewrite shared history or force-push another worker’s branch.

- Changes under `Assets/`, `Packages/` or `ProjectSettings/` require the owner’s yes to a build, video or capture from the real game before merge. Agent authorization to merge own docs, rules and CI PRs needs no reconfirmation. Never merge others’ work under this grant.
- Require [Unity compilation](Docs/Protocols.md#unity-compilation) for Unity inputs or the build workflow. For every merge follow [PR checks](Docs/Protocols.md#pull-requests). Check latest head, base, diff, local tests, required reviews, feedback, CI and GitHub mergeability. Stop on conflicts, failed or pending checks, unresolved concerns or missing required proof. For other work without CI disclose that and verify locally. Recheck changes, pin the verified head and confirm main afterward.
- Keep builds local unless delivery is requested. No mandatory ZIP, release or cross-repository upload.

## Unity

Root project, version in `ProjectSettings/ProjectVersion.txt`. Keep metadata with files and folders, both package files, GUIDs and approved visuals. Scene `Assets/Scenes/Meadow.unity`. Read the [overwrite warning](README.md#project-map) before running the generator.

Game changes count as done only when built by the editor, run and captured in game. Label external renders. Separate intent, merged code, editor checks, player tests, measured performance and owner acceptance.

## Skills

Use only the matching entry and required references. Prefer the repository version over an installed duplicate. Report missing tools and use permitted alternatives. A skill grants no authority. Follow the [writing rules](#ai-optimized-english).

- Explicit [Foundation](.agents/skills/fundament/SKILL.md) interview, [research](.agents/skills/research/SKILL.md) for a pending decision, [asset comparison](.agents/skills/asset-search/SKILL.md) for selection only.
- Requested single-task [handoff](.agents/skills/task-handoff/SKILL.md), [agent workflow audit](.agents/skills/project-audit/SKILL.md) or [benchmark](.agents/skills/poligon/SKILL.md) of prompts, models or effort.
- For defects, use [PhysX](.agents/skills/fix-3d-physics-collisions/SKILL.md) or [profiler captures](.agents/skills/analyze-profiler-captures/SKILL.md) first when applicable. Use [general debugging](.agents/skills/systematic-debugging/SKILL.md) for other or unresolved failures. Do not repeat diagnosis.
- [CLI discovery or connection](.agents/skills/unity-cli/SKILL.md) as needed. [Live Unity](.agents/skills/unity-pipeline/SKILL.md) for editor or dev Player control, tests or captures. Skip editor setup for static review.
- [Desktop browser CLI](.agents/skills/playwright/SKILL.md) for repeatable gaps in existing checks. [Failed Actions](.agents/skills/gh-fix-ci/SKILL.md) only on failing checks, with approval before fixes.
- [Library maintenance and validation](Docs/SkillSources.md).

## Code navigation and chat handoff

Choose tools without prompting the owner. Use direct search for simple lookups. When available and worthwhile, use Serena for exact definitions, cross-file references and refactoring, and Graphify for dependencies across modules. Check the graph against this checkout and local changes. Build or refresh it locally outside the worktree only if worth the cost. Verify important links in source. If tools are missing or results incomplete, use source, compiler checks or tests.

For unfinished work, prepare a handoff when conflicting or lost context risks mistakes or repeated work, or a change of phase or responsibility would benefit from a fresh chat. Length alone is insufficient. This is a standing request to draft with [task-handoff](.agents/skills/task-handoff/SKILL.md). Include the goal, decisions, constraints, verified revision and changes, checks, gaps and next permitted step. Flag anything inaccessible to the recipient. Omit secrets and private data.

Show the draft here, explain the benefit and offer the switch once. Continue authorized work here. Creating a new chat, sending context or moving work requires explicit owner approval. After a refusal, reconsider only if circumstances materially change.
