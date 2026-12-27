# Gated plan

Agreed by the owner on 2026-12-27 after a review of main at `0f8a7d4`. It covers one 10-minute slice on Meadow. A stage closes only when its gate passes. A time limit is a signal to stop and change approach, not a forecast.

## Why

The review found no sound, no grab or throw in the base game, no accepted movement and no fresh editor build for the latest changes. Features were built in parallel without a way to run them or a rule for choosing between versions.

## Stages

| Stage | Work | Gate | Limit |
| --- | --- | --- | --- |
| 0. Clean up | Archive trials and exam pages. Fresh editor build of main on the owner's PC. Measure FPS. | A clean clone builds and runs. | 2 days |
| 1. Toy | Meadow only: run, jump, fall, grab, throw, big ball, sound. Play two or three body variants back to back and pick one. | Owner plays 10 minutes with no task and stays interested. Three other people laugh at least once. No unexplained flip in 10 minutes. 60 FPS measured. | 2 weeks |
| 2. One physics moment | Greybox around one idea. | Five students get a prediction question on a new case before and after. At least three answer correctly and explain. At least three retry unprompted. | 2 weeks |
| 3. Replay | Automatic replay of the player's own throw with thin arrows and no numbers. | A student says unprompted what the replay showed. | 1 week |
| 4. Beauty | This route only: light, palette, animation, sound, music, no debug UI. Asset purchases need the owner's approval. | A game capture beside [World 01](Studies/imagegen/world-01.png) no longer reads as a mobile game. 60 FPS. | 3 weeks |
| 5. Next | Second idea, journey, then winter, truck and co-op. | Decide from results. | |

First idea: horizontal velocity stays constant. The player throws a ball straight up while running and it comes back to hand. Second: a thrown and a dropped object land together.

Five students give a signal, not proof of learning.

## Order change

The owner's earlier process put story before mechanics. The owner agreed on 2026-12-27 to build the toy while the story is still being discussed. Risk: the story may need another action and part of the toy gets redone.

## Parked until their stage

Winter map, truck, co-op and networking, new models and locations. Winter and truck code stays on main.

Trials and exam pages are kept on branch `archive/trials-2026-12-27`. Take one feature at a time from it when a stage needs it.
