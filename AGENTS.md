# Working agreements

## Chat is the owner's interface

The agent reads and writes GitHub within the authorized task. Handle repository research, documentation, Git operations, issues, reviews and PRs as needed. Never require the owner to read a repository page, review a diff on GitHub, write GitHub text or relay information the agent can obtain. Ask for decisions and approvals in chat. If access blocks an action, explain the exact blocker and the smallest action only the owner can take.

Deliver a self-contained chat result. Include the outcome, material changes, evidence, risks, open decisions and any next step that matters. Show relevant visuals directly. Links are optional references. Record approved decisions and verified state in Git so future agents can resume without the transcript. Keep private conversation out of the repository. This workflow does not expand permission to publish, spend or perform destructive operations.

## AI-optimized English

Use English for all replies, questions, inter-agent messages, prompts, tools, documentation, comments and GitHub text, regardless of input language. Use the [ai-optimized-english skill](.agents/skills/ai-optimized-english/SKILL.md) for writing standards and consequential rewrites. Preserve the correct result with fewer tokens. Keep authority, conditions, exceptions, exact values, evidence, uncertainty, checks and stop rules. Remove repetition.

## Decisions and delivery

Read [the handoff](Docs/Handoff.md) and the relevant [design decisions](Docs/Design.md). Inspect the working tree before edits. Preserve unrelated work. Keep GitHub current when the owner requests delivery. Never commit credentials, machine-specific paths, caches or unlicensed assets.

Follow the owner's stepwise design process (Fundament). Check prior decisions before asking. At a material design fork, explain the player-visible tradeoff, recommend a direction with a reason, then ask one question and wait. Keep accepted decisions separate from experiments. Do not reopen settled choices without new evidence. A proposal alone does not authorize implementation, purchasing, publishing, or changing scope.

Work on the approved step only. Show actual Unity results for review before moving on. Distinguish automated checks from owner acceptance, and editor measurements from target-device results. State what failed, what remains unverified and the next decision. Update the handoff when the milestone changes.

## Unity

- Open the repository root using the version in `ProjectSettings/ProjectVersion.txt`. Keep asset and folder metadata with their assets. Commit both package files.
- The active scene is `Assets/Scenes/Meadow.unity`. Preserve its GUIDs and the approved appearance. Read the overwrite warning in the README before running the generator.
- Test changes in the affected environment. For motion, include starts, abrupt reversals, slopes, landings and repeated inputs. Report frame times on the actual target when making performance claims.
- Keep the old video-based experiment outside this game. Do not transfer third-party media or unrelated project code without permission and applicable rights.
