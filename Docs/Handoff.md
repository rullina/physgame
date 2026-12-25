# Continue from Meadow

**Current checkpoint.** The owner accepted the Unity scene for demo quality. The title remains open. Use `physgame` for the repository and keep the Unity product identifier `PhysicsMeadow` until a rename is approved.

**Verified before migration.** Unity 6000.7.0f1 on Windows rendered the [three camera views](../Frames), reopened the saved scene with its meshes and material, and entered Play Mode with Meadow and Main Camera active. The owner viewed the scene. These are static frames rendered at 5120 × 2880 and downsampled to 2560 × 1440. They do not measure gameplay performance.

**What exists.** The hero consists of separate mesh parts. There is no skeleton, animation controller, active balance system, playable camera, ball or level logic. The grass, rocks and trees are grouped scenery. Water and the dam are decorative. Review contact shading when the hero first moves because the meadow currently bakes some shading around the starting position.

**Next decision.** Agree on the smallest movement experiment before adding dependencies or rigging. The owner already chose context-sensitive facing. Compare approaches on the same short-legged body. A conventional rig with retargeted clips and a procedural approach are candidates. Evaluate adaptation work and future hand contacts. No animation asset or middleware has been selected. The separate asset-search skill discussion does not block this project.

**Suggested first test.** Start, sprint across the meadow, turn sharply, brake on the slope and jump back downhill. Check that the feet plant, the body carries weight, the camera obeys a manual turn and repeated landings stay stable. Compare the preferred nimble motion with the heavier alternative. Show the owner the actual result and get feedback before adding falls or props.

**Later steps.** Test balance and recovery, then the elastic ball, then lifting, gripping and throwing. Measure desktop performance after warm-up. Record hardware, build, resolution, frame times and stalls. Mobile work is deferred. The 60 FPS goal gives about 16.7 ms per frame.

**Workflow.** Follow [project rules](../AGENTS.md) and [working protocols](Protocols.md). The owner receives decisions and evidence in chat. Repository work goes through PRs.

**Migration scope.** The Git baseline includes Unity source, settings, checked-in scene assets, review frames, design history and original concept studies for this game. The abandoned HTML recreation, downloaded film and audio, unrelated browser tools and personal chat history stay outside Git.

**Rigged explorer (not yet in Unity).** A skinned model with knees, elbows, fingers and thumbs sits beside Explorer25. See [its source and skeleton](../ArtSource/Characters/README.md). It was checked in Blender and pictured outside Unity. It has not been imported into an editor, seen by the owner in the game or connected to the movement test.

**World art kit.** `ArtSource/World` generates 50 environment models into `Assets/Art/World` with three detail levels, colliders and one `Meadow/WorldKit` material. Checked in Blender only. Not yet imported into Unity, measured or accepted by the owner. No existing scene uses them. See [the kit notes](../ArtSource/World/README.md).
