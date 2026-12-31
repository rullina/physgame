# Meadow playtests

[Continue from the current handoff](Handoff.md) · [Short check commands](Handoff.md#short-checks) · [Integrated game revision](https://github.com/rullina/physgame/commit/87cb1ecc72cbc1027910a6fd614d3edabfe7ba6f)

This log began at PR #32 (`34372c0`). Local tests use a windowed Unity 6000.7.0f1 Editor on `Assets/Scenes/Meadow.unity` and separate Windows Players. Earlier test schedules and draft states describe their own revisions. The static-camera benchmark does not measure this slice.

## Valley31

Windowed Unity 6000.7.0f1, existing three scenes, short desktop checks only. See [Windows captures](Progress/Valley31.jpg). Follow [Valley30 controls](#valley30). The new test uses `ValleySmoke.Drive(path)` in Play Mode or `-valleyDrive <empty folder>` in Windows.

| Check | Acceptance for this pass |
| --- | --- |
| Lift and camera | On the same `-meadowCheck <path> 6 3 26` route, reduce the 75/1,075 centre-ray misses below 1%. No lost explorer, planar release error or restoration errors. Report all measured intervals >50 ms. |
| Replay | In a native 1280 × 720 window, record each object, switch the aspect ratio, then restore it. Check signed component projection to 0.25 px in flight. Capture the first falling frame within 2 px of the zero crossing. Inspect separate labels, the short shaft and the common origin. |
| Truck | Start 7 m from either bank at 8° yaw with ±0.55 m lateral offsets. Correct once. Retain four contacts, >3 cm core clearance, no position step over 50 cm and no premature arrival cue. See both rear tracks in the view on the way back. Recover the full camera boom on the first rendered reset frame. |

### What changed

The first Editor run had 16/286 blocked rays. The next had 9/272. The right forearm and upper arm passed over the plank centre. A temporary 80-angle sweep on the same 30 poses found a clear elevated view. Hold the side view through the low part of the lift, then ease back. Leave the launch heading and colliders untouched. A later capture had 1/287 misses on the barrel, so its shoulder movement starts faster and travels slightly farther. A failed centre ray does not measure the fraction of pixels obscured.

The two velocity arrows share one ring. The labels have their own positions. Short arrows shrink to the measured tip instead of disappearing at a fixed threshold. The path still stops at the current sample. `-valleyThrows` compares the two screen components with recorded velocities up to the last free-flight interval. This checks the endpoints fed to the drawing code. Inspect the actual images for glyph overlap and near-zero visibility.

Countersteering now unwinds at 150°/s to neutral before turning at 90°/s. The test reached −1.2° from +34° in 240 ms. A reversing camera looks down the tracks without turning around. The first tower view compressed to 2.22 m. The first side correction recovered 8.60 m but a post still covered part of the cab. A wider clearance check now covers the cab centre and both edges. R clears the temporary offset. The arrival cue requires both a departure and loaded contact at midspan.

### Windows evidence · Valley31B · `08a43b8`

- The first build at `0f62795` missed 37/3,069 centre rays on the plank within a 59 ms window. A second temporary sweep covered those first ticks. Adjusting the peak angle and easing reduced misses to 0/111 in a short Editor pass. Neither diagnostic sweep ships.
- The final uncapped run recorded **2,843/2,843 visible**, 0 lost explorer frames, one recovery, 0.000 m/s planar launch error, 0/12 release contacts and two replays without changed state, cropping or pause faults. The scripted route exercised the plank and barrel. One route does not certify arbitrary grabs.
- i5-13500, RTX 3060, Direct3D 12, 1920 × 1080, VSync off, 26.001 active seconds, 30.086 s wall. The measured live window covered 6,911 frames in 14.002 s. **493.58 FPS**, median 1.818 ms, p95 3.430 ms, p99 4.589 ms, max 34.798 ms. One interval over 16.67 ms, none over 50 ms. Replay averaged 399.38 FPS separately. Another game process started after preflight and overlapped the sample. Host load varied. Reusing caption measurements, avoiding a per-frame array and preparing the ink atlas on entry do not establish a cause for the older spikes.
- Four independent 1280 × 720 checks with recording enabled, 40 screenshots. The centred crossing averaged 60.0 FPS capped at 60. The five replays passed the 0.25 px projection tolerance on 220 pre-contact frames. The first falling frame in the lofted replay rounded to 0.00 px vertically. The labels can still lie over a textured object or its trail. At very small speeds the tip merges into the origin.
- Angled crossings cleared the nearest tower or anchor collider by 0.701 m forward and 0.301 m in reverse, measured at the 0.30 m wheel cores. Both retained four wheel contacts. Both rear track points stayed in view for 200 sampled reverse frames. The projection check alone cannot rule out occlusion. Inspect the tower and reverse captures as well.
- The horizontal pair landed at 0.400 s each. The lofted flight took 0.740 s against 0.400 s for its twin. Slide friction opposed motion on 6/6 steps in each direction. Both straight 1.20 m offsets retained four contacts. The measured edge height differences were +2.81 cm and −2.81 cm. The camera returned from the spruce with no aim change.
- Build errors and warnings 0. Post-Play console errors 0. The final Editor emitted the previous native JobTempAlloc diagnostic at shutdown. Windows logs still show the D3D12 info queue diagnostic. No JobTempAlloc warning in the five Windows logs. No long soak or human acceptance in this pass.

## Valley30

Use Unity 6000.7.0f1. Open Meadow with the editor visible. Build Meadow, FirstKick and RopePass in that order for Windows x64. This is a review of the playable prototype. The owner asked for short desktop checks. The long M05 runs below cover the earlier game only.

### How to play

G kicks the ball. In the opening its path spreads colour. F2 enters the direct Meadow. Pick up the ball with E. Keep the original aim, hold the left mouse button until charged, then release. The nearby flower drops its ball when the paired setup is aligned. Raising the aim gives a different result. V opens and closes live inspection. C changes the diagram while inspecting. The first matched throw can trigger one automatic screening. T or D-pad down starts or skips a quarter-speed replay. R resets both the scene state and the recording. F3 loads the separate driving trial. WASD drives, Space brakes and R resets the truck.

### Short checks

Use a new output directory each time. In Play Mode call `Meadow.Benchmark.ValleySmoke.Launch(path)`, `.Throws(path)` or `.Edges(path)`. In the Player use `-valleySmoke <path>`, `-valleyThrows <path>` or `-valleyEdges <path>`. Append `-valleyFilm` to record game frames and stereo audio within that directory. The frame recorder reads Direct3D textures bottom-up. Use the slot numbers as a 30 Hz timeline. A missing slot is a skipped capture, not an extra simulation tick. A short uncapped comparison uses `-meadowCheck <path> 6 3 26` separately.

| Area | Pass condition |
| --- | --- |
| First flight | Both marks within one 0.020 s step. Both centres within 3.5 cm in height before impact. Horizontal velocity changes less than 0.01 m/s. Vertical velocity falls below −2.6 m/s and rebounds above 0.4 m/s. |
| Restore | Watch from the rendered camera after LateUpdate. The explorer and both balls stay framed. No changed live position or velocity, no leaked pause after finish, skip, reset or disable. Keep V and C when returning from T. |
| Objects | Reach, hold, throw and record all five real props. A lofted throw misses. Only start its replay on request. Refit a 4:3 camera aspect and restore the original framing. |
| Contact | For each slide direction, friction opposes slip for at least five of six free steps. Horizontal impulse agrees with momentum within 0.2 N·s. Residual friction <1 N at rest. Keep the head clear of the slope and restore perspective and aim beside the spruce. |
| Bridge | On straight approaches 1.20 m either side of centre, keep four wheel contacts past z = 25 m. Sag 4–14 cm. The loaded edge falls 1–5 cm below the opposite edge. Trigger 4–29 board sounds. After R both measurements return within 5 mm of zero. |

### Review notes

- The first cold start saw an incomplete partial test class. Fixed the missing declaration and restarted with a clean compile. Import warnings are separate from post-Play console counts.
- V30a showed the trunk obstruction, exposed root segments and stationary forces. A local spruce cut keeps the physical collider. Sampled ground height darkens the underground area.
- V30b missed the opening input while focus changed. The replay probe ran before the first rendered pose, reporting a false 10.6 m/s horizontal error. Scoped input routing and sampling after the camera's LateUpdate fixed both checks.
- V30c verified a complete paired replay. V30d exercised the five objects. V30e checked both friction signs and settled contact. Tiny arrows on the stone prompted a common scale chosen per throw. The grip hints now use the same Russian UI as the other controls.
- V30f ran the opening, jump, trip, recovery, paired experiment, replay and truck in 29.93 s. V30g included a lofted miss, camera aspect change, gamepad replay and disable in 15.93 s. V30h checked the opposite edge loads and counted ten timber hits per crossing in 18.19 s. Each recorded zero console errors and warnings after Play.
- Reviewing the 30 Hz Windows film revealed an intermediate frame with the head behind a hillside despite valid viewport coordinates. The camera now starts its arc around the chest and rises on the way to the shared pivot. The test probes actual screen rays to the head and saves intermediate frames in both directions. The truck camera also leaves physical input out of scripted drives. Normal play keeps mouse and controller orbit.

### December 30 results

The final Win64 build **Valley30B** used game revision `5b33887` in Unity 6000.7.0f1. The build reported 164,355,353 bytes, 45.01 seconds, zero errors and zero warnings. The last windowed Direct3D 11 editor check lasted 18.38 seconds and ended with zero console errors and warnings. The editor closed. Its shutdown log still reports JobTempAlloc allocations. As in the previous trial, Direct3D 12 on Windows reported an info queue query failure. The game runs showed no exceptions or shader errors.

| Win64 route | Observed result at 1600 × 900 on an RTX 3060 |
| --- | --- |
| V30BWin | 29.53 s. First kick, full colour, sprint, jump, trip and recovery. Resting support 58.86 N, airborne 0 N. Hand force 58.79 N upward. Both balls landed at 0.400 s. The centred crossing averaged 59.9 FPS over 295 frames with the capture limit set to 60. |
| Automatic replay | 29 physics samples, first impact at step 20. Quarter speed. 145 displayed frames, zero framing or freeze faults. The maximum measured change in horizontal velocity and height gap both rounded to 0.0000 in SI units before impact. Vertical velocity changed from −3.73 to +2.87 m/s across the bounce. Manual skip kept the force view. R restored live play and cleared the recording. |
| V30BProps | 16.07 s. Five real pickups, five recorded throws and five manual skips with zero restoration errors. The elevated throw landed in 0.680 s against 0.400 s for the drop. No automatic replay of that miss. T and D-pad down both worked. The test changed the camera aspect to 4:3 and back to 16:9, then disabled replay during playback. |
| V30BEdges | 18.32 s. 29 entry frames and 30 return frames near the spruce. No clipping, head occlusion by the slope or aim drift in the tested interval. The crate slowed both ways with −70.75 and +72.71 N of friction. At rest it read 0 N of friction and 117.72 N of support. |
| Loaded span | At ±1.20 m offset, four wheels stayed grounded for 100 fixed samples per traversal from z = −2 m to the far bank. Peak sag 12.10 cm, peak edge difference ±2.81 cm, ten timber cues per pass. Sag and roll returned to zero at the reported precision 0.62 s after R. |

[Windows captures in reading order](Progress/Valley30.jpg) show the opening, movement, forces, paired replay, miss, heavy throw, both friction directions and three approaches. All three recorded Players exited 0. A local 60-second edit uses only the game's own frames and audio. It joins short automated routes. Holding the previous frame fills occasional readback gaps during scene changes. These clips include setups that reposition the props and the truck.

**Uncapped sample.** V30BRate ran separately without video capture at 1920 × 1080, Direct3D 12, vsync off, Core i5-13500, RTX 3060. The Player exited 0 with zero errors or unfocused frames in 26.002 s of live controls. Excluding warmup, the end of the route and playback, 3,144 frames in 14.028 s averaged **224.13 FPS**. Median 3.277 ms, p95 9.718 ms, p99 24.590 ms. Ten frames exceeded 50 ms, with a 123.086 ms maximum. Two manual playbacks of the plank and barrel averaged **232.34 FPS** over 872 frames in 3.753 s. The harness found no pause faults, cropped replay subjects, changed live bodies or missed first-contact sounds in those two trials. The live item visibility probe counted 1,000 of 1,075 samples in view. Keep this as a short sample on a shared machine. Recheck the hitches and the 75 missed live samples.

**Limits.** Small near-zero components can disappear or land on the body. The plank can be nearly edge-on. The spruce test checks one position. The road test keeps the steering straight. The damped deck moves according to wheel load while the upper cables remain anchored. No long regression, fluid simulation, owner acceptance or learning outcome is claimed.

## Valley prototype

The December 29 trial uses Unity 6000.7.0f1 with a windowed editor. The owner asked for short desktop checks only. M05 remains the comparison build. The older long rounds below do not cover these trials.

| Area | Check |
| --- | --- |
| Opening | G at spawn triggers one grounded hit. The ball advances before the valley opens. Colour finishes within five seconds. R rearms the opening. |
| Study | V takes 0.52 s each way. The actual prop stays visible, the background loses its colour, and the returned lens is perspective. C changes diagram without changing the explorer. |
| Forces | A stationary ball has an upward support within 1 N of its weight. A freely flying ball has no surface or hand force. A carried ball shows the hand force. Use only actual interactions. |
| Pass | A 1,400 kg truck starts with four contacts, crosses z = 23.77 m on all four wheels and deflects a panel 4–14 cm. After R the midpoint returns within 5 mm of rest. |
| Route | F1, F2 and F3 switch cleanly. One Meadow controller, one camera on return, no console errors. |

Use a fresh output folder. From Meadow in Play Mode call `Meadow.Benchmark.ValleySmoke.Launch("D:/new-folder")`. In the Windows player use `-valleySmoke D:/another-new-folder`. The route adds a temporary keyboard and requests 60 FPS. It writes a log, images and an error count. Performance samples include capture overhead.

### December 29 results

| Run | Measured result |
| --- | --- |
| V29a, Editor | 21.69 s. Missed repeat input after reset. A reserved Direct3D shader token made the lines magenta. The explorer obscured the ball. The approach prompt blended into bright dirt, and the truck emitted snow on wood. |
| V29b, Editor | 23.43 s. Clean repeat after reserving a synthetic keyboard. Updated the shader and opening angle and hid the comparison flowers until the reveal. Support read 58.86 N at rest and 0 N in flight. |
| V29c, Editor | 22.46 s. Verified the paired throw with a temporary gamepad. Both marks registered at 0.400 s. Four wheels stayed grounded. Reviewed the frames and corrected the prompt backdrop. The truck now emits dust only on dirt. |
| Valley29, Windows | Input checks passed. The hidden window failed to capture images. Discarded that frame sample. Addressed Direct3D shader initialization warnings before rebuilding. |
| Valley29B, Windows | Game revision `14fc2b7`. 164,307,321 bytes. Build completed with zero errors and warnings. Visible Windows Player, 1600 × 900, Direct3D 12, RTX 3060. The 22.81 s route returned 0 and saved 11 frames. During 295 crossing frames the average was 59.9 FPS with a 60 FPS limit. This short sample includes capture overhead. |

The final editor check used Direct3D 11 and captured FirstKick from a 2542 × 1230 Game view. Its console reported zero errors and warnings after Play. Both processes exited. The editor shutdown log still reports JobTempAlloc allocations, also present in two earlier editor logs. The Player reported a Direct3D info queue query failure also present in M05. No exception or failed frame capture appeared in the final Player.

The final ball received 58.79 N of upward hand force while carried. Release restored free flight and retained the horizontal aim. Both balls landed on their marks after **0.400 s**. The truck reached z = 25.26 m with four contacts throughout the crossing. Peak midspan displacement was **12.11 cm** and the reset returned the deck within 5 mm of rest.

[Eight frames from the final Windows run](Progress/Valley29.jpg) show the opening, colour, support, movement, hand force, free flight, approach and crossing in reading order.

**Limits.** The side view projects live motion. Very small components are suppressed for clarity. The single-plane friction estimate can underreport simultaneous contacts. No fluid acts on these props. Main cables remain fixed. The scripted centred crossing does not certify off-centre stability. Long regressions, replay, human legibility and enjoyment remain open.

## Play M05

The M05 Windows build uses game revision `ab9b16e`. The owner requested integration at the end of the session on December 27. Modules 1–5 are playable together. The replay draft has only been compiled separately. The final art pass and a human ten-minute playtest are still open.

Use WASD to move, the mouse to look, Shift to run, Space to jump and Q to go limp. E picks up or drops a nearby object. Hold the left mouse button and release to throw. R resets the scene and Escape frees the pointer.

Try the striped ball at the start. Keep the initial aim and try a quick throw. Reset, take the ball again and hold for at least 0.72 s before releasing. Watch the two flower patches. Try an upward throw too.

- [M5C flight samples](Progress/M5C-flight.csv) record positions in metres, velocity in m/s and contact times in seconds. A negative contact time means the impact is still ahead. All five level pairs landed on the same physics step. The upward throw landed 0.70 s later than the drop.
- [M05 contact sounds](Progress/M05-contacts.csv) list first contact and the nearest cue in seconds. Recheck the corrected plank diagnostic in Play Mode. It passed in Windows. The emergency camera turn near granite still needs a comfort check.

## Method

- Measure elapsed time with a real clock. Each counted editor round runs scripted controls for at least 300 seconds in Play Mode. Inspect actual Game view frames. Keep failures, changes and verification separate.
- Recheck earlier actions in the same scene. Stop after six unsuccessful rounds, restore the last working step and simplify. Mark a shorter run as a probe.
- Run a Windows x64 Player after each module. Report resolution, GPU, average FPS, p95/p99 frame time and stalls over 50 ms after warm-up. Keep screenshot work outside the timed window.
- A repeatable action checks controls. Only human play can settle enjoyment, comedy, comfort or learning.

### Reproduce a round

Use the project root with a normal editor open on Meadow. Wait for compilation. The opt-in harness creates a virtual gamepad and calls the same controls as a player. It does not reposition the explorer directly. Use a fresh directory. The example runs the continuous route. Use 305 for a standard round and substitute the module and round numbers.

```powershell
unity command console status --result-only
unity command editor set_auto_tick --enabled true --result-only
unity command editor.playmode start --wait --result-only
unity command script eval 'return Meadow.Benchmark.MeadowRun.Launch("D:/MeadowChecks/new-run",1,5,605);' --result-only
```

Wait for `run.txt`. Inspect the Game view PNGs, `motion.csv` and results. Stop Play and check for errors, including on exit. Return auto-tick to its initial setting.

```powershell
unity command editor.playmode stop --wait --result-only
unity command console status --result-only
unity command editor set_auto_tick --enabled false --result-only
```

For the Windows release, start the executable normally for free play. The optional switches below opt into the scripted route, frame sampling and automatic exit.

```powershell
.\PhysicsMeadow.exe -screen-fullscreen 0 -screen-width 1920 -screen-height 1080 -meadowCheck D:/MeadowChecks/new-player 1 5 57
```

Active seconds accumulate real frame intervals capped at 100 ms. Wall time includes the full stalls. Windows FPS uses the total uncapped frame time between warm-up and cooldown. The CSV samples roughly every 100 ms and on transitions. Summary maxima also cover frames between samples. From 1D onward, inversion is checked on each fixed step. Contact sheets preserve capture order. In the continuous test, returning to the start uses steering. The ordinary test includes deliberate reset commands to compare identical starts.

## 0. Incoming project

- Fresh clone of `claude/project-thread-ljhhbj`. HEAD matched `refs/pull/32/head`. Initial Unity import took 800 s under background load. No compile or console errors. Import reported 53 old importer descriptors, 18 static-lifecycle analyzer warnings and one material name mismatch. No warning suppression.
- [Initial Game view](Progress/00-entry.jpg) captured from the screen target at 2542 × 1230. Frame count 480 → 497. Meadow active, ten bodies, standing torso up.y 0.9999. The old demo boots with a force chart, side-on camera and crate. No conclusion about movement from a still.
- Scripting references used locally include `projects-templates.md`, `common-workflows.md`, `integration-advanced.md`, `playmode-verification-loop.md`, Pipeline 1.2 `connectivity.md`, `editor-lifecycle-and-observability.md`, `scenes.md`, `runtime.md`, `wait.md`, `capture.md`, `scripts.md`, `build-and-compilation.md`, `runtime-setup.md` and Unity 6.7 `RagdollStability.html`.

**Windows baseline** [M00](Progress/00-player.jpg), incoming gameplay with opt-in measurement only (`1671976`). Windowed release, i5-13500, RTX 3060, D3D12, 1920 × 1080, v-sync off. 14,868 frames in 45.002 s after 10 s warm-up. Mean 330.38 FPS, median 2.84 ms, p95 4.29, p99 6.58, max 41.12, twelve frames over budget, none over 50 ms. The explorer and crate moved in this foreground run. No scripted input claim for M00. Build and visible Player errors 0. Discarded a hidden-window run because both screen captures failed. Replaced two deprecated lookup calls in the test harness.

**Idle control** A 33.025 s neutral-pad probe in Play Mode gave 1,798 frames, no movement requests, no falls, 0.38° maximum torso tilt and no loss of framing. Feet stayed at (−1.352, 0.020, 0.200) m. The movement seen in an earlier unscripted window did not reproduce in this control. The active model was upright with 10 rigid bodies. This does not establish stability during turns.

## 1. Movement and camera

Pass conditions set before tuning

1. On open level ground, nimble walk reaches 2.8–4.0 m/s and sprint reaches at least 5.5 m/s. A released sprint brakes below 0.4 m/s within 0.75 s.
2. At least 10 level jumps per round. Each lifts the feet 0.65–1.15 m, returns to support within 1.35 s and causes no knockdown.
3. At least 10 deliberate falls per round. Each recovers under its own power within 3.5 s. No inversion lasting over 1.5 s, no unexplained flips and no reset used to pass recovery.
4. At least one 360° orbit and both movement profiles. Keep the head and torso inside the Game view while moving, including reversals, flops and slope contacts. No scenery may hide the torso for over 0.20 s.
5. No console errors, broken joints, nonfinite poses or unrequested respawns on the test route. Check one continuous 10-minute run for unintended flips.


**Excluded probe** M1R1 stopped advancing at 65.329 s on D3D12. The timing and graphics backend alone do not establish why it hung. The neutral probe also produced an Input System assertion on exit because the harness replaced its settings object. Preserve that object and restore the two focus flags. Reopened the same clone in a windowed D3D11 editor with four job workers. Confirmed zero console errors before and after Play.

**[1A](Progress/M1A.jpg) · e58b87d · failed** 305.001 active seconds, 321.603 wall, 81,700 frames. Walk/sprint 3.40/6.96 m/s, residual 0. 13/13 jumps (0.817–0.819 m), 13/13 recoveries (≤1.835 s), inverted ≤0.065 s. 0 invalid poses, unexplained resets or console errors. Counts include unfocused Game view frames with active virtual pad input. This machine had long stalls. Editor FPS here cannot predict Player performance.

Five worst findings and changes for B

1. The orbit cuts into the explorer on the bank (12–13, 22). Lift the camera before shortening the boom. Limit grazing angles.
2. Spruce entirely hides the body (18, 24, 28). Include its collider. Test sight lines in both directions. Peak obstruction 0.679 s.
3. A foot-based pivot misses the chest during flops. 222 frames lose a body marker. Track head and torso with a bounded vertical lag.
4. Reversals wrench the neck sideways (5, 8). Separate tilt gain from turning error and support the head with a firmer drive.
5. The boots read as a single rigid block at speed (3–4). Lengthen the step cycle and leave some flex in the knees. Physical joints still determine contact.

**[1B](Progress/M1B.jpg) · 74a7167 · failed** 305.001 active seconds, 457.207 wall, 15,122 frames. Outside 0, longest obstruction 0.021 s, inverted 0. All 13 jumps and recoveries passed. No console errors. During CPU contention p95 rose to 144 ms. At 276.61 active seconds the simulation clock already read 386.78. Two discontinuities, braking residual up to 0.636 m/s and a peak of 8.185 m/s cannot pass as controlled level-ground measurements.

Five worst findings and changes for C

1. Held direction persisted far beyond the intended distance during stalls. Limit Meadow catch-up to 100 ms and restore the prior limit on exit.
2. On the back slope the character reached z ≈ −10 m on a short reversal. Brake normal to the finite shoreline and ridge, leaving lateral motion free.
3. A held camera stick overshot the requested orbit during long frames. Bound its update interval too.
4. The camera jumps to a near-vertical view by the tree (10–11). Move toward clearance, bisect the unsafe part and prefer the current side.
5. Two falls barely tipped the chest (28–29°, 6–7). A deliberate trip now imparts angular velocity and alternates shoulders. Ignore duplicate impacts during recovery, limit extra sliding time and try to free trapped legs sooner.

**Counting correction for 1B.** The original counter ignored frames over 0.2 s. Reviewing adjacent positions in the CSV found six returns to spawn of 13.2–16.7 m within laps, including the two already reported. The revised detector includes slow frames. The continuous test below uses only one initial reset and records inverted time on every fixed step.

**[1C](Progress/M1C.jpg) · 400f608 · diagnostic** 305.048 active seconds, 525.868 wall, 28,568 frames. The same editor session resumed after a 213.918 s stall. Imported script search entries appeared in the log at recovery. Causality is unknown. No exit errors. Walk/sprint 3.40/6.96 m/s, residual 0. 13/13 jumps (0.817–0.818 m), 13/13 recoveries (≤1.918 s), inverted ≤0.162 s. No out-of-frame or obstructed torso samples, broken joints or mid-lap resets. Exclude the stalled run from the final stability decision.

Five worst findings and changes for D

1. Face-down flops hide the whole explorer behind the helmet (6–7, 14). Tip farther onto one shoulder, relax passive drives and lift the flop framing.
2. The downhill boot hangs in the air (12). Lower the ride height by 18 mm on flat ground and up to another 42 mm on slopes.
3. At full speed both hands disappear behind the coat (4). Slow the fastest step cadence and give the arms a little more clearance.
4. The orbit looks almost straight down by the tree (17–18, 20). Lower the manual pitch limit and prevent automatic yaw steering a held strafe.
5. The finite back edge seen in the interrupted probe could still show behind the explorer. Extend the grass mesh from the authored dry edges. Drive toward both the lake and rear bank and return under stick input.

**[1D](Progress/M1D.jpg) · cdb8a98 · failed** Continuous 605.005 s, 613.411 wall, 103,945 frames, 30,259 physics steps. The only reset was at the start. Walk/sprint 3.40/7.007 m/s, residual 0.006. 26/26 jumps (0.818–0.819 m), 25/25 recoveries (≤1.894 s). Zero extra falls, uncommanded inversions, discontinuities, console errors or lost markers. Longest inversion during a deliberate trip 0.220 s. The camera failed the 0.20 s occlusion budget at 0.223 s.

Five worst findings and changes for E

1. A spruce blocks the torso at (8.2, 1.2, 3.9) during a downhill return. Search below the lower branches as well as above.
2. The view changes pitch by 46° in 0.10 s by the granite. Check up to 0.58 m ahead of the moving explorer and limit corrective turn rates while clearance allows.
3. The camera approaches to roughly 1.6 m on one hillside. Reject short boom candidates and search multiple elevations on either side.
4. The relaxed distance could sit behind geometry even with a clear endpoint. Recheck the final line of sight before placing the camera.
5. The transient anchor gap reaches 0.192 m at a snag. Project separated anchors earlier and measure the physical gap separately from interpolation.

**[1E](Progress/M1E.jpg) · c7a4ef0 · movement checks passed** 605.000 active seconds, 607.419 wall, 112,513 frames, 30,254 physics steps. 26/26 jumps (0.816–0.819 m), 25/25 recoveries (≤1.888 s), walk/sprint 3.40/6.983 m/s and brake residual 0.006 m/s. Inversion ≤0.100 s while deliberately down. No uncommanded falls, inversions, resets, lost frames, obstructions or console errors. The first reset establishes the start point. Measured peak physical anchor separation 0.162 m on the left thigh, visual sample 0.152 m. Neither persisted. This is the fallback revision.

Five remaining faults, in priority order, for F

1. The camera turned 145.4° within a frame under 50 ms beside the tree at 495.69 s. Strongly prefer a short correction on the current side.
2. Low branches act like a concrete roof (10–12). Preserve rigid bark and separate the flexible crown using the authored mesh colours. All 120 trees have 84 bark vertices each.
3. The player remains technically visible at 15.27 s but the nearest crown consumes the view. Fade intervening needles around the line of sight. Keep hard geometry in the occlusion check. Judge actual foliage coverage from images.
4. The pitch changes by 58.8° in 0.1 s at 17.118 s. Prefer nearby corrections before trying a distant angle. Add five targeted shots of the transition.
5. Uncapped editor rendering competes with other local projects. Request 60 FPS during scripted editor tests only. Restore on exit and leave the Windows performance measurement uncapped.

**[1F](Progress/M1F.jpg) · 277e0b7** 605.034 active seconds, 610.952 wall, 30,363 frames, 30,257 physics steps. All 26 jumps and 25 deliberate falls passed. Longest recovery 1.944 s, longest physical inversion 0.180 s. Zero uncommanded inversions, resets after the initial placement, offscreen markers or obstructed frames. Foliage coverage was also reviewed in actual frames. Peak fixed-step gap 0.163 m on the right forearm. Editor errors 0.

Five remaining findings

1. On lap 1 an additional input source requested full sideways motion during the scripted release. Reject its brake sample. The other 25 neutral windows stopped at 0–0.034 m/s. Reserve a dedicated pad before the next test.
2. Raw sprint peak 7.271 m/s includes downhill motion. On neutral-start laps sampled walk/sprint peaks were 3.384–3.400 and 6.843–7.224 m/s. Keep the control state alongside velocity for comparisons.
3. The explorer stayed visible beside the wood and granite, including frames 11–16 and 24. An emergency orbit correction still reached 138.4° at 518.84 s. Keep this camera comfort issue open for art polish.
4. Needle transparency shows a dotted edge near the player in frame 24. Review in motion when refining materials.
5. A snag on a rock briefly extends an arm. The body recovers and the visible mesh stays connected. Keep this contact in subsequent loaded routes.

**Control and Windows.** Unity Pipeline reported a main-thread error while checking an already completed compile. Reopened the GUI editor cleanly. The 80 s isolated-pad control after b93ad69 had 0 unsolicited movements in 4,691 events, 0.006 m/s brake residual and zero errors. Ended partway through the fourth trip. [M01 Windows](Progress/M01.jpg) release at a2d8a7f built in 52.0 s, zero build warnings or errors. 1920 × 1080, D3D12, RTX 3060, uncapped. 19,763 frames over 45.001 s after warm-up. **439.17 FPS**, p95 4.03 ms, p99 5.76 ms, max 23.88 ms, no stalls over 50 ms. Three jumps and three falls passed, no clipping, inversion or runtime error. Sampled braking residual 0.007 m/s. Independent human play pending.

## 2. Grab, carry and throw

Pass conditions set before implementing hands

1. Collect the ground ball at least ten times through ordinary controls. Reach starts immediately. Settle in ≤0.75 s. Each closed hand stays within 0.14 m of its contact patch at the 95th percentile while carrying on level ground.
2. A loaded sprint is ≥5% slower than running free. Keep facing the ball within 20° while backing away. No surprise release through a turn or jump.
3. Repeated level releases from rest hit the requested heading within 2°. Speed spread at full charge ≤5%. A full wind-up adds ≥25% over a tap. A moving release adds the carrier velocity once, within 0.3 m/s.
4. Drop, fall and reset release both grips. Restore passive contacts after separation. No self-hit during the launch grace period, detached limb, hidden player over 0.20 s or console error.
5. Re-run unloaded movement, jumps, trips, recovery and orbit in Meadow. No uncommanded reset or sustained inversion. Test in both editor and Windows.

**[M2A](Progress/M2A.jpg) · e3c48bd · 305.00 s**. 26/26 pickups, ≤0.235 s. 16 releases. Seven full throws at 10.600 m/s, tap ≤5.589, moving carrier error 0.000 m/s, aim error <0.001°. Loaded peak 6.279 vs free 6.960 m/s including descent. Backing error 3.77°. No early drop, limp hold, camera obstruction, inversion or console error. 13/13 jumps and recoveries.

1. The backpack swallowed the entire ball in frames 11–13. Offset the boom over the shoulder and count visible centers.
2. Low carry lost palm contact. Both hands together missed by 0.152 m at p95. Raise the ball toward the elbow line.
3. Full effort looked like idle. Lift the ball and rock the torso back under load.
4. The arms snapped down. Extend through release and hold the shot through the first bounce.
5. The controls nearly vanished against grass. Enlarge and shade them, and compare speeds on level ground separately.

**[M2B](Progress/M2B.jpg) · 47fc7e6 · 305.00 s**. Frames 13–16 now show wind-up, flight and bounce. The ball center was visible in 2,349 of 2,876 sampled carry frames. 25 pickups completed. The 26th input came at 304.98 s, just before the clock expired. 16 throws, unchanged launch accuracy. Backing 3.66°, 13 clean jumps and falls, no unrequested drops, camera loss or errors. The CLI lost authentication during hot reload. Verified the new domain and clean console before starting Play.

1. Palm p95 still 0.156 m. In sprint starts the gap peaked at 0.25 m. Add a damped wrist correction and reduce the loaded torso lean.
2. A chest-distance shortcut could grab before contact. Require the nearest glove center within 96 mm of the physical surface.
3. The new angle separated aim from the view center. Add a small bearing dot during the wind-up and test immediate turns.
4. Pressing throw during pickup was lost, and recapturing the mouse could throw. Buffer early input and consume the click after Escape.
5. A zero-length free sprint sample and a 0/0 collision count could hide failures. Sprint on flat ground as well as the slope, check child colliders and end on a full lap.

**[M2C](Progress/M2C.jpg) · a7fa938 · 312.02 s**. 26/26, reach ≤0.287 s, glove gap at closure ≤0.068 m. Carry p95 fell to 0.106 m. Level sprint 5.737 vs 6.398 m/s, 10.3% slower. Backing 2.22°. 20 accurate throws, tap ≤5.588, full and buffered turn 10.600 m/s, carrier error <0.001 m/s, 0/76 collision faults. 13 clean jumps and falls. No camera loss, unintended inversion, early drop or error. Editor stalled once for 1.09 s under shared load. Counted only 0.1 s for that frame. The shell disconnected during Play. Recovered the finished report, Game view and clean console from the same editor.

1. Sprint starts still stretched the grip to 0.158 m in the trace. Let a light load follow the first stride.
2. Center visibility 1,786/1,988. Move the camera a few degrees farther around the arm.
3. The throw prompt never changed with effort. Differentiate a full wind-up and a tap.
4. Gamepad movement still showed a keyboard prompt on approach. Track the device before the first grab and show how to resume after Escape.
5. The walk statistic included the new sprint. Exclude sprint laps. Check restored contacts and pick up the same dropped ball again before resetting.

**[M2D](Progress/M2D.jpg) · c46b425 · 312.02 s**. 30/30 pickups, ≤0.321 s, including four unassisted second grabs. Palm p95 0.082 m, backing 2.64°, 5.759 vs 6.398 m/s level, six full releases at 10.600, tap ≤6.233, aim and carrier errors <0.001. Recovered 13/13 with no camera loss, early release or console error.

1. One of 54 launch masks was clear at a render sample. A frame can contain several fixed steps. Move verification to every physics tick before simulation, then repeat.
2. The final held prop reached the end of the run. The other 29 releases restored contact, including reset and trip. Retest the last pattern before exit.
3. A slow frame stretched a tap, increasing speed to 6.23 m/s. The full wind-up still beat the tap by 70%. Recheck on Windows.
4. The moving grip had been the least stable. The first stride now peaked near 0.11 m in the opening trace. Keep the rapid turn and sprint in the regression.
5. The ball still overlaps the helmet when the explorer pitches on a slope. Center visibility rose to 1,702/1,760 frames. Review longer shapes under the same camera in module 3.

Shared CPU load slowed the editor to 33.31 FPS with a 1.09 s worst frame. The real-time run took 333.76 s. Report standalone performance separately.

**[M2E partial](Progress/M2E.jpg) · 5d18287 · excluded**. The shader worker timed out during Play on the shared host. Last saved report at 70.192 s, 2,678 frames. The GUI stopped responding, then exited. Verified the scene source was unchanged and saved a copy of the temporary backup. No completed fixed-step report or build. Repeat this fifth round from a fresh GUI editor.

**[M2E2](Progress/M2E2.jpg) · adc6820 · 312.01 s**. Reopened the saved Meadow with a clean console. 30/30 pickups including four second grabs, ≤0.269 s. Palm p95 0.081 m, nearest glove at capture ≤0.079 m. 5.759 vs 6.398 m/s on level ground, 10.0% slower. Backing 2.55°. Six full throws 10.600 m/s, tap ≤5.589, three running releases with carrier error <0.001 m/s and heading error <0.001°. 19 throws, no early release, 13 clean jumps and recoveries. No camera loss, uncommanded inversion or console error.

1. The apparent launch fault from M2D did not recur. All 114 protected physics ticks kept every contact suppressed. All 26 completed restoration checks passed.
2. Re-grabbing after the bounce could strand the ball. Four real second pickups succeeded.
3. A release in a fast turn could miss the bearing. The buffered turn retained 10.600 m/s with no measurable heading loss.
4. Landing used to leave a 0.30 m hand gap. The new wrist and first-stride corrections passed. Keep stress cases when changing mass.
5. The helmet still briefly hides the ball center. Visible in 2,599/2,661 settled frames (97.7%). Retain the manual camera and audit long shapes separately.

The editor gate passed. Human comfort and fun remain open.

**[M02 Windows](Progress/M02.jpg) · 20fbf12**. Win64 release build 26.97 s, zero build warnings and errors. RTX 3060, DX12, 1920 × 1080, uncapped. **535.95 FPS** over 24,117 frames in 44.999 s, p95 2.71 ms, p99 3.31 ms, max 18.39 ms. Zero 50 ms stalls. 4/4 grips with p95 0.093 m, one running release, one tap, two full at 10.600 m/s, all 24 protected steps and four contact restorations passed. Three jumps and recoveries. No camera loss, inversion or error. Exited 0. Requested a human playtest. This build has the ball only and is silent.

## 3. Five props

Pass conditions set before introducing the new props

1. Locate and grip each of the five imported shapes with the normal controls at least three times in a full editor round. Require ≥90% intended pickups, no wrong object. Keep all five within reach again after reset.
2. With the same full charge on level aim, launch speed relative to the carrier decreases strictly with mass (6, 9, 12, 35, 80 kg). The stone travels at less than 40% of ball speed. Carry the plank through a turn without a forced release.
3. Each material has a distinct friction and bounce. The ball rebounds at least 0.10 m on grass after a clean release, the crate and stone stay below half its rebound speed on their base. Check visible mesh contact, and ensure the plank and barrel settle without runaway spin.
4. Repeat the movement course and hand checks. No sustained inversion, missing hero, accidental early drop, release contact fault or error. Windows at ≥60 FPS.

**[M3A](Progress/M3A.jpg) · 3c00fa8 · 312.00 s**. 4/4 for each prop except the plank. 22/26 overall including six ball regressions. Full speeds 10.60, 7.50, 4.39 and 2.91 m/s for ball, crate, barrel and stone. No wrong grip, early drop, release fault, player obstruction or console error. 13 clean jumps and recoveries.

1. Four plank attempts failed. The gloves hovered by the knees. Bend lower and apply the wrist drive on the way down.
2. The boots stepped onto the board. Walk to the near edge and grip there.
3. From behind it was hard to see what missed. Raise the boom during a low reach and log palm distances on approach.
4. The crate hid a glove at its corner and the weight looked too easy. Move the hands to the near face and brace around the metal band.
5. First impact alone could miss long spins. Measure residual motion 1.89 s after setting down and separate those trials from thrown impacts.

**[M3B](Progress/M3B.jpg) · 5608160 · 312.01 s**. 26/26 grips. Each prop 4/4 and no wrong choice. The plank completed 79° of turn with nearly 1 m of travel. Palm p95 0.096 m. Full launch speeds 10.602, 8.657, 7.498, 4.393, 2.910 m/s in ascending mass order. 13 clean jumps and falls. All 114 protected ticks and 26 contact restorations passed. No camera loss, early drop or console error.

1. The long board shivered on the grass. At 239.66 s it still alternated horizontal direction with vertical velocity near −0.19 m/s, 1.23 rad/s at the check. Switch from speculative contacts to box sweeps, fit the raised edges, and increase velocity iterations.
2. Slowest reach took 1.284 s. Deepen the low bend and help the glove through the final centimeters.
3. The counterweight hid behind the torso. Pull the heavy load clear and use a wider camera angle.
4. The highest rebound mixed boulder strikes and gentle drops. Track the first set-down separately.
5. The early shots missed the settling period. Capture each dropped prop again 1.7 s after release.

**[M3C](Progress/M3C.jpg) · f4137f6 · 312.01 s**. 26/26 grips. Longest reach 0.450 s, palm p95 0.086 m. Four pickups of every shape. No unwanted release, contact fault (108 checks), inversion, camera loss or console error. 13 clean jumps and recoveries. The editor saved a 2542 × 1230 Game view and the final 1271 × 615 capture.

1. The plank still rocked at 0.876 rad/s after being put down. At 71.30–71.96 s the center hovered at 0.054 m while velocity reversed across the grain. Let PhysX sleep the board below 0.032 J/kg, keeping all other thresholds unchanged.
2. A low center speed alone could conceal rocking. Add a separate sleeping-body count beside the linear and angular checks.
3. The stone was clear when aimed but the coat covered its center for up to 0.666 s in turns. Increase the heavy-load offset.
4. The crate and barrel centers were visible on every scored frame. The near glove still crossed their silhouettes at 62.56 and 86.55 s. Try small independent offsets for those shapes.
5. The first barrel contact still had downward velocity. Report zero upward rebound for downward motion. The ball rose 0.252 m after a drop, the crate and stone 0 m.

**[M3D](Progress/M3D.jpg) · 7dff793 · 312.01 s**. 80 Game view captures. 26/26 hands and all five pickups 4/4. No wrong choice or forced release. Full throws from light to heavy at 10.602, 8.657, 7.498, 4.393 and 2.910 m/s. The stone reached 27.4% of ball speed. The board crossed 1.011 m through a 79° turn. Palm p95 0.087 m. 13 jumps, 13 clean recoveries, 108 protected ticks and 26 restored contacts. Zero camera loss, inversion or errors.

1. Residual drift was the blocker. The plank slept with zero spin by the 1.89 s check, along with the barrel, crate and stone. Position and velocity stayed constant until reset.
2. Check the board still moves freely after the threshold change. All four picks took ≤0.44 s in simulation. A hard collision still spins the timber briefly, peaking at 20.66 rad/s. Keep watching corner strikes.
3. The coat now covers the stone center for at most 0.233 s during a turn, down from 0.666. Handle and load remain readable at full aim. Keep the camera under manual control.
4. The crate and barrel each stayed visible in every settled frame. Only the ball bounced high on a set-down (0.252 m, +2.322 m/s). Crate +0.200 m/s and stone +0.000 m/s.
5. The grass and overlay still compete with the gloves in bright areas, especially at the trunk shadows. Address ground values and type contrast in the look pass. The controls pass this route.

**[M03 Windows](Progress/M03.jpg) · 8203f0c**. Win64 release built in 70.57 s. No errors, one future compatibility warning about convex pre-baking for the two imported hulls. Both worked in this build. Player exited 0. RTX 3060, DX12, 1920 × 1080 uncapped, **346.96 FPS** over 23,941 frames in 69.002 s. Median 2.569 ms, p95 5.462, p99 8.248, max 65.569. One frame above 50 ms. Shared CPU samples of 76–100% during play make this a loaded run. All five objects thrown, six grips and restorations, zero wrong props, four jumps and recoveries, no lost camera or launch error.

The postprocessor now enables collision baking on the collider mesh only. A clean reimport and direct queries of the two prefabs reported convex and pre-bake true for both Barrel and StoneWeight. Check the warning count again on the next build.

## 4. Sound

Pass conditions set before adding sound to Meadow

1. Trigger steps from alternating gait phases on support. Require ≥60 steps in a full Editor round and zero in flight or while limp. Wind remains audible during stillness.
2. Each confirmed grip and release gets exactly one matching grab or throw cue. Hear a separate character effort on at least ten jumps, falls or heavy lifts per round.
3. All five props produce distinct impacts. Check the gain against measured contact impulse, require a stronger impact to be louder, and suppress repeated resting contacts.
4. Check the actual stereo listener output. No clipping, nonfinite samples, duplicate listeners or silent test. Listen to a captured pass. Keep earlier movement, throw and prop checks clean. Windows ≥60 FPS.

The mix uses the project's procedural sound approach. Live air pressure and body velocity drive the character's nonverbal response. There is no actor recording. Four grass steps come from the owner's Kvartal 01 checkout at `b456f2d`, `audio/sfx/step_grass0..3.wav`. Its `credits/sound.md` identifies these as original synthesis from `tools/sound/steps.py` under [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/). Keep the source samples separate from any commercial asset packs.

**[M4A](Progress/M4A.jpg) · 921346f · 312.02 s**. Listened to the opening lap from the stereo listener at 48 kHz. Peak 0.3097, RMS 0.01574. No clipping or invalid samples. 338 supported steps, 35 audible pressure responses, 26/26 grab cues and 20/20 throw cues. The editor was unfocused for 16,378 frames. All 18,347 input events still drove the controls. Clean 13 jumps and recoveries, 26/26 pickups, all 120 protected steps and no console errors.

1. The stone lost most of its impacts. Two cues over four trials. The 62.67 s throw had a visible stop around 62.98 s and no matching cue. Check sustained contact for hulls and use normal momentum change when the impulse is missing.
2. Pickup and throw sounded like two hard slaps. Soften the leather, stretch the rush and reduce the levels.
3. The grass step had a rigid, papery rhythm. Add boot roll, alternate weight and vary pitch and level slightly.
4. The jump and the fall sounded alike. Raise the strain on a tumble and add a muted landing only on support.
5. Wind filled the middle with constant hiss. Lower its level and vary the direction. Start matching first ground contacts to the event log and listen through the heavy throw.

**[M4B](Progress/M4B.jpg) · 1c65ae7 · 312.02 s**. Listened through boot, glove, barrel and stone contacts. All 20 first landings had a cue within 0.15 s. 349 supported steps, 36/36 effort responses, 26/26 pickups, 19/19 throws. One stereo listener, 48 kHz, peak 0.3958, RMS 0.01819. No clipped or invalid samples. 13 jumps and recoveries, 114 protected checks. No inversion, camera loss or error.

1. Walk and sprint both topped out at 4.96 steps/s. The straightaway sounded mechanical. Scale the walking limit with ground speed and keep the sprint limit.
2. The new low boot layer overpowered the grass. Soften the heel and let the toe roll longer.
3. A full throw still snapped like a board. Replace the sharp transient with a moving air band and log the actual material on release.
4. The barrel turned a single roll into six knocks in 1.63 s. Reduce closely spaced weak contacts at the hoop and retain strong secondary impacts.
5. The first response when falling was still similar to a jump. Give the fall a brief falling pitch. Verify all five materials again after adjustment.

**[M4C](Progress/M4C.jpg) · ce14941 · 312.01 s**. Stereo peak 0.4388, RMS 0.01673, no clipping or invalid samples. One listener. 274 supported steps, 36/36 responses, 26/26 grabs, 18/18 throws. All 20 first ground contacts had a sound within 0.15 s. Impact count by material 37/12/11/13/4, impulse 2.53–111.29 N s, gain 0.139–0.575. No gain mismatch. 13 clean jumps and falls, no lost camera, early release, contact fault or console error. Hand p95 0.078 m.

1. Walk sounded rushed. The opening walk now has intervals of 0.266–0.267 s, sprint at 0.199–0.200 s. Confirmed both by ear and in the event log.
2. Footfall weight dominated the wind. The shorter step count and lower heel level leave room for the landing without a discontinuity.
3. The throw now sounds like moving air. First stone hit at 38.99 s, 102.69 N s, pre-distance gain 0.555. Hits in every material class.
4. A barrel still produces distinct secondary knocks. The first roll fell to three contacts after release. No retrigger from the sleeping plank.
5. The fall squeaks higher than the jump. The character sounds synthetic. They respond to movement without prerecorded samples. Listen again in the Windows capture.

Windows measurement deferred while the owner was playing another game. Play Mode stopped and the editor returned to idle.

**[M04 Windows](Progress/M04.jpg) · c12661b**. Win64 release. No build warnings or errors. RTX 3060, D3D12, 1920×1080, VSync off. 19,981 frames in 69.002 s at 289.57 FPS. Median 3.07 ms, p95 6.41, p99 11.01, max 49.95. No stalls above 50 ms. All six first landings sounded, 75 supported steps, 10/10 efforts, 6/6 grabs and 5/5 throws. One stereo listener, peak 0.3852, RMS 0.01701, no clipping or invalid samples. Four jumps, four recoveries, zero offscreen or occluded frames. All 30 protected launch steps passed. Exit 0.

## 5. A throw and a drop

Pass conditions set before the paired release

1. A player at the starting flowers can pick up the striped ball and throw normally. A second striped ball must visibly lift beside it, then drop on the very same physics step. No lesson text, extra action or automatic aiming.
2. Use equal radii, gravity and release heights (within 0.005 m). For a stationary level throw start both with zero vertical velocity, keep the dropped ball within 0.01 m horizontally and the thrown ball's planar velocity within 0.01 m/s of its release vector until first contact.
3. Exercise at least four level throws, including a tap and a full charge. Each pair must touch down on the same step or within 0.0201 s. Never move a ball in flight. Require a genuine two-target hit and genuine misses, with one response per success and no reward on a miss or bounce.
4. Keep both balls in frame through the opening pair and keep the explorer visible. Retest the five props, gait, falls, grabs, audio and console. Check Windows at ≥60 FPS. Human recognition and unprompted retries remain open.

The hand and the flower release identical free rigidbodies before the same PhysX step. The landing check reads each first supporting contact on the pasture. It neither moves the balls nor times the impacts. The test saves positions, velocities and contact times in `flight.csv`. It also repeats the heavier recovery with a full orbit.

**[M5A](Progress/M5A.jpg) · 8185e09 · 312.00 s**. Three full throws at 10.60 m/s, two taps at 5.54–5.59. Full pairs hit together at 0.40 s. Short pairs hit together at 0.34 s and missed the far patch. The loft took 1.22 s versus 0.40, no reward. No measured planar drift or drop drift. 26/26 grips, 20/20 first impact sounds. No camera loss, control mismatch, uncommanded inversion or console error.

1. Ball outlines overlap in 34 of 91 frames. An independent view of the tap looked like a collision. Move the drop behind the boots.
2. Perspective makes the near ball look much bigger, as if the two have different masses. Swing further to the side and check the complete silhouettes.
3. The high view makes equal release heights hard to compare. Lower the pitch, adapt distance to aspect ratio and soften the transition when moving away.
4. The leaf cup resembles a green cone. The petal response nearly disappears against the grass. Vary the stems and spread the petals.
5. Identical impact samples mask one another. Raise the dropped ball's pitch while keeping its actual time and impulse.

**[M5B](Progress/M5B.jpg) · 4b274cb · 312.02 s**. All five level pairs hit on the same step with no measurable drift. Three matches, two short misses. The rising shot took 1.08 s versus 0.40 and missed. No ball cropped, blocked at its centre or overlapping in 83 flight frames. 26/26 pickups, 20/20 first impact sounds, no camera loss, uncommanded inversions or errors. The longest deliberate inversion was 0.62 s.

1. The barrel dominates the foreground. An independent look took it for the goal. Move it clear.
2. The crate appears to attach to the throwing hand. Shift its starting position behind the explorer.
3. The board appears to support the dropped ball. Move it off that line, then repeat all pickups.
4. The left ball still looks bigger. Align the two centres in depth and bring the view closer to perpendicular. Measure apparent size and height at release.
5. The flower folds instantly and the second ball vanishes. Fold the leaves over several frames and draw the spent ball down into its cup after settling.

**[M5C](Progress/M5C.jpg) · a88c27e · 312.01 s**. Five level pairs landed on matching steps, no measured flight drift or false successes. Three full hits, two simultaneous short misses. Loft 1.10 s versus 0.40. No overlap, blocked centre or clipping across 89 level-flight frames. 26/26 pickups, loaded sprint 5.75 versus 6.41 m/s, palm p95 0.082 m. Thirteen jumps and recoveries, no lost camera or console error. The editor lost focus for 4,753 frames, with the virtual gamepad still driving.

1. The barrel previously seemed like the target. It now clears both landings. Picked up 4/4, slept after release.
2. The crate now clears the hands. Four grips, peak turn 79.69°.
3. The board remains visible behind the flower at some angles. Its silhouette stays clear of both ball centres. Four grips, 80.05° turn, board asleep after drop.
4. The centres now line up visually. Discard the two zero size and offset fields in this round. The report printed them without taking samples. Added sampling and an explicit count in `ab9b16e`.
5. One of 20 first-contact sound checks failed. The log shows plank cues at 15.008 and 15.175 s, followed by a silent flag at 15.275. A second knock could replace the first timestamp during a long frame. Keep the failed flag, save eight times per material and compare with the nearest. Recheck in Windows and in the next editor round.

**[M05 Windows](Progress/M05.jpg) · ab9b16e**. Zero warnings or errors in the build. RTX 3060, D3D12, 1920×1080, VSync off. 21,576 frames over 69.00 s, 312.70 FPS. Median 2.86 ms, p95 5.78, p99 10.40, max 40.37, no stalls above 50 ms. Both first contacts at 0.400 s, one match, no drift, overlap or clipping in 100 frames. Maximum depth ratio error 2.6% and vertical separation 1.2% of frame height in 15 release samples. All six sounds within 0.04 s of first contact, plank offset zero. Exit 0.

A separate M04 recording captured 540/540 frames at 1600×900 and 30 fps with 48 kHz stereo. The readback requires a vertical flip. Capture was off during the measured Player samples. The 6000.7 diagnostic on editor shutdown traced a remaining JobTempAlloc to native shader variant compilation. No such warning appeared during play.

## 6. Last throw

These were the original targets. Replay is absent from M05. See [Valley30](#valley30) for the short checks on the integrated version.

1. Record real position, orientation and linear velocity every 0.020 s through release, first impact and a short rebound. Include the dropped partner whenever the flower released it. Test the ball, crate, board, barrel and stone. A new throw replaces the previous recording.
2. Play the first success once automatically. Also replay the last throw on demand, including a miss. Use quarter speed. Skip, finish or disable without changing the saved velocities, moving any live body or losing the controls. Require a complete play and an early exit in each full round.
3. Draw a fading trail of only the path already travelled. Draw separate thin horizontal and vertical velocity arrows with no numbers. During a level flight the horizontal vector changes by less than 0.01 m/s before impact. The downward component must grow and change sign on the first substantial bounce. Check both ball centres and the explorer in the automatic view.
4. Repeat the paired experiment, five pickups, sprint, jumps, falls and sound checks. Read first-contact timing from `contacts.csv`. No Play Mode or Player errors, no leaked pause, Windows ≥60 FPS. A human still needs to describe the replay without prompting.
