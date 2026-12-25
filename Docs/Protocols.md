# Working protocols

[Owner instructions and skill routing](../AGENTS.md) apply throughout. Use the relevant section only.

## Intake and coordination

1. Read the task, prior decisions and current handoff. Check the branch, remote base, dirty files, active PRs and overlapping assignments before editing shared work.
2. For an assignment include the goal, allowed changes, exclusions, inputs, relevant paths, base revision, acceptance criteria, checks and stopping conditions. The task, branch and commit identify the work. No name prompt or external journal is required.
3. If multiple workers are explicitly authorized, give each distinct ownership. Identify dependencies, who integrates, what evidence each returns and where the handoff lives. On conflict, stop the overlapping work, explain the blocker and continue independent steps. Never duplicate a delegated task to save time.
4. Record meaningful changes in the task or handoff. Include current revision, completed work, verified evidence, gaps and next step. Keep recommendations, actual changes and owner decisions distinct. Use only authorized communication channels.
5. A continuation needs the actual patch or reachable revision. Record unsaved work separately. Verify access and the starting point after a context change. A draft never starts another worker or transfers authority.

For assignments and handoffs recommend model and effort for the remaining work. Use Sol Medium for narrow checks, Sol High for substantial work with a clear plan, Astra High for difficult decisions or cross-project coordination, or the closest available equivalent. Distinguish recommendations from actual configuration.

## Design and evidence

- For a design decision describe what the player sees and does. Test a representative action and one changed condition that could reverse the recommendation. Check prior work before paying for or recreating a solution.
- For a critical review, first walk the player or developer journey and write down your own findings. Then compare against earlier reports. Look for a plausible mistake while the system works as designed. Challenge the strongest finding with a counterexample. Separate observed behavior, inference and preference. A self-review is not independent.
- A useful physics check starts a sled uphill. At the turnaround its velocity reaches zero while its acceleration still points downhill. Change the slope or initial speed to test whether a learner can transfer the idea. A scripted display alone cannot demonstrate learning.
- For comparisons, keep conditions equal. Change one decisive variable, check the reverse case and preserve failures. Use [Benchmark](../.agents/skills/poligon/SKILL.md) for model or skill trials. Record subjective judgments separately from correctness, costs and measurements.

## Art and assets

Search by desired effect, alternative terms and implementation. Consider prior finalists, existing components, combinations, custom work and commissions. Compare like roles, source quality, target versions, adaptation effort, performance and maintenance. Stop when new evidence is unlikely to change the recommendation or a small trial would settle it. Preserve strong runners-up and revisit them when criteria change.

Separate the reference, the creator's claims, what you saw, inspected code and what ran in this project. A video cannot establish source availability, rights or performance. If a test rig is proposed, get the owner's decision before building it. Asset search alone grants no purchase, import or implementation authority.

Before importing external material, verify that the intended use is covered. Record creator, source, version or retrieval date, terms, permitted uses, required notices, changes and destination in `credits/`. Retain applicable licenses and notices. Mark gaps explicitly and keep uncertain material out of the game. Never assume another game's permissions apply here.

For environments, compare scale, axes, elevations, surface contacts, adjacent edges and sight lines at player height. Preserve identifiers. Update source data and generator together where applicable. Regenerate in isolation and compare results before replacing any authored scene.

## Unity

The root contains the project. Confirm `ProjectSettings/ProjectVersion.txt` and the package lock. For live Unity work start in PowerShell at the repository root.

```powershell
$env:UNITY_PROJECT_PATH = (Resolve-Path .).Path
unity pipeline editors --json
unity command console status
unity command editor status
```

Check the editor path, version, readiness, Safe Mode, active scene and unsaved work. Preserve the initial console cursor, Play Mode and background settings. Leave another worker's scene and editor untouched. Never clear the console. Keep diagnostics out of the shipped game. Avoid an editor launch for a text-only change.

Match verification to the change. Report fresh import, compilation, editor, desktop player, visual, sound and performance checks separately. For motion, test starts, abrupt reversals, landings, slopes and repeated inputs. Compare collisions in open space and by a wall. Verify contact and sound timing, camera overrides and recovery from interruption. Recheck the original failure after fixes.

Measure desktop performance after warm-up. Record hardware, resolution, build, frame-time distribution and stalls. An average of 60 FPS alone cannot establish the 16.7 ms frame budget. Check the actual desktop player before claiming player performance. Keep mobile work deferred.

## Pull requests

- Verify the base, use a short area-prefixed commit and stage only intended files. Keep Unity metadata. Exclude caches, executables, builds, paid source files and secrets. For large files over 50 MB, use a suitable approved delivery path outside normal Git history.
- In each PR describe the change, evidence, environment and remaining risk. For failing Actions, inspect the failed job and relevant logs. Reassess after new commits. An absent check is not a successful run.
- Follow the [merge conditions](../AGENTS.md#git-and-delivery). Verify the head, required checks and reviews, unresolved threads, conflicts and any relevant base changes immediately before merging. If blocked, leave the PR open and explain in chat. Verify the merged revision on main and preserve unrelated local changes.
- Give the owner an actionable result directly in chat. For a requested build or artifact, check that the delivered copy opens and matches the tested version. Give a checksum when integrity matters. Do not require GitHub access or a separate archive for ordinary results.

## Unity compilation

[Unity compile](../.github/workflows/unity-compile.yml) builds the root project for Win64 Mono on PRs and main pushes changing `Assets/`, `Packages/`, `ProjectSettings/` or that workflow. Run manually for other build inputs. Require a successful build and nonempty player, UnityPlayer.dll and Assembly-CSharp.dll for the reviewed revision. Check the PR head and the tested merge revision. Repeat after relevant base changes. A skipped job, missing activation or reference-only compilation leaves Unity unverified.

Only the owner configures activation. In GitHub open Settings → Secrets and variables → Actions → New repository secret. Set `UNITY_EMAIL` and `UNITY_PASSWORD` separately for an eligible Unity ID with an active Personal license. A runner-compatible `UNITY_LICENSE` is an alternative when the pair is absent. Never commit values, paste them into chat or use a license bound to a different machine. See [GameCI activation](https://game.ci/docs/github/activation/). Use trusted code only. Fork PRs stop before activation. Rerun the failed job on the current PR and verify the build and file checks. After merge verify the main run separately.

**Open verification from [PR #4](https://github.com/rullina/physgame/pull/4).** The merge did not establish an owner-PC baseline. On the owner's Windows PC close Unity, preserve any previous benchmark output and run `powershell -ExecutionPolicy Bypass -File Tools\measure.ps1` from a clean checkout with the project's editor version and Windows build support. Leave the fullscreen player focused for 2–4 minutes. Return `Builds/Benchmark/report.txt` in chat with revision and PC details. Record the verified result in the handoff. The benchmark uses `MEADOW_BENCH`. A normal CI build cannot verify this run, gameplay or FPS.
