# Game decision history

Read this before interviewing the owner. [Design](Design.md) gives the short direction, [references](References.md) explain the intended feel and [handoff](Handoff.md) records implementation evidence. The source is the owner's design interview, subsequent decisions and the linked studies. This is a record of intent. Check the current branch for implementation.

**Settled** means use the decision. **Preferred** means preserve the direction while specific designs await approval. **Open** means no choice yet. **Retired** means keep the lesson and do not revive the proposal without a new request. An approved experiment can still fail. A merge, a reference or an option number alone never proves acceptance.

## Where to resume

- **Settled.** A student plays an original, funny 3D engineering adventure, feels a law through action and wants to show a friend. Human: Fall Flat anchors control. RV There Yet? anchors travel and art. Unity, desktop first, third-person play, an optional 2D analysis view and full floppy ragdoll are decided. Keep solo playable.
- **Latest level direction.** The owner initially parked the plot to try levels. After seeing disconnected experiments, the owner requested a gradual story and basics first. Start with kinematics and simple projectile motion. Agree vision and learning goals, then story, concepts, mechanics and level order, one step at a time. Carry the existing answers into each step. See [level revision #16](https://github.com/rullina/physgame/pull/16) for the later instruction. Check its merge state separately.
- **Retired as levels.** The sled, pumpkin drop and Gorge Crossing catapult felt disconnected, too complex too soon and foreign to the game. Older build notes document tests. Preserve the physics insights, third-person staging, readable typography and ambition for one excellent playable scene. Do not expand those tests as the campaign.
- **Open.** The exact event connecting the meadow to the journey, the first playable sequence and how to show understanding in play. Check for newer decisions first. A useful remaining question concerns what the player wants to achieve in the scene. Asking again which game should inspire movement wastes the owner's time.

## Player promise

**Settled.** Aim for at least 30 minutes of voluntary play. A student should be able to show a surprising result to a classmate, predict a changed case and explain it in their own words. A memorable failure is valuable if its cause is legible. Retention, learning and sharing remain unmeasured.

**Preferred.** A big journey through physical laws, with small engineering adventures inside it. Start minimal. Mix laughter, genuine danger, awe, relief and moments worth sharing as short clips. Tell the story through posture, motion, sound, music and consequences. Minimize dialogue for expressive and production reasons. Leave actual exam exercises to lessons outside the game.

## World and play

- **Preferred structure.** Travel continuously through changing terrain, weather and biomes. Alternate walking, vehicles and unusual tools. A bridge or dam can dwarf the explorer and sound enormous. Vary scale and camera distance to fit the action. A later incident might shrink the traveler to molecular scale. Electricity, magnetism and life at electron scale are possibilities. The hero has no agreed power to change physical nature at will.
- **Preferred freedom.** Direct the situation, leave room for invention. Start with an obvious route and occasional alternative solutions. Allow more open problems as skills grow, very few secrets and no fixed ratio. Let simple interactions combine later. Avoid specialist puzzles as the price of entry.
- **Preferred construction.** Provide a few parts with obvious attachment points inside a scene. A sensible build and an absurd one should both be worth trying. Ropes, improvised hauling, destruction and changing terrain are examples of visible cause and effect. No full engineering editor or specific machine is required.
- **Social play.** Preserve solo play. Two-player cooperation is a strong interest for shared improvisation, physical comedy and rescues. Networking, local play, timing and implementation remain open. A separate free experiment world, outrageous achievements and shareable replays are ideas. The journey comes first.
- **Consequences.** Let players save a bad attempt, improvise or restart quickly. Only a real hazard can justify death. Never punish standing still, skipping an input or missing an arbitrary prompt. Keep consequences readable and mild for a broad audience. Scuffs, bruises or a limp were discussed. Detailed injury simulation and separate severity settings were never approved.

## Body and camera

**Settled.** The initial target was a responsive body with funny physical reactions. On 2026-12-25 the owner chose full floppy ragdoll over a springy capsule with animated limbs. Keep the nimble baseline and compare heavier movement. Accidental repeated flips are a defect, even in a floppy body. See [movement investigation #17](https://github.com/rullina/physgame/pull/17). Verify the affected build and Unity behavior before claiming a fix.

- Running, stopping, jumping and turning should feel good before props. Preserve weight, planted contact, a readable change of direction and a way to regain balance. An exaggerated stumble should have a visible trigger.
- Turn toward travel in free motion. Keep facing a held object while backing away. Combine natural collision, deliberate kick or grasp, automatic grips and optional independent hands. Show force through wind-up and body speed. Retain mass differences, bracing, recoil and momentum even with cartoon strength.
- A freely orbiting third-person camera normally shows the body and surrounding space. Allow restrained automatic framing for a taut rope, a launch or a vista. Manual input wins. First person is an occasional possibility. Side-on 2D is for analysis.
- **Playtest order.** Show actual movement, then recovery and falls, then the ball, then carrying, gripping and throwing. Compare a sharp reversal, a landing and a backward pull near a wall. Watch for joint separation, hand drift, camera fights and accidental self-collision. Treat these as checks, separate from owner acceptance.

## Characters and art

- **Selected.** Low-poly, simple enough to produce quickly, with clean sculpted shapes, warm light, cool shadows and composed views. The [upper treatment of World 01](Studies/imagegen/world-01.png) won because fewer details distract from the action and physics. Avoid generic scenery. Preserve scale. [Meadow](../Frames/01-Meadow.png) passed the visual demo review only.
- **Auditions.** In the [silhouette archive](Studies/imagegen), 03, 04, 06 and 07 missed. 09, 13, 14, 17 and 18 interested the owner. 20, 23 and 24 were cut, 21 was too flat and 22 too spherical. Favor a body that can lift and manipulate objects. 25 won over 27. The early female designs lacked character or became too detailed. 40 led to 40+ and a matching male body. Numbers are concept IDs.
- **Selected pair.** [25+ and 40+](Studies/imagegen/duo-25plus-40plus.png) share a compact orange pear shape. Keep the silhouette funny, posture expressive, arms usable and hair simple. Check reach in [pose 1](Studies/imagegen/pose-study-01.png), [pose 2](Studies/imagegen/pose-study-02.png) and [pose 3](Studies/imagegen/pose-study-03.png).
- **Wardrobe.** Retain the [first](Studies/imagegen/wardrobe-01.png), [second](Studies/imagegen/wardrobe-02.png) and [revised](Studies/imagegen/wardrobe-03.png) explorations for both characters. Avoid a yellow delivery backpack on the male explorer. Later requests specify four outfits each, a friendlier younger-looking male face, smaller nose, relaxed brows and a small closed smile without teeth. Separate these requests from the [model implementation](../ArtSource/Characters/README.md).

## Opening and the living world

**Preferred first contact.** Give the player a green meadow, a funny body and room to experiment. Try one elastic ball about belly-high. Kick it, bounce off it or try standing on it. Let the first pleasure be movement. Keep compulsory objectives, formulas and symbol manipulation out of this first experiment. No need to lead with conveyors, cranes or relative velocity just to match a syllabus.

**Preferred transformation, open premise.** Physical actions make an intimidating world of diagrams feel alive and friendly. The owner favored [A · Tracks](Studies/imagegen/prologue-A.png) over [B · Flash](Studies/imagegen/prologue-B.png) and [C · Wave](Studies/imagegen/prologue-C.png). The last two changed too much at once. In A, a footstep brings up grass, a kick turns the ball yellow, its path leaves a strip of color, a pine comes alive and the ridge opens onto a dam. Let changes persist long enough to enjoy. Use the effect briefly. Repainting every area would become a chore. The [storyboards](Studies/prologue.html) illustrate pacing, including an earlier smaller ball.

**Open sequence.** The early idea started in a lifeless monochrome studio. A later favorite starts green, briefly reveals the underlying diagrams after an incident, then lets color and physics coexist. A bump on the head was one idea. The incident and final sequence remain undecided. Let a law emerge from an action. Occasionally let a mathematical object affect the scene or break the fourth wall for a joke. Preserve the surprise.

## Teaching through play

**Preferred rhythm.** Act, see the consequence, then briefly replay or explain the revealing moment in context. Avoid previewing the answer or trajectory. A buried optional viewer may go unused. A short replay after success could lead into deeper optional analysis. Keep quizzes and formal calculations out of the required path. Automated explanations remain an idea.

**Progression.** Aim for one key misconception per encounter, roughly following school physics when it helps the journey. Revisit vector addition throughout. Combine concepts later. The following are teaching checks and examples, not a level list.

| Concept | What the player should notice |
| --- | --- |
| Velocity and acceleration | Velocity describes motion. Acceleration changes velocity. Opposite directions slow the body, perpendicular acceleration turns the velocity. |
| Incline | After release on a fixed frictionless straight slope, acceleration stays downhill on the ascent, at the instant of rest and on the descent. Velocity reverses. The [vector study](Studies/physics-vectors.html) remains useful even though the sled level was rejected. |
| Projectile motion | In uniform gravity without drag, horizontal velocity stays constant. At the apex of an oblique launch, vertical velocity is zero and acceleration is still downward. A pace car underneath with a steady speedometer could make the horizontal projection visible. |
| Vector addition | Compare aligned, opposing and angled contributions. A moving throw can combine launch velocity relative to the thrower with the thrower's velocity. Magnitudes alone cannot predict the result. |
| Later mechanics | Connect forces and Newton's laws to acceleration, impulse to momentum change and height to energy transfer. Help players feel these through loads, launches and collisions. Exact order remains open. |

**Selected visual direction.** Use the [labeled vector study](Studies/physics-vectors.html) after the [three earlier views](Studies/physics-views.html). Keep arrows elegant, labels short and numbers sparse. The study uses mint velocity **v** `#65ffeb` and coral acceleration **a** `#ff8b71`. Make direction and zero velocity unambiguous without relying on color. Optional components and a 2D replay can isolate one axis. The earlier request for clearer graphs and separate kinematics, dynamics, momentum and energy toggles is a backlog idea for analysis. It does not require a permanent HUD.

## Production decisions and lessons

- **Engine.** Unity was chosen after considering Three.js and Godot. Priorities included development effort, physical characters, available assets and possible cooperation. Desktop only now. Mobile browsers remain a future option. Target stable 60 FPS or better on representative desktop hardware. Check frame times and stalls after warm-up. Screenshots cannot establish this.
- **Assets.** Compare existing assets, custom work and a mix on the same interaction before investing heavily. Consider integration time, quality, rights, performance and future flexibility. Evaluate the asset-search process separately from game design. Euphoria, ARSA, PuppetMaster and Final IK are research leads only. No middleware commitment.
- **Retired prototype.** The earlier HTML experiment pursued exact footage, audio and timed challenges. It lost player agency, produced arbitrary failures, played sounds without matching action and suffered broken poses and coordinates. Keep the lesson. Use seamless in-engine sequences, tie cues to real events and test idle, interruption, replay and restart. Verify sounds, contact and pose together. Exclude the old video, soundtrack and prototype from production.
- **Naming.** The game title is open. Keep `physgame` for the repository and `PhysicsMeadow` for the Unity identifier. Tumble Theory, Hold My Rope, Wrong Way Up, Newton Catch! and A Little Push were ideas only.
- **Evidence.** The original migration (`2023c55`) retained outcomes but omitted reference mapping. The numbered boards and interview restore that context. Record future changes with the choice, reason, prior decision replaced, relevant study or PR and remaining uncertainty. Never turn an isolated “third option” into a new requirement.
