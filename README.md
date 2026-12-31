# physgame

**[Start here for the next task](Docs/Handoff.md)** · [Windows results](Docs/Progress.md#valley31) · [Game brief](Docs/Design.md) · [Decisions](Docs/DecisionHistory.md) · [References](Docs/References.md)

A low-poly physics adventure for students. Run, lose your balance, build something ridiculous and discover why it worked. The game title is open.

**Current direction.** Build a continuous journey with a gradual story. Start with physical play, kinematics and simple projectile motion. The owner retired the sled, pumpkin and catapult experiments. Read any remaining launch notes for those experiments as branch history. See the [two visual targets](Docs/References.md#owner-selected-visual-references) and [recovered interview decisions](Docs/Recovery.md).

## Play the current prototype

![Windows gameplay showing the opening, paired throw, side view and rope bridge](Docs/Progress/Valley31.jpg)

The [Valley31B prototype](https://github.com/rullina/physgame/pull/47) includes three scene entries. Normal Windows play opens in monochrome. The Editor starts in the scene you open.

| Key | Scene | Try this |
| --- | --- | --- |
| F1 | FirstKick | Press G near the ball. Watch colour follow the kick. |
| F2 | Meadow | Press E near the ball. Hold the left mouse button to full charge and release without moving the aim. Stay still. Try again aiming higher. |
| F3 | RopePass | Drive the truck with WASD. Space brakes. Cross the bridge, look behind you and reverse. R resets the truck. |

In the valley, V toggles live side view. C switches motion and forces while inspecting. T or D-pad down replays the last throw or skips playback. The first matched pair can trigger a quarter-speed replay. The crossing is a separate driving trial.

[Original Meadow](Frames/01-Meadow.png) · [Hero close-up](Frames/02-Hero.png) · [Wide view](Frames/03-Trail.png) · [Short checks](Docs/Handoff.md#short-checks)

## Open the scene

1. Clone this repository. In Unity Hub, add the repository root as an existing project.
2. Open it with Unity **6000.7.0f1**. Let Unity restore packages, including URP **17.7.0**, on first import.
3. Open [Assets/Scenes/Meadow.unity](Assets/Scenes/Meadow.unity). Select the Game tab at 16:9. The template SampleScene is empty.
4. Press Play. Click the Game view to look with the mouse. WASD moves, Shift sprints, Space jumps, Q flops and R resets. Tab switches nimble and heavy, 1 to 3 pick a starting spot, C outside inspection switches explorer, X switches outfit, F toggles camera follow and L toggles lean. A gamepad also works.

Current scope is desktop only. Stable 60 FPS is the desktop target and remains unverified. Mobile browser support is a future option.

For gameplay timing use the [short carry route](Docs/Handoff.md#short-checks). The separate [static benchmark](Tools/measure.ps1) samples three review cameras and writes `Builds/Benchmark/report.txt`. It does not measure the playable route. Keep long local tests deferred.

## Project map

- [Explorer25](Assets/MeadowArt/Explorer25.prefab) and [scene art](Assets/MeadowArt) are editable Unity assets.
- [Alpine.shader](Assets/Alpine.shader) supplies the stylized lighting.
- [MeadowStudio.cs](Assets/Editor/MeadowStudio.cs) generated the initial artwork. Opening the scene requires no generation step. **Running MeadowStudio.Build overwrites the scene, generated models, prefab, material, build scene list and review frames.** Use a disposable checkout for regeneration.
- [Visual studies](Docs/Studies/README.md) include the concept sheets and offline interactive studies. They are separate from the game.
- Read [AGENTS.md](AGENTS.md) before changing the project. See [skills](AGENTS.md#skills) and [working protocols](Docs/Protocols.md).
