# Game references

**Human: Fall Flat** (Human Fall Flat, “Flat Human”) is the owner's primary reference for physical control. **RV There Yet?** anchors the journey and the look. Use each for its stated purpose. No reference licenses its assets or commits us to its implementation.

[Decisions and changes](DecisionHistory.md) · [Current design](Design.md) · [Original studies](Studies/README.md)

## Owner-selected visual references

Open both images before changing the opening or physics presentation. The owner highlighted these exact frames again after the design interview. They show the intended experience. They do not establish a final plot, mandatory co-op, implemented controls or a playable sled level.

### A · Tracks

![Six frames progress from two explorers on a grey grid to a sunny valley with a distant dam](Studies/imagegen/prologue-A.png)

Read across each row. Start with a cold grid, distant wireframe mountains and spare diagrams. The first patch of grass and a single flower belong under the boot. The kick colors the ball yellow and reveals its direction. The rolling ball leaves a narrow living trail. A half-colored pine shows the boundary moving through space. Pull back only after the small discoveries to reveal the river, path and dam.

**Keep the causal sequence.** Contact precedes change. The trail persists and shows where the ball went. Let the player notice and repeat the discovery before widening the view. Avoid an instant global color switch or a requirement to paint the whole map. The green Meadow prototype and a possible green-first story remain compatible with this pacing. [Compare the alternatives](Studies/prologue.html).

### 02 and 03 · The same motion at two levels of detail

![An explorer travels uphill. A mint velocity arrow points uphill and a coral acceleration arrow points downhill in both the landscape and the schematic](Studies/physics-vectors.png)

- **02 · Scene analysis.** Keep the warm explorer and object legible against the muted blue landscape. A side view reveals the incline. Use thin arrows, small open origins and italic vector labels with overhead arrows. Avoid boxed labels and clusters of numbers.
- **03 · Schematic replay.** Keep the same direction of travel, slope and color meanings. Reduce the scene to an outlined explorer, sparse grid, slope, horizontal guide and angle. Preserve enough of the character and vehicle to recognize the event. Make projections optional.
- **Check motion.** Mint **v** (`#65ffeb`) shrinks as the rider travels uphill. At rest show **v = 0** without a direction, then grow **v** downhill. On this fixed frictionless slope after release, coral **a** (`#ff8b71`) stays downhill with constant magnitude throughout. Never infer acceleration from facing. Any offset arrow is a graphic aid, not a point of force application.

[Open the vector study locally](Studies/physics-vectors.html) to inspect the turnaround. The upper panel is a still. The lower panel animates the model. Use this visual language to explain an actual event after it happens. Keep the first attempt free of predicted paths.

## What to borrow

These are design comparisons from the owner interview. The checks are ways to evaluate a prototype, not new tasks or approved levels.

| Reference | What matters | Practical check |
| --- | --- | --- |
| Human: Fall Flat | Enjoy moving a funny physical body. Reach, grip, drag, stumble and recover. Solve a staged problem alone or with a friend. Keep control more forgiving. | Back away while pulling. Do the hands stay connected, the body lean under load and the camera show why the player slipped? Can they recover deliberately? |
| RV There Yet? | Economical models, deliberate light and shadow, changing landscapes on a continuous trip. Hauling a stuck vehicle with a cable makes cooperation spectacular. | Can a player see what is stuck, where the force acts and what finally moved? Does a distant landmark draw them onward? |
| Besiege | Build a ridiculous solution, try it and laugh when the structure fails. Keep assembly local, small and obvious. | Can a beginner recognize where parts fit and still surprise a friend? |
| Fall Guys | Simple rounded silhouettes, expressive physical comedy, easy-to-read costumes. | Can you identify the explorer and read the stumble at normal camera distance? |
| Angry Birds | Satisfying launch, clear impact, quick retry and emotion without dialogue. | Does a miss make the player want to change one thing and try again? |
| LIMBO | Smooth, weighted transitions and visual storytelling. The new world has color. | Watch starts, stops, falls and recovery with the interface hidden. |
| Journey | Open space, a readable horizon and a destination that feels far away. | Does the first wide view make the traveler feel small while keeping the route clear? |
| Animation vs. Physics | Let mathematics appear inside the world, sometimes as something tangible or funny. | Did an action make the symbol meaningful before it appeared? The earlier film recreation ended. |
| Love, Death & Robots | Optional tonal reference for absurdity alongside genuine emotion. | Can surprise give way to concern or relief without a speech? No episode or plot was selected. |

