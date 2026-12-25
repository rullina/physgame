# Game direction

## Player experience

Build a funny physical adventure that students want to show a friend. Aim for at least 30 minutes of voluntary play. A memorable success is a student predicting what happens in a new situation and explaining why. Neither retention nor learning has been tested.

Start simply. Give the player room to move and experiment. Humor comes from the consequences of their actions. Failure needs a visible physical cause. Standing still or ignoring a prompt must never kill the player. Keep injury feedback mild for a broad audience.

## Accepted direction

- **Platform.** Desktop only for now. Mobile browsers are a future option. Target at least 60 FPS on desktop and verify on representative hardware.

- **Look.** Simple, high-quality low-poly forms, warm sunlight, cool shadows, strong silhouettes and changes of scale. Use the top panel of [World 01](Studies/imagegen/world-01.png) as the art reference. Keep visual clutter low.
- **Cast.** The [25+ and 40+ duo](Studies/imagegen/duo-25plus-40plus.png) share a compact orange body shape, expressive posture and interchangeable outfits. Explorer25 is the first model. Avoid the yellow delivery backpack silhouette.
- **Movement.** A full floppy ragdoll (chosen 2026-12-25). Aim to keep it responsive, nimble and slightly clumsy under load. Let the explorer lean, brace, stumble and recover. Compare a heavier variant during playtesting. Movement should remain readable through sudden reversals.
- **Facing and camera.** In free movement, turn toward travel. While interacting, face the object even when backing away. Use a freely orbiting third-person camera. Gentle framing can reveal scale or follow action. Manual camera input always takes priority.
- **Hands and force.** Passive contact plus deliberate actions. Use automatic grips with optional independent hand control. Combine wind-up and movement. Allow exaggerated strength while retaining inertia, recoil, balance and mass differences.
- **First prop.** Try one elastic ball roughly belly-high. Let players kick it, bounce off it or attempt to stand on it. Keep the initial experiment free of compulsory objectives and formulas.
- **Physics.** Let players act before seeing an explanation. Use brief replays with sparse, labeled velocity and acceleration vectors, optional projections and a 2D analysis view. On a frictionless incline after a push, acceleration points downhill even when uphill velocity reaches zero. Reinforce vector addition across different episodes. Avoid giving away outcomes in advance.

## Longer-term proposals

A continuous journey through changing terrain, weather and scale. Mix walking, vehicles and lightweight construction with more than one workable solution. Favor directed adventures with room for absurd outcomes. Support solo play and explore two-player cooperation. Do not assume networking has been selected.

A colorful clearing could lead into a world of physics diagrams. Actions might gradually restore color. Mathematical symbols could occasionally become objects players touch. Keep this brief to avoid repetitive chores. The premise, story, alternate injury modes, achievements, experiment sandbox and exact curriculum order remain open.

## Prior lessons

Keep cutscenes in-engine. Trigger sounds from actual events. Test joint positions and contacts across repeated transitions. Review visual direction and motion separately with the owner. Never present a mockup, video or static render as playable evidence.
