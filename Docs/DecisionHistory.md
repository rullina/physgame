# Game decision history

Read this before interviewing the owner. [Interview coverage](Recovery.md) maps each topic to the original decision sequence. [Design](Design.md) gives the short direction, [references](References.md) explain the intended feel and [handoff](Handoff.md) records implementation evidence. The source is the owner's design interview, subsequent decisions and the linked studies. This is a record of intent. Check the current branch for implementation.

**Settled** means use the current decision until the owner agrees to change it. [Propose a revision](../AGENTS.md#revisit-decisions-when-a-better-option-emerges) when a better approach emerges. A local exception applies only where agreed. **Preferred** means preserve the direction while specific designs await approval. **Open** means no choice yet. **Retired** means keep the lesson and do not revive the proposal without a new request. An approved experiment can still fail. A merge, a reference or an option number alone never proves acceptance.

## December 30, 2026 · Review build

**Implementation trial.** Keep V for live inspection. Use T or D-pad down for the recorded throw so students can attempt a throw in side view and then revisit the same release. The first matching pair can play once per Meadow visit if the explorer is stationary. Moving, falling or reaching cancels the pending automatic cut. Manual replay also covers a miss. The recording never shows a trajectory in advance. This control layout is provisional.

**Crossing.** Let the load on each side affect the deck and the lower ropes. Keep the towers and upper cables anchored. Let tyre contact trigger timber sounds. These are bounded responses for the driving trial. They do not model cable tension. Owner review remains open.

## December 29, 2026 · Meadow trials

**Owner-directed prototype.** The owner revisited [the two selected studies](References.md) and requested a quieter side view, an opening kick and a driving trial. For this comparison the world in analysis mode is fully monochrome. Only the diagram uses colour. Motion and external forces are separate. The earlier recorded-motion design remains open. This live projection tests legibility first. The optional crossing uses a new road and the project's own truck. It tests whether driver actions are visible through wheel contact and deck motion.

**Scope.** Parallel contributions used isolated files and one integration checkout. The owner requested short local checks. These replace long rounds for this trial only. The [playtest record](Progress.md) separates evidence from open questions. No acceptance gate changed.

## Where to resume

- **Settled.** A student plays an original, funny 3D engineering adventure, feels a law through action and wants to show a friend. Human: Fall Flat anchors control. RV There Yet? anchors travel and art. Unity, desktop first, third-person play, an optional 2D analysis view and full floppy ragdoll are decided. Keep solo playable.
- **Latest level direction.** The owner initially parked the plot to try levels. After seeing disconnected experiments, the owner requested a gradual story and basics first. Start with kinematics and simple projectile motion. Agree vision and learning goals, then story, concepts, mechanics and level order, one step at a time. Carry the existing answers into each step. See [level revision #16](https://github.com/rullina/physgame/pull/16) for the later instruction. Check its merge state separately.
- **Retired as levels.** The sled, pumpkin drop and Gorge Crossing catapult felt disconnected, too complex too soon and foreign to the game. Older build notes document tests. Preserve the physics insights, third-person staging, readable typography and ambition for one excellent playable scene. Do not expand those tests as the campaign.
- **Open.** The exact event connecting the meadow to the journey, the first playable sequence and how to show understanding in play. Check for newer decisions first. A useful remaining question concerns what the player wants to achieve in the scene. Asking again which game should inspire movement wastes the owner's time.

## Gated plan (2026-12-27)

The owner agreed to the [gated plan](Plan.md) after a review found no playable core. Choices and reasons:

- Freeze new features until each gate passes. Parallel work produced volume that nobody could run or choose from.
- Archive the trials and exam pages from [#30](https://github.com/rullina/physgame/pull/30) and [#31](https://github.com/rullina/physgame/pull/31). No winner had been chosen.
- Build the toy before the story is settled. This replaces the story-before-mechanics order for stage 1 only.
- Game PRs need the owner's yes. This replaces agent self-merge for game changes.

## Player promise

**Settled.** Aim for at least 30 minutes of voluntary play. A student should be able to show a surprising result to a classmate, predict a changed case and explain it in their own words. A memorable failure is valuable if its cause is legible. Retention, learning and sharing remain unmeasured.

**Chosen format.** A big journey through physical laws, with small engineering adventures inside it. Start minimal. Mix laughter, genuine danger, awe, relief and moments worth sharing as short clips. Tell the story through posture, motion, sound, music and consequences. Minimize dialogue for expressive and production reasons. Leave actual exam exercises to lessons outside the game.

**Story feedback.** The wordless pitch that drew a clear emotional response was *The Pass*. A lonely explorer launches a ball into space. Much later it comes back with a face drawn on it. A familiar action becomes a reply from someone unseen. Keep that insight. The plot, planet, other character and reason for the journey were never selected. A race was rejected. The mother premise felt convoluted and the attachment in the climb pitch was unearned. Delivery and accidentally breaking the universe drew more interest than chasing a city, but neither resolved the story. Do not restart the same pitch list.

## World and play

- **Chosen structure.** Travel continuously through changing terrain, weather and biomes. Alternate walking, found or assembled vehicles and unusual tools. Let players modify transport. A sail on a car illustrates the latitude, without committing to a specific vehicle. A bridge or dam can dwarf the explorer and sound enormous. Vary scale and camera distance to fit the action. A later incident might shrink the traveler to molecular scale. Electricity, magnetism and life at electron scale are possibilities. The hero has no agreed power to change physical nature at will.
- **Preferred freedom.** Direct the situation, leave room for invention. Start with an obvious route and occasional alternative solutions. Allow more open problems as skills grow. Achievement visibility is a separate decision. Let simple interactions combine later. Avoid specialist puzzles as the price of entry.
- **Chosen construction model.** Provide a few parts with obvious attachment points inside a scene. Favor automatic attachment, minimal menus, quick retries and experimentation with mass, size or placement. A sensible build and an absurd one should both be worth trying. Ropes, improvised hauling, destruction and changing terrain are examples of visible cause and effect. No full engineering editor or specific machine is required.
- **Solo and co-op.** Design for both. A friend should be able to help, improvise or make an accident funnier. Consider a shared pull, carrying something awkward or rescuing a partner. Keep a solo solution. Local versus online play, network physics, launch timing and any invitation link remain open.
- **Consequences.** Let players save a bad attempt, improvise or restart quickly. Only a real hazard can justify death. Never punish standing still, skipping an input or missing an arbitrary prompt. Keep consequences readable and mild for a broad audience. Start with visible reactions and light scuffs or bruises. A temporary limp is a later option. Partner rescue or improvised transport of an injured explorer might fit selected encounters. Keep a quick restart available. No commitment to detailed injuries, blood or a separate severity mode.

## Progression and rewards

**Chosen order of motivation.** Explore the world first. Gain new ways to interact with physics second. Pursue achievements, secrets and collectibles third. Competition and social rankings can wait. This ranking concerns competition, not the value of playing with a friend.

**Chosen rewards.** Earn cosmetics and new possibilities such as tools, experiments or access to a location. Skip a currency or shop economy for now. Make some achievements ridiculous enough that a student wants to show how they earned one. A helmet earned by a wild launch or an accidental perfect landing after a crash illustrates the tone. Neither is a production requirement.

| Context | Rule | Reason |
| --- | --- | --- |
| First visit | Use the tools and physical conditions provided for the encounter. Allow inventive solutions within them. | Preserve the discovery even if the player earned powerful equipment elsewhere. |
| Return visit | Let the player bring unlocked devices back to completed sections. | Make a familiar situation worth breaking in a new way. |
| Separate experiment space | If built, allow free experimentation with available tools and physical parameters. | Let curious players test other conditions without disrupting the journey. |

**Preferred visibility.** Mix visible goals with riddles that show a name, icon and hint. Leave very few entirely secret. The original 30/40/30 proposal had too many secrets. The revised 40% visible, 50% riddles and 10% secret split was a working estimate. The owner left the exact mix open.

## Body and camera

**Settled.** The initial target was a responsive body with funny physical reactions. On 2026-12-25 the owner chose full floppy ragdoll over a springy capsule with animated limbs. Keep the nimble baseline and compare heavier movement. Accidental repeated flips are a defect, even in a floppy body. See [movement investigation #17](https://github.com/rullina/physgame/pull/17). Verify the affected build and Unity behavior before claiming a fix.

- **Procedural expression.** Use posture, gaze and facial reactions tied to the actual event. For example, look up and step back from something huge, reach when balance goes, shake under load, glance at a friend after a mishap or relax after landing. Readability at normal camera distance matters more than facial detail.
- Running, stopping, jumping and turning should feel good before props. Look for weight transfer, arm swing, anticipation before takeoff and compression on landing. Preserve weight, planted contact, a readable change of direction and a way to regain balance. An exaggerated stumble should have a visible trigger.
- Turn toward travel in free motion. Keep facing a held object while backing away. Combine natural collision, deliberate kick or grasp, automatic grips and optional independent hands. A gentle bump can nudge the ball without a command. An intentional kick can build through a held wind-up and release. Combine it with run-up speed. Show effort in the body without relying on a power meter. Retain mass differences, bracing, recoil and momentum even with cartoon strength.
- A freely orbiting third-person camera normally shows the body and surrounding space. Allow restrained automatic framing for a taut rope, a launch or a vista. Pull back for construction or a large structure, move closer for precise contact and avoid changing the angle under the player's hands. Manual input wins. First person is an occasional possibility. Side-on 2D is for analysis.
- **Playtest order.** Show actual movement, then recovery and falls, then the ball, then carrying, gripping and throwing. Compare a sharp reversal, a landing and a backward pull near a wall. Watch for joint separation, hand drift, camera fights and accidental self-collision. Treat these as checks, separate from owner acceptance.

## Characters and art

- **Selected.** Low-poly, simple enough to produce quickly, with clean sculpted shapes, warm light, cool shadows and composed views. The [upper treatment of World 01](Studies/imagegen/world-01.png) won because fewer details distract from the action and physics. Avoid generic scenery. Preserve scale. [Meadow](../Frames/01-Meadow.png) passed the visual demo review only.
- **Auditions.** In the [silhouette archive](Studies/imagegen), 03, 04, 06 and 07 missed. 09, 13, 14, 17 and 18 interested the owner. 20, 23 and 24 were cut, 21 was too flat and 22 too spherical. Favor a body that can lift and manipulate objects. 25 won over 27. The early female designs lacked character or became too detailed. 40 led to 40+ and a matching male body. Numbers are concept IDs.
- **Selected pair.** [25+ and 40+](Studies/imagegen/duo-25plus-40plus.png) share a compact orange pear shape. Keep the silhouette funny, posture expressive, arms usable and hair simple. Check reach in [pose 1](Studies/imagegen/pose-study-01.png), [pose 2](Studies/imagegen/pose-study-02.png) and [pose 3](Studies/imagegen/pose-study-03.png).
- **Wardrobe.** Retain the [first](Studies/imagegen/wardrobe-01.png), [second](Studies/imagegen/wardrobe-02.png) and [revised](Studies/imagegen/wardrobe-03.png) explorations for both characters. The revised climbing, field explorer and polar looks were retained for both, alongside the earlier green look. Avoid a yellow delivery backpack on the male explorer. Later requests specify four outfits each, a friendlier younger-looking male face, smaller nose, relaxed brows and a small closed smile without teeth. Separate these requests from the [model implementation](../ArtSource/Characters/README.md).

## Opening and the living world

**Preferred first contact.** Give the player a green meadow, a funny body and room to experiment. Try one elastic ball about belly-high. Kick it, bounce off it or try standing on it. Let the first pleasure be movement. Keep compulsory objectives, formulas and symbol manipulation out of this first experiment. No need to lead with conveyors, cranes or relative velocity just to match a syllabus.

**Preferred transformation, open premise.** Physical actions make an intimidating world of diagrams feel alive and friendly. The owner favored [A · Tracks](Studies/imagegen/prologue-A.png) over [B · Flash](Studies/imagegen/prologue-B.png) and [C · Wave](Studies/imagegen/prologue-C.png). The last two changed too much at once. In A, a footstep brings up grass, a kick turns the ball yellow, its path leaves a strip of color, a pine comes alive and the ridge opens onto a dam. Let changes persist long enough to enjoy. Use the effect briefly. Repainting every area would become a chore. The [storyboards](Studies/prologue.html) illustrate pacing, including an earlier smaller ball.

**Open sequence.** The early idea started in a lifeless monochrome studio. A later favorite starts green, briefly reveals the underlying diagrams after an incident, then lets color and physics coexist. A bump on the head was one idea. The incident and final sequence remain undecided. Let a law emerge from an action. Occasionally let a mathematical object affect the scene or break the fourth wall for a joke. Preserve the surprise.

**Mathematics in the world.** The explorer can notice a symbol too. The owner especially liked mathematics becoming scenery. A parabola might become a bridge arch or a wave might resolve into a swinging rope. Touching, combining or redirecting symbols could serve later discovery or comedy. These are possibilities, not a universal tool or a tutorial. A symbol can become a real object when that makes a physical relationship easier to grasp. First let the player enjoy kicking the ball and observing the result. When the first arrow appears is open.

## Teaching through play

**Chosen replay.** After success, automatically play a brief, skippable physical replay of what these players actually did. Show one revealing instant with slow motion or a clear overlay. Make it feel like a reward. Never rely on opening a menu to learn, interrupt a precision action, reveal the future trajectory or block progress with a calculation. Keep gameplay in 3D. The side-on 2D view explains past motion, with no separate 2D control scheme.

**Pacing.** Favor in-world discoveries and natural pauses on the journey. A short cinematic cutaway can work if control returns smoothly. Timing and frequency need playtests. Pause and scrub are useful study controls. Changing the conditions after a replay, automated highlight selection and clip export remain possibilities. No replay system is proven in Unity.

**Progression.** Aim for one key misconception per encounter, roughly following school physics when it helps the journey. Revisit vector addition throughout. Combine concepts later. The following are teaching checks and examples, not a level list.

| Concept | What the player should notice |
| --- | --- |
| Velocity and acceleration | Velocity describes motion. Acceleration changes velocity. Opposite directions slow the body, perpendicular acceleration turns the velocity. |
| Incline | After release on a fixed frictionless straight slope, acceleration stays downhill on the ascent, at the instant of rest and on the descent. Velocity reverses. The [vector study](Studies/physics-vectors.html) remains useful even though the sled level was rejected. |
| Projectile motion | In uniform gravity without drag, horizontal velocity stays constant. At the apex of an oblique launch, vertical velocity is zero and acceleration is still downward. A pace car underneath with a steady speedometer could make the horizontal projection visible. |
| Vector addition | Compare aligned, opposing and angled contributions. A moving throw can combine launch velocity relative to the thrower with the thrower's velocity. Magnitudes alone cannot predict the result. |
| Later mechanics | Connect forces and Newton's laws to acceleration, impulse to momentum change and height to energy transfer. Help players feel these through loads, launches and collisions. Exact order remains open. |

**Selected visual direction.** Compare the [two selected views](References.md#owner-selected-visual-references). Use the [labeled vector study](Studies/physics-vectors.html) after the [three earlier views](Studies/physics-views.html). Keep arrows elegant, labels short and numbers sparse. The study uses mint velocity **v** `#65ffeb` and coral acceleration **a** `#ff8b71`. Make direction and zero velocity unambiguous without relying on color. Optional components and a 2D replay can isolate one axis. The earlier request for clearer graphs and separate kinematics, dynamics, momentum and energy toggles is a backlog idea for analysis. It does not require a permanent HUD.

## Production decisions and lessons

- **Engine.** Unity was chosen after considering Three.js and Godot. Priorities included development effort, physical characters, available assets and possible cooperation. Desktop only now. Mobile browsers remain a future option. Target stable 60 FPS or better on representative desktop hardware. Check frame times and stalls after warm-up. Screenshots cannot establish this.
- **Assets.** Compare existing assets, custom work and a mix on the same interaction before investing heavily. Consider integration time, quality, performance and future flexibility. Evaluate the asset-search process separately from game design. The owner requested parallel local asset trials on 2026-12-26. Compare alternatives before committing to middleware.
- **Retired prototype.** The earlier HTML experiment pursued exact footage, audio and timed challenges. It lost player agency, produced arbitrary failures, played sounds without matching action and suffered broken poses and coordinates. Keep the lesson. Use seamless in-engine sequences, tie cues to real events and test idle, interruption, replay and restart. Verify sounds, contact and pose together. Exclude the old video, soundtrack and prototype from production.
- **Naming.** The game title is open. Keep `physgame` for the repository and `PhysicsMeadow` for the Unity identifier. Tumble Theory, Hold My Rope, Wrong Way Up, Newton, Catch! and A Little Push were ideas only.
- **Evidence.** The original migration (`2023c55`) retained outcomes but omitted reference mapping. The numbered boards and interview restore that context. The original failed prototype taught a second lesson. Frame rate cannot prove convincing motion, clock agreement cannot prove audiovisual sync and a scripted win cannot prove fun. Review a short, complete playable sequence at normal speed. Check animation, contact sounds, control, design and stability independently before expanding it. Record future changes with the choice, reason, prior decision replaced, relevant study or PR and remaining uncertainty. Never turn an isolated “third option” into a new requirement.