**Boundaries.** The owner explicitly removed The Legend of Zelda: Tears of the Kingdom from the reference set. Gang Beasts was a suggestion, never a selected pillar. From Dust and Unravel Two were possible matches proposed by the agent. Keep the memories as ideas with uncertain titles — dropping a crane onto a building, diverting water to help people and caring about a yarn-like figure. None defines a required mechanic, character or story.

## Original numbered boards

The first board covered environments 01–12. The follow-up added 13–21 for character, camera and scale, revisiting 02, 05, 09, 11 and 12. Numbers here are independent of the [character auditions](DecisionHistory.md#characters-and-art). Unmarked rows are context only. The owner chose qualities across several games and wanted freedom to vary shot size by scene.

Each shot links to the original Steam image. The game link identifies its source if the image moves. These third-party images stay outside the repository and game.

| Shot | Source | Reading and owner feedback |
| --- | --- | --- |
| [01 · River edge](https://shared.akamai.steamstatic.com/store_item_assets/steam/apps/3949040/e1d049defe6110250dd1e0e50cf1112ff6391381/ss_e1d049defe6110250dd1e0e50cf1112ff6391381.1920x1080.jpg?t=1789134289) | [RV There Yet?](https://store.steampowered.com/app/3949040/) | Vehicle lean and dust make the drop feel risky. |
| [02 · Cliff jump](https://shared.akamai.steamstatic.com/store_item_assets/steam/apps/711540/ss_02e45e1273dee428cdf2c83044372f0d60cb9664.1920x1080.jpg?t=1765990642) | [Lonely Mountains: Downhill](https://store.steampowered.com/app/711540/) | **Liked.** Big rock planes keep the landing readable. |
| [03 · Narrow crossing](https://shared.akamai.steamstatic.com/store_item_assets/steam/apps/477160/ss_a5a60e90a81f923dd3a523034ecb694b0790859e.1920x1080.jpg?t=1796319927) | [Human Fall Flat](https://store.steampowered.com/app/477160/) | Broad ledges frame a thin path. Keep the way forward visible. |
| [04 · Road bend](https://shared.akamai.steamstatic.com/store_item_assets/steam/apps/3949040/ed2f7080c6622688a72a86ca85af600f2a2bdfb9/ss_ed2f7080c6622688a72a86ca85af600f2a2bdfb9.1920x1080.jpg?t=1789134289) | [RV There Yet?](https://store.steampowered.com/app/3949040/) | Dark trees frame the sunlit turn beyond the dashboard. |
| [05 · High trail](https://shared.akamai.steamstatic.com/store_item_assets/steam/apps/711540/ss_aa91cc82675203ad8c17e1fda119744978a1de35.1920x1080.jpg?t=1765990642) | [Lonely Mountains: Downhill](https://store.steampowered.com/app/711540/) | **Liked.** Pale rock and an elevated view communicate height. |
| [06 · Landmark](https://shared.akamai.steamstatic.com/store_item_assets/steam/apps/1582650/ss_26066e029dfb7634a5a75427a89bb8778b17f9c2.1920x1080.jpg?t=1797869875) | [Caravan SandWitch](https://store.steampowered.com/app/1582650/) | A distant tower gives the player a destination. |
| [07 · Towline](https://shared.akamai.steamstatic.com/store_item_assets/steam/apps/3949040/fb646de9f84fdc610d394d78e81b4af4608c7045/ss_fb646de9f84fdc610d394d78e81b4af4608c7045.1920x1080.jpg?t=1789134289) | [RV There Yet?](https://store.steampowered.com/app/3949040/) | The line leads uphill while the drop stays visible below. |
| [08 · Windmill](https://shared.akamai.steamstatic.com/store_item_assets/steam/apps/477160/ss_c4b7a4dbd6edd12467409bad522ceda10ca2814d.1920x1080.jpg?t=1796319927) | [Human Fall Flat](https://store.steampowered.com/app/477160/) | Blades stand out against the sky. |
| [09 · Industrial hall](https://shared.akamai.steamstatic.com/store_item_assets/steam/apps/1582650/ss_0dea73b5e2d32986df966d917b47857e8d3db14b.1920x1080.jpg?t=1797869875) | [Caravan SandWitch](https://store.steampowered.com/app/1582650/) | **Liked.** Warm vehicle and cargo against a cool interior. |
| [10 · Vertical scale](https://shared.fastly.steamstatic.com/store_item_assets/steam/apps/1977170/ss_a0afced7958efd91d0bc584ff1d5d4cf85d870ff.jpg) | [Jusant](https://store.steampowered.com/app/1977170/) | Timbers become tiny in the distance. |
| [11 · Open horizon](https://shared.akamai.steamstatic.com/store_item_assets/steam/apps/638230/ss_678009919bc0a5876ec7f4e60e8ec3070c090b58.1920x1080.jpg?t=1729099361) | [Journey](https://store.steampowered.com/app/638230/) | **Liked for space.** Dark foreground pillars frame a distant summit. |
| [12 · Coast](https://shared.akamai.steamstatic.com/store_item_assets/steam/apps/1582650/ss_6d13c5ce0cc54de12281ade31a5000bf1dd65a1e.1920x1080.jpg?t=1797869875) | [Caravan SandWitch](https://store.steampowered.com/app/1582650/) | **Liked.** A vehicle gives the wreck a human scale. |
| [13 · Passenger](https://shared.akamai.steamstatic.com/store_item_assets/steam/apps/3949040/4dfb30018ca9c4994883f20aa0a6edd4a944569c/ss_4dfb30018ca9c4994883f20aa0a6edd4a944569c.1920x1080.jpg?t=1789134289) | [RV There Yet?](https://store.steampowered.com/app/3949040/) | **Favorite close-up.** Simple hat, glasses and a funny glance. |
| [14 · Camp](https://shared.akamai.steamstatic.com/store_item_assets/steam/apps/3527290/471f445657aaf8b8c1d039389e5dcc6a8bcc32c5/ss_471f445657aaf8b8c1d039389e5dcc6a8bcc32c5.1920x1080.jpg?t=1797261619) | [PEAK](https://store.steampowered.com/app/3527290/) | **Liked.** Gear helps identify a friend at a glance. |
| [15 · Companion](https://shared.akamai.steamstatic.com/store_item_assets/steam/apps/1977170/ss_63d8b664496f63336f755312508fdac4b117e2ff.1920x1080.jpg?t=1771331092) | [Jusant](https://store.steampowered.com/app/1977170/) | Eye line and posture tell us who matters. |
| [16 · Hands on rope](https://shared.akamai.steamstatic.com/store_item_assets/steam/apps/3949040/9c06d0d1e31ab3e05b1ce24692a9397ca7bfabf1/ss_9c06d0d1e31ab3e05b1ce24692a9397ca7bfabf1.1920x1080.jpg?t=1789134289) | [RV There Yet?](https://store.steampowered.com/app/3949040/) | First-person action detail. An occasional possibility only. |
| [17 · Snow climb](https://shared.akamai.steamstatic.com/store_item_assets/steam/apps/3527290/63b22127ea64aba8b16c33a172b0fedbf542e834/ss_63b22127ea64aba8b16c33a172b0fedbf542e834.1920x1080.jpg?t=1797261619) | [PEAK](https://store.steampowered.com/app/3527290/) | **Preferred camera feel.** See the explorer and the route in third person. |
| [18 · Wall contact](https://shared.akamai.steamstatic.com/store_item_assets/steam/apps/1977170/ss_7232c8d9a147a80fa31cb6811099ee8510adf6a2.1920x1080.jpg?t=1771331092) | [Jusant](https://store.steampowered.com/app/1977170/) | **Liked.** Hands show effort. Keep the usual camera behind the character. |
| [19 · Cable and water](https://shared.akamai.steamstatic.com/store_item_assets/steam/apps/3949040/f5663e0220e188d4c9db0789f0cbb4ddefd762d5/ss_f5663e0220e188d4c9db0789f0cbb4ddefd762d5.1920x1080.jpg?t=1789134289) | [RV There Yet?](https://store.steampowered.com/app/3949040/) | Show the player, control point and consequence together. |
| [20 · Mountain](https://shared.akamai.steamstatic.com/store_item_assets/steam/apps/3527290/bac7b90dffb456afecc4517a3e1d69362b95d15b/ss_bac7b90dffb456afecc4517a3e1d69362b95d15b.1920x1080.jpg?t=1797261619) | [PEAK](https://store.steampowered.com/app/3527290/) | **Liked for scale.** Tiny figures make the terrain feel huge. |
| [21 · Tower](https://shared.akamai.steamstatic.com/store_item_assets/steam/apps/1977170/ss_a0afced7958efd91d0bc584ff1d5d4cf85d870ff.1920x1080.jpg?t=1771331092) | [Jusant](https://store.steampowered.com/app/1977170/) | **Liked for scale.** Nearby detail against a distant vertical landmark. |

For the project's own target, compare [World 01, upper panel](Studies/imagegen/world-01.png), [Meadow](../Frames/01-Meadow.png), [close-up](../Frames/02-Hero.png) and [trail](../Frames/03-Trail.png). The owner accepted the demo look. Motion and handling require play.
