# Game direction

**Working design.** Even accepted choices are revisable. Bring a better alternative to the owner with its benefit, cost and a way to test it. [Agree the scope](../AGENTS.md#revisit-decisions-when-a-better-option-emerges) before trying an exception or replacing the default. Do not reopen settled choices without a reason.

**Before proposing a change**, read [why these decisions were made](DecisionHistory.md) and [the reference guide](References.md). Human: Fall Flat sets the target for forgiving physical control. RV There Yet? guides the journey, light and scale.

**Current design task.** Follow the [gated plan](Plan.md): build the grab-and-throw toy while the story is discussed. Carry forward the vision and student learning goals. Start with kinematics and basic projectile motion. [PR #16](https://github.com/rullina/physgame/pull/16) removed the three retired level experiments.

## December 29 desktop prototype

The owner requested a playable trial of the [opening and vector studies](References.md). Open in a monochrome sketch of the valley. Let an intentional kick reveal the landscape from the ball outward. Press V to watch the same motion side-on against a subdued grayscale background. Use C to change between motion and forces. Return to the ordinary camera without changing the aim or restarting physics.

Keep the diagram about **one body**. Start with gravity. Show a normal reaction and friction only where measured. Show the explorer’s applied force when pushing or holding. Reserve buoyancy for a simulated fluid. Keep the small set of forces grounded in [ФИПИ mechanics](https://doc.fipi.ru/navigator-podgotovki/navigator-ege/2026/fi-1-mehanika.pdf#page=3).

Try a separate mountain road with the existing truck and a timber bridge carried by ropes. Preserve the original Meadow for direct comparison. Judge the opening, view and crossing separately before considering a continuous route.

### Last throw

The December 30 trial separates inspection from replay. V leaves the simulation running and keeps the existing aim. T or D-pad down replays the last throw at quarter speed. The camera fits the recorded motion to a single side plane. Amber shows the horizontal component and mint shows the vertical component. Small marks show equal time intervals. The dropped ball gets its own trail. A dashed line connects the centres only while they are level in flight. Leave the screen clear of equations and answers. See the [short checks](Progress.md#valley30).

## What the player comes back for

A student should want to call a friend over twice. First, show the ridiculous thing that just happened. Then, change one thing and explain why the next attempt will go differently. Give the explorer a reason to travel, an obstacle worth touching and room to improvise. Let physical consequences carry the joke, danger and discovery.

1. **Explore.** See somewhere worth reaching. Cross changing landscapes on foot and in vehicles. Let a quiet close-up give way to a structure large enough to feel intimidating.
2. **Try.** Move a funny, expressive body. Kick, lift, pull or assemble something with a few obvious parts. Let a bad idea create a recoverable situation. Preserve solo routes and room for a friend to help.
3. **Understand.** Start with one misconception. After success, automatically play a short, skippable replay of the player's own action. Reveal the decisive physical detail. Never preview a solution or require an exam answer.
4. **Return.** Reward curiosity with new physical possibilities and achievements. First visits use the intended tools. Revisits open up experiments with earned devices. Keep failure cheap and new attempts interesting.

[Play and construction](DecisionHistory.md#world-and-play) · [Rewards](DecisionHistory.md#progression-and-rewards) · [Controls](DecisionHistory.md#body-and-camera) · [Physics](DecisionHistory.md#teaching-through-play) · [Visual targets](References.md#owner-selected-visual-references) · [Interview coverage](Recovery.md)

## Player experience

Build a funny physical adventure that students want to show a friend. Aim for at least 30 minutes of voluntary play. A memorable success is a student predicting what happens in a new situation and explaining why. Neither retention nor learning has been tested.

Start simply. Give the player room to move and experiment. Humor comes from the consequences of their actions. Failure needs a visible physical cause. Standing still or ignoring a prompt must never kill the player. Keep injury feedback mild for a broad audience.

## Accepted direction

- **Platform.** Desktop only for now. Mobile browsers are a future option. Target at least 60 FPS on desktop and verify on representative hardware.

- **Look.** Simple, high-quality low-poly forms, warm sunlight, cool shadows, strong silhouettes and changes of scale. Use the top panel of [World 01](Studies/imagegen/world-01.png) as the art reference. Keep visual clutter low.
- **Cast.** The [25+ and 40+ duo](Studies/imagegen/duo-25plus-40plus.png) share a compact orange body shape, expressive posture and interchangeable outfits. Explorer25 is the first model. Avoid the yellow delivery backpack silhouette.
- **Two explorers, four outfits each.** Asked for by the owner on 2026-12-25: a playable female explorer beside the male one, and four outfits for both. The owner also asked for a friendlier male face that does not look old, with a smaller nose, and more relaxed eyebrows. The agent built the four outfits as alpine, field naturalist, winter trekker and workshop from the [wardrobe studies](Studies/imagegen/wardrobe-03.png). The owner asked for mouths without teeth and picked a small closed smile from four options on 2026-12-25. The owner has not yet accepted the outfits or seen the models in the game.
- **Expression.** Let the explorer anticipate, strain, recoil and recover in response to real events. Communicate through the body, sound and music with minimal dialogue. Preserve character identity at play distance.
- **Movement.** A full floppy ragdoll (chosen 2026-12-25). Aim to keep it responsive, nimble and slightly clumsy under load. Let the explorer lean, brace, stumble and recover. Compare a heavier variant during playtesting. Movement should remain readable through sudden reversals.
- **Facing and camera.** In free movement, turn toward travel. While interacting, face the object even when backing away. Use a freely orbiting third-person camera. Gentle framing can reveal scale or follow action. Manual camera input always takes priority.
- **Hands and force.** Passive contact plus deliberate actions. Use automatic grips with optional independent hand control. Combine wind-up and movement. Allow exaggerated strength while retaining inertia, recoil, balance and mass differences.
- **First prop.** Try one elastic ball roughly belly-high. Let players kick it, bounce off it or attempt to stand on it. Keep the initial experiment free of compulsory objectives and formulas.
- **Physics.** Let players act before seeing an explanation. Use sparse, labeled velocity and acceleration vectors, optional projections and a 2D analysis view of recorded motion. Keep play in 3D. On a frictionless incline after a push, acceleration points downhill even when uphill velocity reaches zero. Reinforce vector addition across different episodes. Avoid giving away outcomes in advance.

## Levels

There are none. On 2026-12-25 the owner asked to remove the sled lesson, the pumpkin drop and the Gorge Crossing catapult puzzle. The owner's reasons: they were disconnected gimmicks, too complicated for this stage, and did not feel native to the game.

The owner's direction for what replaces them:

- A story that develops gradually and introduces mechanics and physics progressively, without contraptions before the basics.
- Start with kinematics and simple projectile motion. In uniform gravity without drag, an oblique launch combines constant horizontal velocity with changing vertical velocity. At the apex only the vertical component is zero. Acceleration still points down. Acceleration tells how velocity changes. Its component along the motion changes speed and its perpendicular component changes direction.
- Agree each design step with the owner before implementing it: vision and learning goals, story, concepts, mechanics, level order. Exception: stage 1 of the [plan](Plan.md) builds the toy while the story is discussed.

Earlier the same day the owner also asked for a third-person view instead of a flat side view, and better fonts.

## Journey and open choices

The journey and light in-level construction are design choices. Two-player cooperation is a design goal alongside solo play. Network architecture, release scope and the first cooperative encounter remain open. Social competition ranks below exploration, physical abilities and achievements.

A colorful clearing could lead into a world of physics diagrams. Actions might gradually restore color. Mathematical symbols could occasionally become objects players touch. Keep this brief to avoid repetitive chores. The premise, story, alternate injury modes, individual achievement conditions, sandbox scope and exact curriculum order remain open.

## Prior lessons

Keep cutscenes in-engine. Trigger sounds from actual events. Test joint positions and contacts across repeated transitions. Review visual direction and motion separately with the owner. Never present a mockup, video or static render as playable evidence.
