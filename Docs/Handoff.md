# Continue from Meadow

**Before asking the owner**, check the latest [decision history](DecisionHistory.md), [references](References.md) and [design](Design.md). Human: Fall Flat is the handling reference. The owner requested retirement of the three level experiments. Any older instructions to play or extend them are historical. Check [level changes](https://github.com/rullina/physgame/pull/16) and [the reported flipping issue](https://github.com/rullina/physgame/pull/17) against your branch.

**Resume from the [game brief](Design.md) and [interview index](Recovery.md).** First distinguish the assigned task from a design question. For design work, carry forward the agreed audience, motivation, controls, reward rules and replay. Check the latest story discussion. Resolve only the next unsettled choice in chat. For implementation work, verify the active revision and reproduce the relevant behavior. A requested removal or reported fix can precede its merge.

**Current checkpoint.** The owner accepted the Unity scene for demo quality. The title remains open. Use `physgame` for the repository and keep the Unity product identifier `PhysicsMeadow` until a rename is approved.

**Verified before migration.** Unity 6000.7.0f1 on Windows rendered the [three camera views](../Frames), reopened the saved scene with its meshes and material, and entered Play Mode with Meadow and Main Camera active. The owner viewed the scene. These are static frames rendered at 5120 × 2880 and downsampled to 2560 × 1440. They do not measure gameplay performance.

**Saved scene and runtime.** The original Meadow figure has separate mesh parts. On Play, the movement scripts use [rigged explorers](../ArtSource/Characters/README.md) and a runtime ground copy without the old baked shadow. The saved scene is unchanged. The scenery, water and dam are decorative in the base movement test. The elastic ball remains planned.

**Early movement evidence, before the rig update.** At that point no Unity run had been verified. The scripts type-check against Unity 2021.3 reference assemblies with the Unity 6 renames mapped back and a stand-in for the Input System. A MuJoCo stand-in with the same shapes, masses and control rules stood, walked, braked, jumped and got up. PhysX joints behave differently, so treat every tuning value as untested.

**Movement decision.** On 2026-12-25 the owner chose a full floppy ragdoll over the recommended springy capsule with code-driven limbs. No asset or middleware was approved. In the first build every body part is a rigid body, but a hidden hip spring carries the weight and a torque keeps balance. The legs swing and collide without balancing the body on their own. The owner later reported repeated flips. Verify control and recovery in Unity before requesting new tuning feedback.

## Revision history and test notes

Entries below describe their own builds. The newer direction above overrides earlier milestones and next steps.

**Sled lesson (experiment).** On 2026-12-25 the owner approved building the first physics moment before giving movement feedback. In Play Mode, G opens it over the movement test and G or Esc closes it. The player picks a 15° or 30° frictionless ramp, holds Space to set the push (3 to 7 m/s), watches the slide, predicts the acceleration and sees a half-speed replay with velocity and acceleration arrows. Later runs ask how the arrow compares with the run before. The motion is calculated, not simulated by PhysX, and nothing has colliders. Code: `Assets/Scripts/Lesson`. Pushing by hand and riding wait for the movement feedback. Type check and a test of the slide math and questions passed outside Unity. Not yet imported or played in Unity, and not tried with students.

**Pumpkin drop (experiment).** On 2026-12-25 the owner approved building the second physics moment before playing the sled. In Play Mode, P opens it. The explorer hangs from a trolley with a pumpkin, 4.9 m above a level deck. Three guess rounds ask where it lands at 3 m/s, how long it falls at 6 m/s, and where the explorer is at impact, each followed by a slow replay. Three basket rounds follow. The motion is calculated with no air resistance. The explorer is a posed copy of the existing meshes. Gripping by hand and a falling explorer wait for the movement feedback. Code: `Assets/Scripts/Lesson`; `LessonBase` now holds what both lessons share. Type check against Unity 2021.3 reference assemblies passed, and both lessons ran in a stand-in for Unity that drives the keys and draws preview pictures with the Meadow shader math. Not yet imported or played in Unity, and not tried with students.

**Catapult puzzle.** On 2026-12-25 the owner asked for a richer third-person scene with complex physics and better fonts, then for one MVP scene of the highest quality. `Assets/Scripts/Catapult` builds Gorge Crossing in code on Play in Meadow. Goals: land on the dock, reach the crate fort, ring the bell (six stones, 30° or 35°, past the swinging drum; only the nimble explorer can). Not yet run in Unity or played. Ragdoll landings, the rope bridge, the drum, post-processing and sound are the likely places for tuning.

**Bug pass (2026-12-25).** The scripts ran unchanged in a stand-in for Unity on PhysX 4.1.1. Fixed: the rope bridge sat in meadow boulders and never stopped shaking; the crate pyramid started inside the slope; a goal's slow motion stayed on if a lesson opened; the lesson prompts covered the last-shot panel; an explorer draped on a rock or under branches could stay down for good (it now hops free after 2.5 s). Both lessons, loading, firing and every catapult setting ran without script errors. This is not a Unity run: rendering, camera feel, sound, post-processing and frame rate are unchecked.

**Next step.** Play the tests in Unity, fix what fails and get the owner's feedback on each. Movement feedback still comes before falls, the ball or other props.

**First test.** Press Play in Meadow. Keys 1 to 3 pick the meadow, the gentle slope and the steep slope. While the catapult level runs these keys and the movement readout are off; they work on the movement branch alone (PR 5). Tab switches nimble and heavy. Start, sprint across the meadow, turn sharply, brake on the slope and jump back downhill. Check that the feet plant, the body carries weight, the camera obeys a manual turn and repeated landings stay stable. Compare the preferred nimble motion with the heavier alternative. Show the owner the actual result and get feedback before adding falls or props.

**Later steps.** Test balance and recovery, then the elastic ball, then lifting, gripping and throwing. Measure desktop performance after warm-up. Record hardware, build, resolution, frame times and stalls. Mobile work is deferred. The 60 FPS goal gives about 16.7 ms per frame.

**Workflow.** Follow [project rules](../AGENTS.md) and [working protocols](Protocols.md). The owner receives decisions and evidence in chat. Repository work goes through PRs.

**Migration scope.** The Git baseline includes Unity source, settings, checked-in scene assets, review frames, design history and original concept studies for this game. The abandoned HTML recreation, downloaded film and audio, unrelated browser tools and personal chat history stay outside Git.

**Rigged explorers (not yet in Unity).** Two skinned models with knees, elbows, fingers and thumbs, one male and one female, each with four outfits. See [their source and skeleton](../ArtSource/Characters/README.md). The movement test plays as them, with elbows and knees in the ragdoll: C switches explorer, X switches outfit, or d-pad left and right on a gamepad. Her ponytail swings on a spring. They were checked in Blender and in a PhysX simulation outside Unity. They have not been imported into an editor or seen by the owner in the game.

**All in `main`.** On 2026-12-25 the owner asked to merge everything. `main` holds the movement test, sled, pumpkin drop, Gorge Crossing, the PhysX bug fixes, both explorers, the frame-time capture and the world art kit. The scripts compile against Unity 6000.7.0f1 libraries. Nothing has been imported or played in the Unity editor. Open `Assets/Scenes/Meadow.unity` and press Play.

**World art kit.** `ArtSource/World` generates 50 environment models into `Assets/Art/World` with three detail levels, colliders and one `Meadow/WorldKit` material. Checked in Blender only. Not yet imported into Unity, measured or accepted by the owner. No existing scene uses them. See [the kit notes](../ArtSource/World/README.md).
