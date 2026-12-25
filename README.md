# physgame

A low-poly physics adventure for students. Run, lose your balance, build something ridiculous and discover why it worked. The game title is open.

![Meadow scene viewed from behind the explorer](Frames/01-Meadow.png)

**Current milestone — first movement test.** The owner accepted the Meadow look for the demo. Pressing Play in Meadow turns the explorer into a floppy ragdoll with a free camera. Pressing G opens an experimental sled lesson about acceleration on a slope, and P a pumpkin drop about motion after release. None of this has been run in Unity yet.

[Hero close-up](Frames/02-Hero.png) · [Wide view](Frames/03-Trail.png) · [Design decisions](Docs/Design.md) · [Continue development](Docs/Handoff.md)

## Open the scene

1. Clone this repository. In Unity Hub, add the repository root as an existing project.
2. Open it with Unity **6000.7.0f1**. Let Unity restore packages, including URP **17.7.0**, on first import.
3. Open [Assets/Scenes/Meadow.unity](Assets/Scenes/Meadow.unity). Select the Game tab at 16:9. The template SampleScene is empty.
4. Press Play. Click the Game view to look with the mouse. WASD moves, Shift sprints, Space jumps, Q flops, Tab switches nimble and heavy, 1 to 3 pick a test spot, R restarts, H hides the on-screen help. A gamepad also works.
5. Press G for the sled lesson. 1 or 2 picks the ramp, holding Space sets the push, 1 to 3 answer the question, Enter skips it, R replays, G or Esc leaves.
6. Press P for the pumpkin drop. 1 to 3 answer the question, Enter skips it, Space starts the trolley and, in the basket rounds, lets the pumpkin go. R replays, P or Esc leaves.

Current scope is desktop only. Stable 60 FPS is the desktop target and remains unverified. Mobile browser support is a future option.

## Project map

- [Explorer25](Assets/MeadowArt/Explorer25.prefab) and [scene art](Assets/MeadowArt) are editable Unity assets.
- [Alpine.shader](Assets/Alpine.shader) supplies the stylized lighting.
- [MeadowStudio.cs](Assets/Editor/MeadowStudio.cs) generated the initial artwork. Opening the scene requires no generation step. **Running MeadowStudio.Build overwrites the scene, generated models, prefab, material, build scene list and review frames.** Use a disposable checkout for regeneration.
- [Visual studies](Docs/Studies/README.md) include the concept sheets and offline interactive studies. They are separate from the game.
- Read [AGENTS.md](AGENTS.md) before changing the project. See [skills](AGENTS.md#skills) and [working protocols](Docs/Protocols.md).
