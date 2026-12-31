# Continue from Meadow

**First task · Check the plank lift from both ends in F2.** The camera now clears a scripted grab. We still need to see whether it stays comfortable during an off-centre lift, a manual turn and a quick throw. Capture that sequence before tuning anything. If both ends look good, keep the camera and go to the [opening and replay](#2-first-kick-and-the-two-balls).

[Playtest record](Progress.md#valley31) · [12 Windows frames](Progress/Valley31.jpg) · [Short test commands](#short-checks) · [Design gates](Plan.md#stages) · [Earlier handoffs](#historical-notes)

## Starting point

The owner requested integration of [PR #47](https://github.com/rullina/physgame/pull/47). [`87cb1ec`](https://github.com/rullina/physgame/commit/87cb1ecc72cbc1027910a6fd614d3edabfe7ba6f) on `main` has the game files from [`08a43b8`](https://github.com/rullina/physgame/commit/08a43b84df24d05e5b3bbd326d9cccaec49ad1ab), the Valley31B Windows build, plus its evidence. The replay ships in source. Do not restore the old ZIP, check out PR #32 or resume the earlier review hold.

The immediate goal is a funny solo toy. Can someone run, fall, grab, throw and want to try again without a lesson? The opening, live study, replay and rope crossing are playable trials. The crossing is a separate scene. Human enjoyment, learning, a sustained frame budget and the final art pass remain open. The [stage gates](Plan.md#stages) and [module numbers](Progress.md#play-m05) measure different things.

1. Read [AGENTS.md](../AGENTS.md) and the [Unity protocol](Protocols.md#unity). In your own checkout, check `git status -sb` and `git remote -v`. Fetch main explicitly with `git fetch origin refs/heads/main:refs/remotes/origin/main` because the original clone tracks a single branch. Check `git diff --stat 87cb1ec..origin/main -- Assets Packages ProjectSettings` for intervening game changes. Start a focused branch from current `origin/main`. Preserve other work.
2. Use a Windows desktop with the **visible Unity 6000.7.0f1 Editor**, Windows build support and [Meadow](../Assets/Scenes/Meadow.unity) open. Enter Play Mode, focus Game and capture a real frame. Stop and report if either Play Mode or Game capture is unavailable. Resolve compiler and Console errors before feature edits. Never clear away the evidence. [MeadowStudio.Build overwrites authored files](../README.md#project-map).
3. Keep local checks **short, one at a time**, with one game-code writer. Close only your own Editor and Players. No batch Editor, long rounds, extended benchmark or unattended soak on the owner's PC. Without Unity, inspect the source and the committed captures, then report what still needs a live check. CI verifies compilation separately.

## 1. Camera and hands

- Press F2. Find the pine plank at world X/Z `-2.12, -2.17` ([placement](../Assets/Scripts/Movement/MeadowKit.cs)). Approach one end, press E, turn the camera, tap and release the left mouse button. Use R to reset. Mirror the approach at the other end. Compare with a centred pickup and a held charge. Try the barrel if the shoulder timing changes.
- Inspect the first few frames, highest camera position and return to aim. Look for an arm covering the grip, a forced yaw, a jump on release or a lost explorer. Save the first bad frame with the approach, input and prop. A centre ray can pass while the hand is hidden.
- On the short carry route, require fewer than 1% blocked item-centre samples, no lost explorer frames, no release contact errors and no replay restoration faults. Valley31B recorded 2,843/2,843 clear rays on that route. Compare the planar launch error against 0.000 m/s. Treat comfort as a separate observation.
- If reproduced, compare [OrbitCamera.FrameExplorer](../Assets/Scripts/Movement/OrbitCamera.cs) with [MeadowGrip](../Assets/Scripts/Movement/MeadowGrip.cs) and [the sight probe](../Assets/Benchmark/MeadowRun.Actions.cs). Change one cause. Keep world-space aim, collision shapes and the probe intact. Replay both the failing and opposite approach.

## 2. First kick and the two balls

Read the [opening and diagram references](References.md#owner-selected-visual-references) before visual changes. Keep [the current controls](Design.md#last-throw) until a concrete failure warrants a change.

| Try | What to inspect | First files to inspect |
| --- | --- | --- |
| F1, wait, then G | The hall stays monochrome until boot contact. Colour starts at the ball and follows its path. Watch the first grass and the boundary through a tree. | [ValleyPlay](../Assets/Scripts/Valley/ValleyPlay.cs), [BootKick](../Assets/Scripts/Valley/BootKick.cs), [LivingTrack](../Assets/Scripts/Valley/LivingTrack.cs) |
| F2, E on the ball, keep the starting aim, hold left mouse for full charge and release. Stay still. Then try a higher aim. | The flower drops the twin. The level pair lands within 0.020 s with horizontal drift below 0.01 m/s. The lofted ball lands later. Valley31B measured 0.400/0.400 s and 0.740/0.400 s. Keep the first attempt free of predictions. | [MeadowPair](../Assets/Scripts/Movement/MeadowPair.cs), [flight checks](../Assets/Benchmark/MeadowRun.Pair.cs) |
| V during motion, C to switch diagrams, V to return near the spruce | The world fades to monochrome while play continues. Restore aim. Show one body. Separate velocity and acceleration from forces. In free flight show gravity alone. Check measured support, friction opposing slip and applied force only when present. Buoyancy waits for simulated fluid. | [SideLens](../Assets/Scripts/Valley/SideLens.cs), [MotionStudy](../Assets/Scripts/Valley/MotionStudy.cs), [ContactForces](../Assets/Scripts/Valley/ContactForces.cs) |
| First matched pair, then T or D-pad down on a miss. Skip once and let another finish. | The first stationary success can play automatically. At quarter speed show elapsed path only. Check amber horizontal and mint vertical tips, their common origin, apex sign change and labels over the spinning plank. Return with live state, input, view and time scale restored. | [MeadowReplay](../Assets/Scripts/Movement/MeadowReplay.cs), [drawing](../Assets/Scripts/Movement/MeadowReplay.Drawing.cs), [framing](../Assets/Scripts/Movement/MeadowReplay.View.cs) |

Inspect the actual 1280 × 720 frames around the apex, then a 4:3 refit and return. Compare [the second row and the barrel in row three](Progress/Valley31.jpg). The last five-prop run passed the 0.25 px endpoint tolerance on 220 frames. It cannot detect a label hidden by texture or a tiny tip merging with its origin. If that happens, try moving the label first. Preserve signed lengths and the real zero.

## 3. RopePass in both directions

F3 loads the truck. Drive with WASD, use Space for the handbrake. Enter near a post, correct once, cross, then back out without R. Orbit manually near the pillar. Check the cab edges, both rear tracks, sound at plank joints and recovery of the view. Use R last. A visible screen coordinate can still be behind a post.

- [Angled approaches](../Assets/Benchmark/ValleySmoke.Drive.cs) start at ±0.55 m offset and 8° yaw. Require four wheel contacts, >3 cm wheel-core clearance, <50 cm per position step, both rear track points framed in reverse and an arrival cue only after a forward crossing. Inspect [TruckCamera](../Assets/Scripts/Vehicle/TruckCamera.cs) and [TruckController](../Assets/Scripts/Vehicle/TruckController.cs) for camera and steering issues.
- [Edge loads](../Assets/Benchmark/ValleySmoke.Edges.cs) start straight at ±1.20 m. Look for 4–14 cm of sag, the loaded edge 1–5 cm lower and both values within 5 mm of zero after reset. Trace [TimberDeck](../Assets/Scripts/Valley/TimberDeck.cs), [SpanRopes](../Assets/Scripts/Valley/SpanRopes.cs) and [PassSound](../Assets/Scripts/Valley/PassSound.cs). The upper cables stay anchored. The deck responds to wheel load without a cable-tension simulation.

## Short checks

Pick the route that covers the change. Use a fresh Play session or Player process and a new output path outside the repository each time. For a Windows x64 build, keep the [enabled scenes](../ProjectSettings/EditorBuildSettings.asset) in order **Meadow → FirstKick → RopePass**. Normal Windows play opens in the hall. Play from Meadow in the Editor starts directly on the grass.

| Question | Windows Player arguments | In Play Mode from Meadow, C# in namespace `Meadow.Benchmark` |
| --- | --- | --- |
| Carry, recovery and timing | `-meadowCheck <path> 6 3 26` | `MeadowRun.Launch(path, 6, 3, 26)` |
| Opening, paired throw, replay and centred drive | `-valleySmoke <path>` | `ValleySmoke.Launch(path)` |
| Five props, miss, replay and resize | `-valleyThrows <path>` | `ValleySmoke.Throws(path)` |
| Friction, spruce and offset loads | `-valleyEdges <path>` | `ValleySmoke.Edges(path)` |
| Angled crossings and reset | `-valleyDrive <path>` | `ValleySmoke.Drive(path)` |

Example for the first Windows comparison. Set the executable path to your own build. Run only when the PC is free.

```powershell
$player = (Resolve-Path 'D:\PhysgameQA\Win64\PhysicsMeadow.exe' -ErrorAction Stop).Path
$out = Join-Path 'D:\PhysgameQA' ('carry-' + [guid]::NewGuid().ToString('N'))
$flags = "-screen-fullscreen 0 -screen-width 1920 -screen-height 1080 -meadowCheck $out 6 3 26"
$run = Start-Process -FilePath $player -ArgumentList $flags -PassThru -Wait
if ($run.ExitCode -ne 0) { throw "Player exited $($run.ExitCode)" }
Get-Content -LiteralPath (Join-Path $out 'run.txt') -ErrorAction Stop
```

- [MeadowRun](../Assets/Benchmark/MeadowRun.cs) uses 26 active seconds here. Read `run.txt`, `actions.csv` and `replay.csv`. Check sample counts and errors even on exit 0. A blocked sample can create `sight.csv` with the first collider. A live interval over 50 ms creates `stalls.csv`. Match the frame, collection count and preceding progress write with a short profiler trace if it recurs. Preserve the original failure. Ten older stalls have no confirmed cause.
- Only the separate uncapped 1080p Player run measures live timing here. It excludes the first 10 s, last 2 s and playback. Valley31B averaged 493.58 FPS over 14.002 s, p95 3.430 ms, max 34.798 ms, with competing host work. Record hardware, resolution, focus, p95, p99, max and counts over 16.67 and 50 ms. Keep the Editor shutdown JobTempAlloc and Windows D3D12 info queue diagnostics separate from Play errors.
- [ValleySmoke](../Assets/Benchmark/ValleySmoke.cs) targets 60 FPS. Use 1280 × 720. Check `log.txt` for every expected step, `end.txt` for `errors 0`, the saved PNGs and Player exit code. Inspect motion and audio separately. Keep recording off for timing.
- [PR compilation](https://github.com/rullina/physgame/actions/runs/52683828824) and [main compilation](https://github.com/rullina/physgame/actions/runs/53009043881) record the Win64 build checks for #47. Only the source, selected captures and written results are in Git. Rebuild locally for a new game check.

## What to deliver next

1. For the first reproduced issue, record before/after frames, input, revision, changed variable and a counterexample in [Progress.md](Progress.md). Repeat the relevant short check in the visible Editor and Windows build. If no failure appears, record the coverage and leave tuning alone.
2. At the next human session, let a new player find the kick and throw without hints. After the lofted attempt, ask which ball would land first on a level throw. Record their explanation, whether they retry on their own and what they say the arrows mean. Keep prompted answers separate from spontaneous observations. Mark unavailable feedback as pending. Follow the [original gates](Plan.md#stages) before declaring a stage complete.
3. Use those observations to select one polish change on this route. Module 7 candidates are silhouette against grass, impact dust, light and label contrast. Compare at the same camera and resolution. Leave a connected journey, new levels and [co-op #33](https://github.com/rullina/physgame/issues/33) for a separate decision.
4. Update this handoff with the tested revision, remaining risk and first next action. Use a focused PR with [review and compilation checks](Protocols.md#pull-requests). Show actual game evidence for owner review before a future gameplay merge. The integration request covered this delivery.

## Historical notes

The entries below are dated records. Their branch names, review holds, draft recovery instructions and long test schedules are superseded by the current instructions above.

<details>
<summary>Earlier trials, movement history and supporting evidence</summary>

## December 30, 2026 · Valley30

Start with [Valley30](Progress.md#valley30) on `toy-slice`. The local replay draft from December 27 is integrated and adapted to the live study. Do not copy it over the current sources. F1 starts the opening. F2 goes to Meadow. E picks up the ball. Hold the left mouse button for a full charge and release without moving the aim. The first paired success can trigger a short replay. T starts or skips it. V and C remain live controls. F3 loads the crossing. The three scenes remain separate. Keep the owner's short test limit and leave the review PR open.

Next, prioritize these checks in order.

1. Isolate the ten frame spikes above 50 ms and the 75 missed live item samples on the short uncapped route. Make the short vertical component easier to read against a rotating prop. The plank can be nearly edge-on. Check the geometric scale, the zero crossing at the apex and the two small labels at 1280 × 720.
2. Test a real steering correction and a reverse approach near the end post. The two current offset cases start straight at ±1.20 m. Listen for repeated hits and check the truck camera near a tower.
3. Compare the handoff from live view to replay with a player who has not seen the controls. Can they predict a horizontal throw after trying a lofted one? Preserve the absence of an answer prompt. Record owner feedback separately from automated results.

The Windows build used game revision `5b33887` with 29 Player screenshots. The earlier notes are historical. The long rounds, continuous journey and co-op remain outside this short pass. Do not infer human acceptance from a successful build.

## December 29, 2026 · Desktop prototype review

Start with [the current trial](Progress.md#valley-prototype). Build the three enabled scenes with Meadow first. F1 enters the opening, F2 is direct Meadow, and F3 goes to the truck. V changes the view, C changes the diagram while studying, and G kicks. Keep the owner’s short local test limit. Compare against M05 before calling anything accepted. Preserve the local replay draft and the scope of #33.

The Windows prototype at `14fc2b7` passed a 22.81 s scripted check including paired landings and one centred drive. See the [results and limitations](Progress.md#december-29-results). The next short checks should cover a sliding crate changing direction, an offset approach to the bridge and restoring the camera beside a tree. Keep the release candidate local for owner review.

The review should settle three questions. Is the first kick obvious? Can a student tell the airborne body has no normal reaction? Can a driver feel the bridge load and recover from a bad approach? The old replay and art checks below are deferred.

## Earlier checkpoint · December 28, 2026

The earlier plan was to start with the **M05 regression check**, then tackle **module 6, last-throw replay**. This is the next task for a Unity developer on the owner's PC. Do not restart the archived trials or take up co-op issue #33. The module numbers below follow the [playtest log](Progress.md), distinct from the design stages in the [plan](Plan.md).

**Baseline.** [PR #34](https://github.com/rullina/physgame/pull/34) integrated the tested game at `ab9b16e` into `main` at `e3b81d2`. Check current main for later game changes. M05 covers movement, throwing, five props, sound and paired landings. Windows measured 312.70 FPS over 69 s at 1080p on an RTX 3060. Only the movement route ran for ten continuous minutes. Human enjoyment, learning and owner acceptance remain open.

1. **Reproduce before editing.** In a fresh working copy, use Unity 6000.7.0f1 with the editor open on `Assets/Scenes/Meadow.unity`. Follow [the test method](Progress.md#reproduce-a-round). Stop if Play Mode or real Game view capture fails. Clear compile and console errors first. Check the emergency 138.4° camera turn by granite on the 605 s movement route. Repeat module 5 round 3 for 312 s. M5C flagged a missing plank sound after a second knock. The revised check passed only in Windows. Compare first contacts and cues, verify both balls separately and retain the captures. All five horizontal pairs should land together within one 0.020 s step. A lofted throw should miss.
2. **Recover the draft.** Replay is absent from M05 and main at closeout. The owner's local workspace has `Meadow-Replay-Draft.zip` in the original chat outputs and 17 source files in `../work/replay/` relative to the original checkout. The ZIP SHA-256 is `4fd60adbdda84b8bd12ed632a39a0731ce6db4e75a7aa31a8e5d974a435d37cd`. A cloud checkout does not contain it. If unavailable, request that archive before reusing the draft. Read its README, compare against current sources, preserve existing GUIDs and import the four new scripts with their metadata. Only compiler reference checks ran.
3. **Test replay.** Apply the [module 6 checks](Progress.md#6-last-throw). Verify the automatic first success, a manual miss, skip, resize, reset and return to live control. Check actual playback and restored simulation state. Record at least three 300 s editor rounds, review five issues each round, retest earlier modules and simplify after six failed rounds. Build and launch Win64, measure live FPS separately from replay and save evidence in the log. Close the editor and Player you launched. Show real gameplay for owner review before merging game changes.

**After replay.** Module 7 covers lighting, colour, grass, dust, impacts and readability on this route. Reserve a ten-minute unprompted playtest for the integrated slice. Keep the [human acceptance checks](Plan.md#stages) separate from automated results.

## Earlier milestones

**Gated plan (2026-12-27).** The owner agreed to the [gated plan](Plan.md). Stage 0 is active. Trials, two-player co-op and exam pages are no longer on main. They are on branch `archive/trials-2026-12-27`. A fresh editor build and FPS measurement on the owner's PC are still pending. Unverified lead: before #30 the movement code reset the rigged model's root rotation, so a Z-up FBX import would lie on its side. Check it in the editor against the reported flipping.

**Current state.** The owner accepted Meadow's demo look. [PR #16](https://github.com/rullina/physgame/pull/16) removed the sled, pumpkin and catapult levels. [PR #17](https://github.com/rullina/physgame/pull/17) changed collision and balance handling after the owner reported repeated flips. The change is on main. Unity verification and owner feedback on movement are still pending.

**Box demo (2026-12-25).** The owner asked for a simple Meadow demo with a box and vectors for kinematics and dynamics. Press Play in Meadow. The [box demo](../Assets/Scripts/Demo/BoxDemo.cs) adds a 10 kg crate with arrows for velocity, acceleration, weight, ground force, friction, push and total force. Walk into it, hold E to push, G to kick, I for a slippery crate, T for slow motion, V for arrow views, keys 1 to 3 for flat, gentle and steep ground. The arrows come from the crate's measured change in velocity and its contacts. It is a demo, not a level or an accepted lesson design. Improved patch friction is now on in the [physics settings](../ProjectSettings/DynamicsManager.asset), so friction does not exceed the textbook value. Checked by a compile against Unity 6000.7.0f1 libraries and a PhysX 4.1 run outside Unity. Not yet run in Unity or tried by the owner.

**Truck (2026-12-25).** The owner asked for a car in the look of the colorful winter pictures. In Unity choose **Physgame > Test drive the truck**: a temporary snowy test ground, no saved scene changes. WASD or arrows drive, Space is the handbrake, R rights the truck. Drag the [truck prefab](../Assets/Prefabs/Vehicle/Truck.prefab) into any scene to reuse it; the [model source](../ArtSource/Vehicle/README.md) rebuilds it. No driver, entering or leaving, sound, story or deliveries yet. Driving was checked on PhysX 4.1 with a stand-in for Unity, the model in Blender only. Not yet run in Unity or tried by the owner.

**Before asking the owner**, read the [game brief](Design.md), [decision history](DecisionHistory.md), [references](References.md) and relevant [interview section](Recovery.md). Human: Fall Flat guides handling. For design work, carry forward the agreed audience, motivation, controls, reward rules and replay. Check the latest story discussion. Resolve only the next unsettled choice in chat. For implementation work, verify the active revision and reproduce the relevant behavior. A requested removal or reported fix can precede its merge.

**Movement verification.** On a build containing #17, compare nimble and heavy movement. Sprint past trees and rocks at a shallow angle, then try direct impacts, steep landings and deliberate flops with Q. Check recovery. Record the revision, explorer, movement profile and steps for any unexpected flip. Reproduce it before changing the tuning.

**Naming.** The title remains open. Use `physgame` for the repository and keep the Unity product identifier `PhysicsMeadow` until a rename is approved.

**Verified before migration.** Unity 6000.7.0f1 on Windows rendered the [three camera views](../Frames), reopened the saved scene with its meshes and material, and entered Play Mode with Meadow and Main Camera active. The owner viewed the scene. These are static frames rendered at 5120 × 2880 and downsampled to 2560 × 1440. They do not measure gameplay performance.

**Saved scene and runtime.** The original Meadow figure has separate mesh parts. On Play, the movement scripts use [rigged explorers](../ArtSource/Characters/README.md) and a runtime ground copy without the old baked shadow. The saved scene is unchanged. The scenery, water and dam are decorative in the base movement test. The elastic ball remains planned.

**Early movement evidence, before the rig update.** At that point no Unity run had been verified. The scripts type-check against Unity 2021.3 reference assemblies with the Unity 6 renames mapped back and a stand-in for the Input System. A MuJoCo stand-in with the same shapes, masses and control rules stood, walked, braked, jumped and got up. PhysX joints behave differently, so treat every tuning value as untested.

**Movement decision.** On 2026-12-25 the owner chose a full floppy ragdoll over the recommended springy capsule with code-driven limbs. No asset or middleware was approved. In the first build every body part is a rigid body, but a hidden hip spring carries the weight and a torque keeps balance. The legs swing and collide without balancing the body on their own. The owner later reported repeated flips. Verify control and recovery in Unity before requesting new tuning feedback.

**Winter map (built 2026-12-25, not yet run in Unity).** Owner asked for a winter map like the colorful reference pictures, with a car built in parallel. Open `Assets/Scenes/Winter.unity`. [WinterMap](../Assets/Winter/Scripts/WinterMap.cs) generates everything in editor and Play; nothing generated is saved. About 1 km loop road: camp, forest, frozen lake, gorge bridge, mountain pass. Play controls: WASD, Shift, Space, Q; 1 to 5 jump between places. The truck is parked at the camp: E gets in and out. No story or puzzles. Checked: scripts compile against Unity 6000.7.0f1 libraries; shaders pass a glslang syntax check with stand-in URP functions; pictures drawn outside Unity. Unchecked: Unity import, physics, frame rate, owner acceptance.

## Revision history and test notes

Entries below describe their own builds. The newer direction above overrides earlier milestones and next steps.

**Levels removed (2026-12-25).** The owner rejected the sled lesson, the pumpkin drop and the Gorge Crossing catapult puzzle as disconnected gimmicks and asked to remove them. Their code is in Git history up to `219d541`. The next work is design with the owner: vision and learning goals, story, physics concepts, mechanics, then level order. Implement nothing until the step is agreed. See [game direction](Design.md#levels).

**Bug pass (2026-12-25).** The movement scripts ran in a stand-in for Unity on PhysX 4.1.1. An explorer draped on a rock or under branches could stay down for good; it now hops free after 2.5 s. This is not a Unity run.

**First test.** Press Play in Meadow. Keys 1 to 3 pick the meadow, the gentle slope and the steep slope. Tab switches nimble and heavy. Start, sprint across the meadow, turn sharply, brake on the slope and jump back downhill. Check that the feet plant, the body carries weight, the camera obeys a manual turn and repeated landings stay stable. Compare the preferred nimble motion with the heavier alternative. Show the owner the actual result and get feedback before adding falls or props.

**Later steps.** Test balance and recovery, then the elastic ball, then lifting, gripping and throwing. Measure desktop performance after warm-up. Record hardware, build, resolution, frame times and stalls. Mobile work is deferred. The 60 FPS goal gives about 16.7 ms per frame.

**Workflow.** Follow [project rules](../AGENTS.md) and [working protocols](Protocols.md). The owner receives decisions and evidence in chat. Repository work goes through PRs.

**Migration scope.** The Git baseline includes Unity source, settings, checked-in scene assets, review frames, design history and original concept studies for this game. The abandoned HTML recreation, downloaded film and audio, unrelated browser tools and personal chat history stay outside Git.

**Rigged explorers (not yet in Unity).** Two skinned models with knees, elbows, fingers and thumbs, one male and one female, each with four outfits. See [their source and skeleton](../ArtSource/Characters/README.md). The movement test plays as them, with elbows and knees in the ragdoll: C switches explorer, X switches outfit, or d-pad left and right on a gamepad. Her ponytail swings on a spring. They were checked in Blender and in a PhysX simulation outside Unity. They have not been imported into an editor or seen by the owner in the game.

**All in `main`.** On 2026-12-25 the owner asked to merge everything. `main` holds the movement test, the PhysX bug fixes, both explorers, the frame-time capture and the world art kit. The levels that were merged with them are removed. The scripts compile against Unity 6000.7.0f1 libraries. Open `Assets/Scenes/Meadow.unity` and press Play.

**Movement evidence (#17).** In a ten-minute PhysX simulation, seed 1 produced 63 knockdowns before the change. Afterward, three seeds produced 1, 0 and 0. [Contact handling](../Assets/Scripts/Movement/ExplorerRagdoll.cs) now checks speed normal to the surface. A glancing contact is less likely to trigger a flop. A sufficiently hard direct hit can still do so. [Impact thresholds](../Assets/Scripts/Movement/MovementCore.cs) increased for both profiles. Grounded upright assistance increases past 25 degrees of lean outside recovery. The owner approved merging the change on 2026-12-25. This simulation does not establish Unity behavior.

**World art kit.** `ArtSource/World` generates 50 environment models into `Assets/Art/World` with three detail levels, colliders and one `Meadow/WorldKit` material. Checked in Blender only. Not yet imported into Unity, measured or accepted by the owner. No existing scene uses them. See [the kit notes](../ArtSource/World/README.md).

</details>
