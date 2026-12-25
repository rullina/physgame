# physgame

[Start with the game brief](Docs/Design.md) · [Owner decisions and changes](Docs/DecisionHistory.md) · [Game references and 21 shots](Docs/References.md) · [Current handoff](Docs/Handoff.md)

A low-poly physics adventure for students. Run, lose your balance, build something ridiculous and discover why it worked. The game title is open.

**Current direction.** Build a continuous journey with a gradual story. Start with physical play, kinematics and simple projectile motion. The owner retired the sled, pumpkin and catapult experiments. Read any remaining launch notes for those experiments as branch history. See the [two visual targets](Docs/References.md#owner-selected-visual-references) and [recovered interview decisions](Docs/Recovery.md).

## Build notes by revision

![Meadow scene viewed from behind the explorer](Frames/01-Meadow.png)

**Current milestone — story and level design.** The owner accepted the Meadow look for the demo. Pressing Play in Meadow lets you walk around as the floppy explorer. There are no levels: the owner asked to remove the earlier ones and to agree every design step before new ones are built.

[Hero close-up](Frames/02-Hero.png) · [Wide view](Frames/03-Trail.png) · [Design decisions](Docs/Design.md) · [Continue development](Docs/Handoff.md)

## Open the scene

1. Clone this repository. In Unity Hub, add the repository root as an existing project.
2. Open it with Unity **6000.7.0f1**. Let Unity restore packages, including URP **17.7.0**, on first import.
3. Open [Assets/Scenes/Meadow.unity](Assets/Scenes/Meadow.unity). Select the Game tab at 16:9. The template SampleScene is empty.
4. Press Play. Click the Game view to look with the mouse. WASD moves, Shift sprints, Space jumps, Q flops, Tab switches nimble and heavy, 1 to 3 pick a starting spot, R restarts, C switches explorer, X switches outfit, F toggles camera follow, L toggles lean, H hides the on-screen help. A gamepad also works (d-pad left and right switch explorer and outfit).

Current scope is desktop only. Stable 60 FPS is the desktop target and remains unverified. Mobile browser support is a future option.

To measure frame times on Windows, close the Unity editor and run `powershell -ExecutionPolicy Bypass -File Tools\measure.ps1` from the repository root. It builds a release player, samples the three review cameras at 1920 × 1080 and native resolution, and writes `Builds/Benchmark/report.txt`. The capture code is excluded from normal builds.

## Project map

- [Explorer25](Assets/MeadowArt/Explorer25.prefab) and [scene art](Assets/MeadowArt) are editable Unity assets.
- [Alpine.shader](Assets/Alpine.shader) supplies the stylized lighting.
- [MeadowStudio.cs](Assets/Editor/MeadowStudio.cs) generated the initial artwork. Opening the scene requires no generation step. **Running MeadowStudio.Build overwrites the scene, generated models, prefab, material, build scene list and review frames.** Use a disposable checkout for regeneration.
- [Visual studies](Docs/Studies/README.md) include the concept sheets and offline interactive studies. They are separate from the game.
- Read [AGENTS.md](AGENTS.md) before changing the project. See [skills](AGENTS.md#skills) and [working protocols](Docs/Protocols.md).
