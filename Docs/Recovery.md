# Interview coverage

Use the [game brief](Design.md) for direction, [decision history](DecisionHistory.md) for intent, [references](References.md) for comparisons and [handoff](Handoff.md) for evidence. This index explains where earlier answers went. It grants no implementation authority.

## Scope

The original interview export contains 90 turns and 339 messages, including 112 owner messages, 98 assistant answers and 129 progress updates. The ranges below use its one-based chronological numbering. They cover every owner message. Counts establish coverage, not approval. The repository stores the decisions in English. The raw transcript, private links and tool logs stay outside Git.

| Turns | Messages | Owner messages | Record | Outcome |
| --- | --- | ---: | --- | --- |
| 1–6 | 1–73 | 15 | [Prototype lessons](DecisionHistory.md#production-decisions-and-lessons) | Abandoned HTML and film recreation. Preserve event sync, stable bodies, physical failure and legible vectors. |
| 7–15 | 74–94 | 9 | [Core play](DecisionHistory.md#world-and-play) | Embodied engineering adventure, directed situations, light assembly, solo and co-op. No disembodied observer. |
| 16–20 | 95–106 | 5 | [Story](DecisionHistory.md#player-promise) | The Pass had emotional appeal. Plot deferred, then reopened after the disconnected level trials. |
| 21–26 | 107–118 | 6 | [Teaching rhythm](DecisionHistory.md#teaching-through-play) | Travel with engineering episodes. 3D play, retrospective 2D analysis, automatic skippable replay. Vary and modify transport. |
| 27–30 | 119–126 | 4 | [Control and consequences](DecisionHistory.md#body-and-camera) | Physical recovery, quick retry, mild feedback, hybrid hands and a dynamic third-person camera. |
| 31–35 | 127–144 | 6 | [Reference choices](References.md#original-numbered-boards) | RV There Yet? art, PEAK camera, Journey space and Jusant scale. Procedural expression selected. |
| 36–50 | 145–190 | 16 | [Characters and art](DecisionHistory.md#characters-and-art) | Silhouette trials, reach, 25+ and 40+, clothing revisions, upper environment treatment. |
| 51–53 | 191–201 | 3 | [Visual targets](References.md#owner-selected-visual-references) | Views 02 and 03, thin labeled arrows and optional projections. |
| 54–57 | 202–209 | 4 | [Progression](DecisionHistory.md#progression-and-rewards) | Exploration first. Cosmetics and capabilities, separate first visits from revisits, few secrets. |
| 58–69 | 210–241 | 13 | [Opening](DecisionHistory.md#opening-and-the-living-world) | Simple play before contraptions. Tracks over Flash or Wave. Green Meadow and one large elastic ball for the prototype. |
| 70–79 | 242–265 | 10 | [Body and camera](DecisionHistory.md#body-and-camera) | Unity, contact plus deliberate use, independent hands, effort and speed, free camera, nimble baseline, recognizable art early. |
| 80–84 | 266–288 | 6 | [Demo evidence](Handoff.md) | Stage reviews separately. Demo look accepted. Situational facing selected. Asset investigation separated from design. |
| 85–88 | 289–329 | 13 | [Project workflow](../AGENTS.md) | Chat delivery, concise English, desktop scope, branches and own-PR merge rules, local project guidance. Title open. |
| 89–90 | 330–339 | 2 | [Continuity](../AGENTS.md#start-here-on-every-task) | Recover the reasoning behind choices. Keep the private source outside Git. |

## How to interpret a numbered answer

Read the preceding options, the owner's reply and later corrections together. A recommendation alone carries no approval. Examples that were easy to lose in a short summary follow.

- **110–112.** Option 1 selected the automatic skippable replay. Option 3 left changing conditions after the event open. A voluntary viewer alone would miss many students.
- **201–209.** The owner ranked motivations, picked reward types 1 and 3, then access rules 1 and 2. The owner requested fewer secrets. The precise revised percentages came from the assistant.
- **238–241.** Option 2 meant a belly-high elastic ball for a first test. The smaller storyboard ball illustrates a sequence.
- **248–262.** The second body option emphasized responsiveness and balance. Later third options combined contact and deliberate actions, smart grip and split hands, strength and mass, wind-up and movement, free camera and automatic framing. Nimble movement won with heavy movement retained for comparison.
- **281–284.** The third option concerned facing. The explorer faces travel when free and the object when interacting, including a backward pull.

## Later decisions override the interview

The owner explicitly allows [agreed changes](../AGENTS.md#revisit-decisions-when-a-better-option-emerges) to any design baseline. A promising alternative is a reason to discuss the tradeoff. It does not grant permission to implement it silently.

- [Movement #5](https://github.com/rullina/physgame/pull/5) changed the body implementation to full floppy ragdoll. Keep the handling goal. [Flipping investigation #17](https://github.com/rullina/physgame/pull/17) needs evidence in the affected Unity build.
- [Explorers #11](https://github.com/rullina/physgame/pull/11) added two rigs and four outfits each. The owner accepted a demo look, not every in-game model or animation.
- [Level revision #16](https://github.com/rullina/physgame/pull/16) records the request to retire the disconnected trials. Preserve the teaching goals. Agree the gradual story before new level construction. Check the branch for actual code.
- [Primary images #20](https://github.com/rullina/physgame/pull/20) records the two images highlighted after the export. The storyboard directs pacing. The slope directs visual explanation. Neither fixes the opening plot.

## Check a fresh handoff

Starting from the root instructions alone, verify that a new agent can answer these questions without asking the owner.

1. Why would a student play again? Find the motivation order, rewards and first-visit restriction.
2. Can a player back away while gripping, and what should the camera do? Find facing and manual priority.
3. At the instant an uphill rider stops, which arrow remains? Find both images and identify which study actually animates.
4. Does the storyboard require starting in grey, or does a sled image restore a removed level? Neither follows from the image.
5. Can an agent try a different camera for a single scene? Explain the gain and tradeoff, get agreement for that scope and preserve the normal camera elsewhere.
6. What is still unverified? Distinguish the static demo, runtime work, owner feedback, measured performance and student learning.

For later changes, update the relevant decision and its reason in the same PR. Keep earlier scope clear, link new evidence and leave this export's numbering fixed.
