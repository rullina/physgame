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

**Levels removed (2026-12-25).** The owner rejected the sled lesson, the pumpkin drop and the Gorge Crossing catapult puzzle as disconnected gimmicks and asked to remove them. Their code is in Git history up to `219d541`. The next work is design with the owner: vision and learning goals, story, physics concepts, mechanics, then level order. Implement nothing until the step is agreed. See [game direction](Design.md#levels).

**Bug pass (2026-12-25).** The movement scripts ran in a stand-in for Unity on PhysX 4.1.1. An explorer draped on a rock or under branches could stay down for good; it now hops free after 2.5 s. This is not a Unity run.

**Open movement bug.** The owner played on 2026-12-25 and reported that the explorer keeps flipping upside down. The cause and the affected branch are not yet confirmed.

**Next step.** Fix the flipping, and continue the design interview.

**First test.** Press Play in Meadow. Keys 1 to 3 pick the meadow, the gentle slope and the steep slope. Tab switches nimble and heavy. Start, sprint across the meadow, turn sharply, brake on the slope and jump back downhill. Check that the feet plant, the body carries weight, the camera obeys a manual turn and repeated landings stay stable. Compare the preferred nimble motion with the heavier alternative. Show the owner the actual result and get feedback before adding falls or props.

**Later steps.** Test balance and recovery, then the elastic ball, then lifting, gripping and throwing. Measure desktop performance after warm-up. Record hardware, build, resolution, frame times and stalls. Mobile work is deferred. The 60 FPS goal gives about 16.7 ms per frame.

**Workflow.** Follow [project rules](../AGENTS.md) and [working protocols](Protocols.md). The owner receives decisions and evidence in chat. Repository work goes through PRs.

**Migration scope.** The Git baseline includes Unity source, settings, checked-in scene assets, review frames, design history and original concept studies for this game. The abandoned HTML recreation, downloaded film and audio, unrelated browser tools and personal chat history stay outside Git.

**Rigged explorers (not yet in Unity).** Two skinned models with knees, elbows, fingers and thumbs, one male and one female, each with four outfits. See [their source and skeleton](../ArtSource/Characters/README.md). The movement test plays as them, with elbows and knees in the ragdoll: C switches explorer, X switches outfit, or d-pad left and right on a gamepad. Her ponytail swings on a spring. They were checked in Blender and in a PhysX simulation outside Unity. They have not been imported into an editor or seen by the owner in the game.

**All in `main`.** On 2026-12-25 the owner asked to merge everything. `main` holds the movement test, the PhysX bug fixes, both explorers, the frame-time capture and the world art kit. The levels that were merged with them are removed. The scripts compile against Unity 6000.7.0f1 libraries. Open `Assets/Scenes/Meadow.unity` and press Play.

**Flipping over (PR 17).** The owner reported on 2026-12-25 that the explorer keeps turning upside down in Unity. In the PhysX simulation, ten minutes of random running on `main` knocked the explorer over 63 times with seed 1, mostly from brushing trees and rocks: the crash check used the whole speed, not the speed into the surface. With the fix and a stronger upright assist past 25 degrees of lean, three seeds gave 1, 0 and 0. Running into scenery no longer knocks the explorer over; big falls, launches and Q still do. The owner approved the merge on 2026-12-25. Not yet confirmed in Unity.

**World art kit.** `ArtSource/World` generates 50 environment models into `Assets/Art/World` with three detail levels, colliders and one `Meadow/WorldKit` material. Checked in Blender only. Not yet imported into Unity, measured or accepted by the owner. No existing scene uses them. See [the kit notes](../ArtSource/World/README.md).
