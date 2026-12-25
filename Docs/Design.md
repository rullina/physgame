# Game direction

**Before proposing a change**, read [why these decisions were made](DecisionHistory.md) and [the reference guide](References.md). Human: Fall Flat sets the target for forgiving physical control. RV There Yet? guides the journey, light and scale.

**Level direction supersedes earlier experiments.** The owner requested retirement of the sled, pumpkin and catapult. Start with a connected story, kinematics and basic projectile motion. Treat any surviving prototype descriptions below as history. Check [the level revision](https://github.com/rullina/physgame/pull/16) for implementation status.

## Player experience

Build a funny physical adventure that students want to show a friend. Aim for at least 30 minutes of voluntary play. A memorable success is a student predicting what happens in a new situation and explaining why. Neither retention nor learning has been tested.

Start simply. Give the player room to move and experiment. Humor comes from the consequences of their actions. Failure needs a visible physical cause. Standing still or ignoring a prompt must never kill the player. Keep injury feedback mild for a broad audience.

## Accepted direction

- **Platform.** Desktop only for now. Mobile browsers are a future option. Target at least 60 FPS on desktop and verify on representative hardware.

- **Look.** Simple, high-quality low-poly forms, warm sunlight, cool shadows, strong silhouettes and changes of scale. Use the top panel of [World 01](Studies/imagegen/world-01.png) as the art reference. Keep visual clutter low.
- **Cast.** The [25+ and 40+ duo](Studies/imagegen/duo-25plus-40plus.png) share a compact orange body shape, expressive posture and interchangeable outfits. Explorer25 is the first model. Avoid the yellow delivery backpack silhouette.
- **Two explorers, four outfits each.** Asked for by the owner on 2026-12-25: a playable female explorer beside the male one, and four outfits for both. The owner also asked for a friendlier male face that does not look old, with a smaller nose, and more relaxed eyebrows. The agent built the four outfits as alpine, field naturalist, winter trekker and workshop from the [wardrobe studies](Studies/imagegen/wardrobe-03.png). The owner asked for mouths without teeth and picked a small closed smile from four options on 2026-12-25. The owner has not yet accepted the outfits or seen the models in the game.
- **Movement.** A full floppy ragdoll (chosen 2026-12-25). Aim to keep it responsive, nimble and slightly clumsy under load. Let the explorer lean, brace, stumble and recover. Compare a heavier variant during playtesting. Movement should remain readable through sudden reversals.
- **Facing and camera.** In free movement, turn toward travel. While interacting, face the object even when backing away. Use a freely orbiting third-person camera. Gentle framing can reveal scale or follow action. Manual camera input always takes priority.
- **Hands and force.** Passive contact plus deliberate actions. Use automatic grips with optional independent hand control. Combine wind-up and movement. Allow exaggerated strength while retaining inertia, recoil, balance and mass differences.
- **First prop.** Try one elastic ball roughly belly-high. Let players kick it, bounce off it or attempt to stand on it. Keep the initial experiment free of compulsory objectives and formulas.
- **Physics.** Let players act before seeing an explanation. Use brief replays with sparse, labeled velocity and acceleration vectors, optional projections and a 2D analysis view. On a frictionless incline after a push, acceleration points downhill even when uphill velocity reaches zero. Reinforce vector addition across different episodes. Avoid giving away outcomes in advance.

## First puzzle level: Gorge Crossing

The owner asked on 2026-12-25 for richer, more complex scenes with complex physics, a third-person view instead of a flat side view, better fonts, and a puzzle about jumping with a catapult. The goal the owner gave: one MVP scene of the highest quality we can make.

The agent's choices, not yet accepted by the owner:

- The player is the ammunition. Stones change the counterweight, the release angle changes the arc, the aim picks the target. No trajectory is shown before a shot.
- The arm and the launch speed come from energy conservation in code, so a setting always gives the same shot. Flight and impacts are PhysX: ragdoll, crates, bell, swinging drum and rope bridge. There is no air steering after a launch.
- After a shot, a trail and velocity arrows show the sideways speed staying the same and the up and down speed changing.
- Text uses Barlow and Barlow Condensed on dark panels.

## Longer-term proposals

A continuous journey through changing terrain, weather and scale. Mix walking, vehicles and lightweight construction with more than one workable solution. Favor directed adventures with room for absurd outcomes. Support solo play and explore two-player cooperation. Do not assume networking has been selected.

A colorful clearing could lead into a world of physics diagrams. Actions might gradually restore color. Mathematical symbols could occasionally become objects players touch. Keep this brief to avoid repetitive chores. The premise, story, alternate injury modes, achievements, experiment sandbox and exact curriculum order remain open.

## Prior lessons

Keep cutscenes in-engine. Trigger sounds from actual events. Test joint positions and contacts across repeated transitions. Review visual direction and motion separately with the owner. Never present a mockup, video or static render as playable evidence.
