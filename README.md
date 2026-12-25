# physgame

A low-poly physics adventure for students. Run, lose your balance, build something ridiculous and discover why it worked. The game title is open.

![Meadow scene viewed from behind the explorer](Frames/01-Meadow.png)

**Current milestone — Meadow visual prototype.** The owner accepted this look for the demo. The scene is static. The hero has no rig, movement or interactions yet. The next milestone is a playable movement test.

[Hero close-up](Frames/02-Hero.png) · [Wide view](Frames/03-Trail.png) · [Design decisions](Docs/Design.md) · [Continue development](Docs/Handoff.md)

## Open the scene

1. Clone this repository. In Unity Hub, add the repository root as an existing project.
2. Open it with Unity **6000.7.0f1**. Let Unity restore packages, including URP **17.7.0**, on first import.
3. Open [Assets/Scenes/Meadow.unity](Assets/Scenes/Meadow.unity). Select the Game tab at 16:9. The template SampleScene is empty.

Current scope is desktop only. Stable 60 FPS is the desktop target and remains unverified. Mobile browser support is a future option.

To measure frame times on Windows, close the Unity editor and run `powershell -ExecutionPolicy Bypass -File Tools\measure.ps1` from the repository root. It builds a release player, samples the three review cameras at 1920 × 1080 and native resolution, and writes `Builds/Benchmark/report.txt`. The capture code is excluded from normal builds.

## Project map

- [Explorer25](Assets/MeadowArt/Explorer25.prefab) and [scene art](Assets/MeadowArt) are editable Unity assets.
- [Alpine.shader](Assets/Alpine.shader) supplies the stylized lighting.
- [MeadowStudio.cs](Assets/Editor/MeadowStudio.cs) generated the initial artwork. Opening the scene requires no generation step. **Running MeadowStudio.Build overwrites the scene, generated models, prefab, material, build scene list and review frames.** Use a disposable checkout for regeneration.
- [Visual studies](Docs/Studies/README.md) include the concept sheets and offline interactive studies. They are separate from the game.
- Read [AGENTS.md](AGENTS.md) before changing the project. See [skills](AGENTS.md#skills) and [working protocols](Docs/Protocols.md).
