# Continue from Meadow

**Current checkpoint.** The owner accepted the Unity scene for demo quality. The title remains open. Use `physgame` for the repository and keep the Unity product identifier `PhysicsMeadow` until a rename is approved.

**Verified before migration.** Unity 6000.7.0f1 on Windows rendered the [three camera views](../Frames), reopened the saved scene with its meshes and material, and entered Play Mode with Meadow and Main Camera active. The owner viewed the scene. These are static frames rendered at 5120 × 2880 and downsampled to 2560 × 1440. They do not measure gameplay performance.

**What exists.** The hero consists of separate mesh parts with no skeleton or animation controller. The first movement test in `Assets/Scripts/Movement` turns the saved Meadow into a playable ragdoll when Play starts. It does not edit the scene, prefab or meshes. It removes the baked shadow under the old starting position on a runtime copy of the ground. There is no ball or level logic. The grass, rocks and trees are grouped scenery. Water and the dam are decorative.

**Movement test state.** Not yet imported, compiled or played in Unity. The scripts type-check against Unity 2021.3 reference assemblies with the Unity 6 renames mapped back and a stand-in for the Input System. A MuJoCo stand-in with the same shapes, masses and control rules stood, walked, braked, jumped and got up. PhysX joints behave differently, so treat every tuning value as untested.

**Movement decision.** On 2026-12-25 the owner chose a full floppy ragdoll over the recommended springy capsule with code-driven limbs. No asset or middleware was approved. In the first build every body part is a rigid body, but a hidden hip spring carries the weight and a torque keeps balance. The legs swing and collide without balancing the body on their own. Ask the owner whether that is floppy enough after they play it.

**Sled lesson (experiment).** On 2026-12-25 the owner approved building the first physics moment before giving movement feedback. In Play Mode, G opens it over the movement test and G or Esc closes it. The player picks a 15° or 30° frictionless ramp, holds Space to set the push (3 to 7 m/s), watches the slide, predicts the acceleration and sees a half-speed replay with velocity and acceleration arrows. Later runs ask how the arrow compares with the run before. The motion is calculated, not simulated by PhysX, and nothing has colliders. Code: `Assets/Scripts/Lesson`. Pushing by hand and riding wait for the movement feedback. Type check and a test of the slide math and questions passed outside Unity. Not yet imported or played in Unity, and not tried with students.

**Pumpkin drop (experiment).** On 2026-12-25 the owner approved building the second physics moment before playing the sled. In Play Mode, P opens it. The explorer hangs from a trolley with a pumpkin, 4.9 m above a level deck. Three guess rounds ask where it lands at 3 m/s, how long it falls at 6 m/s, and where the explorer is at impact, each followed by a slow replay. Three basket rounds follow. The motion is calculated with no air resistance. The explorer is a posed copy of the existing meshes. Gripping by hand and a falling explorer wait for the movement feedback. Code: `Assets/Scripts/Lesson`; `LessonBase` now holds what both lessons share. Type check against Unity 2021.3 reference assemblies passed, and both lessons ran in a stand-in for Unity that drives the keys and draws preview pictures with the Meadow shader math. Not yet imported or played in Unity, and not tried with students.

**Catapult puzzle.** On 2026-12-25 the owner asked for a richer third-person scene with complex physics and better fonts, then for one MVP scene of the highest quality. `Assets/Scripts/Catapult` builds Gorge Crossing in code on Play in Meadow. Goals: land on the dock, reach the crate fort, ring the bell (six stones, 30° or 35°, past the swinging drum; only the nimble explorer can). Not yet run in Unity or played. Ragdoll landings, the rope bridge, the drum, post-processing and sound are the likely places for tuning.

**Next step.** Play the tests in Unity, fix what fails and get the owner's feedback on each. Movement feedback still comes before falls, the ball or other props.

**First test.** Press Play in Meadow. Keys 1 to 3 pick the meadow, the gentle slope and the steep slope. Tab switches nimble and heavy. Start, sprint across the meadow, turn sharply, brake on the slope and jump back downhill. Check that the feet plant, the body carries weight, the camera obeys a manual turn and repeated landings stay stable. Compare the preferred nimble motion with the heavier alternative. Show the owner the actual result and get feedback before adding falls or props.

**Later steps.** Test balance and recovery, then the elastic ball, then lifting, gripping and throwing. Measure desktop performance after warm-up. Record hardware, build, resolution, frame times and stalls. Mobile work is deferred. The 60 FPS goal gives about 16.7 ms per frame.

**Workflow.** Follow [project rules](../AGENTS.md) and [working protocols](Protocols.md). The owner receives decisions and evidence in chat. Repository work goes through PRs.

**Migration scope.** The Git baseline includes Unity source, settings, checked-in scene assets, review frames, design history and original concept studies for this game. The abandoned HTML recreation, downloaded film and audio, unrelated browser tools and personal chat history stay outside Git.

**Rigged explorer (not yet in Unity).** A skinned model with knees, elbows, fingers and thumbs sits beside Explorer25. See [its source and skeleton](../ArtSource/Characters/README.md). It was checked in Blender and pictured outside Unity. It has not been imported into an editor, seen by the owner in the game or connected to the movement test.

**World art kit.** `ArtSource/World` generates 50 environment models into `Assets/Art/World` with three detail levels, colliders and one `Meadow/WorldKit` material. Checked in Blender only. Not yet imported into Unity, measured or accepted by the owner. No existing scene uses them. See [the kit notes](../ArtSource/World/README.md).
