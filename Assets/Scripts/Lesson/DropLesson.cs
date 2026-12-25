using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Meadow.Lesson
{
    /// <summary>
    /// The pumpkin drop: the explorer hangs from a trolley and lets a pumpkin go. Three guesses with a
    /// slow replay, then three baskets to hit. P opens it over the movement test and closes it again.
    /// Everything is built in code when it first opens. Scene and art assets are not edited.
    /// </summary>
    public sealed class DropLesson : LessonBase
    {
        const string HeroName = "25+  |  Alpine rescue";
        const float SlowMotion = .35f, ImpactPause = 1.2f;
        // Where the stage stands, matching the sled lesson.
        const float StageZ = -2.5f, DeckStartX = -6.5f, DeckWidth = 1.8f, DeckThickness = .12f;
        const float PostSpacing = 2.2f, StartX = -7.5f, CableEndX = 9;
        // The held pumpkin and the hanging explorer. Heights are above the explorer's boots.
        const float PumpkinRadius = .22f, PumpkinInBoots = .08f, CableAboveFeet = 1.8f;
        const float FigureYaw = 115, RaisedArm = 150;
        // Arrow meters per m/s and per m/s^2, and the gap between trail dots.
        const float SideScale = .3f, DownScale = .25f, AccelerationScale = .2f, DotTime = .2f;
        const int Dots = 6, GuessRounds = 3;

        enum Phase { Guess, Ready, Run, Replay, Done }

        Phase phase;
        int round, basket, guess;
        float speed, clock, releaseClock, fall, pause;
        bool released;
        DropRun run;
        Question question;

        Transform rig, pumpkin, splat, basketRoot, postMarker, plumb;
        GameObject flags;
        Transform[] pumpkinDots, trolleyDots;
        Arrow sideArrow, downArrow, pullArrow;
        float deckY, groundLow;

        float PumpkinY => deckY + DropRun.Height + PumpkinRadius;
        float FeetY => PumpkinY - PumpkinInBoots;
        float CableY => FeetY + CableAboveFeet;
        bool GuessRound => round < GuessRounds;

#if !MEADOW_BENCH // The frame-time capture measures the static scene.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (SceneManager.GetActiveScene().name == SceneName)
                new GameObject("Pumpkin drop").AddComponent<DropLesson>();
        }
#endif

        // ---- Building ---------------------------------------------------------------------

        void Open()
        {
            if (!Enter()) return;
            // High enough to see the whole deck over the foreground rocks. 47 degrees at 16:9.
            Look(new Vector3(0, deckY + 7, StageZ - 13), 14, .773f);
            round = basket = 0;
            Begin();
        }

        protected override void BuildStage()
        {
            MeasureGround();
            Deck();
            Cable();
            rig = Rig();
            pumpkin = Pumpkin();
            splat = Splat();
            basketRoot = Basket();
            postMarker = PostMarker();
            flags = Flags();
            var line = new LessonShapes();
            line.Box(new Vector3(0, .5f, 0), new Vector3(.03f, 1, .03f),
                LessonShapes.Paint(0xFFF5C8, LessonShapes.Flat), Quaternion.identity);
            plumb = Show("Plumb line", line, false);
            pumpkinDots = new Transform[Dots];
            trolleyDots = new Transform[Dots];
            for (int i = 0; i < Dots; i++)
            {
                pumpkinDots[i] = Dot("Pumpkin dot", 0xFFF5C8, .12f);
                trolleyDots[i] = Dot("Trolley dot", 0xFFF5C8, .09f);
            }
            var yellow = LessonShapes.Paint(0xFFD21F, LessonShapes.Flat);
            sideArrow = MakeArrow("Sideways velocity", yellow);
            downArrow = MakeArrow("Downward velocity", yellow);
            pullArrow = MakeArrow("Acceleration", LessonShapes.Paint(0xE8243C, LessonShapes.Flat));
        }

        // The landing strip is level and just clear of the highest ground under it.
        void MeasureGround()
        {
            float high = float.MinValue, low = float.MaxValue;
            for (float x = DeckStartX; x <= DropRounds.DeckEndX; x += .25f)
                for (int side = -1; side <= 1; side++)
                {
                    if (!GroundHeight(x, StageZ + side * DeckWidth / 2, out float y)) continue;
                    high = Mathf.Max(high, y);
                    low = Mathf.Min(low, y);
                }
            if (high == float.MinValue) high = low = 0;
            deckY = high + .25f;
            groundLow = low;
        }

        Transform Show(string label, LessonShapes shapes, bool shadow) =>
            LessonShapes.Show(label, shapes.Build(label), paint, stage.transform, shadow).transform;

        void Deck()
        {
            var shapes = new LessonShapes();
            Color wood = LessonShapes.Paint(0xC9955A), dark = LessonShapes.Paint(0x8A5A34),
                mark = LessonShapes.Paint(0xF2E3C2);
            float length = DropRounds.DeckEndX - DeckStartX, middle = (DropRounds.DeckEndX + DeckStartX) / 2;
            var flat = Quaternion.identity;
            shapes.Box(new Vector3(middle, deckY - DeckThickness / 2, StageZ),
                new Vector3(length, DeckThickness, DeckWidth), wood, flat);
            // One stripe per meter, counted from the release post, gives the eye a ruler.
            for (float x = DropRounds.PostX - 4; x < DropRounds.DeckEndX; x += 1)
                shapes.Box(new Vector3(x, deckY, StageZ), new Vector3(.05f, .015f, DeckWidth), mark, flat);
            float floor = groundLow - .5f, height = deckY - DeckThickness - floor;
            void Posts(float x)
            {
                for (int s = -1; s <= 1; s += 2)
                    shapes.Box(new Vector3(x, floor + height / 2, StageZ + s * (DeckWidth / 2 - .18f)),
                        new Vector3(.16f, height, .16f), dark, flat);
            }
            for (float x = DeckStartX + .3f; x < DropRounds.DeckEndX - .5f; x += PostSpacing) Posts(x);
            Posts(DropRounds.DeckEndX - .1f);
            Show("Deck", shapes, true);
        }

        void Cable()
        {
            var shapes = new LessonShapes();
            Color steel = LessonShapes.Paint(0x383444), wood = LessonShapes.Paint(0x8A5A34);
            var flat = Quaternion.identity;
            shapes.Box(new Vector3(0, CableY, StageZ), new Vector3(2 * CableEndX, .05f, .05f), steel, flat);
            float floor = groundLow - .5f, height = CableY + .2f - floor;
            for (int s = -1; s <= 1; s += 2)
                shapes.Box(new Vector3(s * CableEndX, floor + height / 2, StageZ),
                    new Vector3(.24f, height, .24f), wood, flat);
            Show("Cable", shapes, true);
        }

        // The explorer's own meshes, hanging by raised arms, under a small trolley.
        Transform Rig()
        {
            var root = new GameObject("Trolley and explorer").transform;
            root.SetParent(stage.transform, false);

            var explorer = Object.FindAnyObjectByType<Meadow.Movement.ExplorerRagdoll>();
            var source = explorer ? explorer.gameObject : GameObject.Find(HeroName);
            if (explorer && explorer.Rigged) explorer.HangingFigure(root);
            else if (!source) Debug.LogError("The pumpkin drop found no explorer to hang from the trolley.");
            else
                foreach (var filter in source.GetComponentsInChildren<MeshFilter>(true))
                {
                    var renderer = filter.GetComponent<MeshRenderer>();
                    var part = LessonShapes.Show(filter.name, filter.sharedMesh, renderer.sharedMaterial, root, true)
                        .transform;
                    // Every explorer mesh is modeled around the point between the boots.
                    if (!filter.name.StartsWith("Sleeve and hand")) continue;
                    int side = filter.name.EndsWith("L") ? -1 : 1;
                    var shoulder = new Vector3(.29f * side, .88f, 0);
                    var raise = Quaternion.AngleAxis(side * RaisedArm, Vector3.forward);
                    part.localPosition = shoulder - raise * shoulder;
                    part.localRotation = raise;
                }

            var shapes = new LessonShapes();
            Color steel = LessonShapes.Paint(0x383444), red = LessonShapes.Paint(0xE43B22);
            var flat = Quaternion.identity;
            for (int s = -1; s <= 1; s += 2)
            {
                shapes.Box(new Vector3(.3f * s, 1.28f, .03f), new Vector3(.12f, .06f, .1f), steel, flat);
                shapes.Box(new Vector3(.3f * s, 1.47f, .03f), new Vector3(.04f, .4f, .04f), steel, flat);
            }
            shapes.Box(new Vector3(0, 1.66f, .02f), new Vector3(.68f, .06f, .06f), steel, flat);
            shapes.Box(new Vector3(0, CableAboveFeet - .08f, 0), new Vector3(.22f, .16f, .26f), red, flat);
            LessonShapes.Show("Trolley", shapes.Build("Trolley"), paint, root, true);

            root.localRotation = Quaternion.Euler(0, FigureYaw, 0);
            return root;
        }

        Transform Pumpkin()
        {
            var shapes = new LessonShapes();
            Color orange = LessonShapes.Paint(0xF07A14), rib = LessonShapes.Paint(0xD9630E);
            const int around = 10, up = 5;
            Vector3 At(int i, int j)
            {
                float turn = i * 2 * Mathf.PI / around, lift = (j / (float)up - .5f) * Mathf.PI;
                float wide = .26f * Mathf.Cos(lift);
                return new Vector3(wide * Mathf.Cos(turn), PumpkinRadius * Mathf.Sin(lift), wide * Mathf.Sin(turn));
            }
            for (int i = 0; i < around; i++)
                for (int j = 0; j < up; j++)
                    shapes.Quad(At(i, j), At(i + 1, j), At(i + 1, j + 1), At(i, j + 1), i % 2 == 0 ? orange : rib,
                        Vector3.zero);
            shapes.Box(new Vector3(.02f, PumpkinRadius + .03f, 0), new Vector3(.06f, .12f, .06f),
                LessonShapes.Paint(0x4F6B2A), Quaternion.Euler(0, 0, -20));
            return Show("Pumpkin", shapes, true);
        }

        Transform Splat()
        {
            var shapes = new LessonShapes();
            Color orange = LessonShapes.Paint(0xF07A14), flesh = LessonShapes.Paint(0xFFB034),
                seed = LessonShapes.Paint(0xFFF5C8);
            const int points = 14;
            Vector3 Rim(int i)
            {
                float turn = i * 2 * Mathf.PI / points, reach = i % 2 == 0 ? .66f : .34f + .04f * (i % 5);
                return new Vector3(reach * Mathf.Cos(turn), .02f, reach * Mathf.Sin(turn));
            }
            var middle = new Vector3(0, .09f, 0);
            for (int i = 0; i < points; i++) shapes.Triangle(middle, Rim(i), Rim(i + 1), flesh, Vector3.down);
            for (int i = 0; i < 7; i++)
            {
                float turn = i * 2.4f, reach = .3f + .09f * i;
                var at = new Vector3(reach * Mathf.Cos(turn), .07f, .7f * reach * Mathf.Sin(turn));
                shapes.Box(at, new Vector3(.17f, .09f, .12f), orange, Quaternion.Euler(0, 57 * i, 15));
                shapes.Box(at * .5f + Vector3.up * .08f, new Vector3(.05f, .02f, .035f), seed,
                    Quaternion.Euler(0, 81 * i, 0));
            }
            return Show("Splat", shapes, true);
        }

        Transform Basket()
        {
            var shapes = new LessonShapes();
            Color wicker = LessonShapes.Paint(0x9C6B30), rim = LessonShapes.Paint(0xF2E3C2);
            var flat = Quaternion.identity;
            float reach = DropRounds.BasketReach;
            shapes.Box(new Vector3(0, .02f, 0), new Vector3(2 * reach, .04f, 1.1f), wicker, flat);
            for (int s = -1; s <= 1; s += 2)
            {
                shapes.Box(new Vector3(s * reach, .26f, 0), new Vector3(.08f, .52f, 1.1f), wicker, flat);
                shapes.Box(new Vector3(s * reach, .54f, 0), new Vector3(.12f, .06f, 1.14f), rim, flat);
            }
            // The front wall is low, so a pumpkin inside stays in sight.
            shapes.Box(new Vector3(0, .11f, -.55f), new Vector3(2 * reach, .22f, .08f), wicker, flat);
            shapes.Box(new Vector3(0, .26f, .55f), new Vector3(2 * reach, .52f, .08f), wicker, flat);
            return Show("Basket", shapes, true);
        }

        Transform PostMarker()
        {
            var shapes = new LessonShapes();
            Color white = LessonShapes.Paint(0xFFF5C8), red = LessonShapes.Paint(0xE43B22);
            var flat = Quaternion.identity;
            float tall = CableY - deckY;
            for (int i = 0; i < 12; i++)
                shapes.Box(new Vector3(DropRounds.PostX, deckY + (i + .5f) * tall / 12, StageZ + DeckWidth / 2 + .1f),
                    new Vector3(.09f, tall / 12, .09f), i % 2 == 0 ? white : red, flat);
            shapes.Box(new Vector3(DropRounds.PostX, deckY + .01f, StageZ), new Vector3(.12f, .03f, DeckWidth),
                red, flat);
            return Show("Release post", shapes, true);
        }

        // Three places to guess: behind the post, under it, and where the slow pumpkin really lands.
        GameObject Flags()
        {
            var group = new GameObject("Guess flags");
            group.transform.SetParent(stage.transform, false);
            var shapes = new LessonShapes();
            Color pole = LessonShapes.Paint(0x383444), cloth = LessonShapes.Paint(0x2E7BE0);
            for (int i = 0; i < 3; i++)
            {
                var foot = FlagFoot(i);
                shapes.Box(foot + Vector3.up * .45f, new Vector3(.06f, .9f, .06f), pole, Quaternion.identity);
                shapes.Triangle(foot + new Vector3(.03f, .9f, 0), foot + new Vector3(.48f, .74f, 0),
                    foot + new Vector3(.03f, .58f, 0), cloth, foot + Vector3.forward);
            }
            LessonShapes.Show("Flags", shapes.Build("Flags"), paint, group.transform, true);
            return group;
        }

        Vector3 FlagFoot(int choice) => new Vector3(
            DropRounds.PostX + (choice - 1) * DropRounds.Slow, deckY, StageZ - DeckWidth / 2 + .1f);

        Transform Dot(string label, int rgb, float size)
        {
            var shapes = new LessonShapes();
            shapes.Box(Vector3.zero, new Vector3(size, size, size), LessonShapes.Paint(rgb, LessonShapes.Flat),
                Quaternion.Euler(0, 0, 45));
            return Show(label, shapes, false);
        }

        // ---- The lesson -------------------------------------------------------------------

        // Parks the trolley and sets up the current round or throw.
        void Begin()
        {
            speed = GuessRound ? DropRounds.Speeds[round] : DropRounds.Baskets[basket].Speed;
            question = GuessRound ? DropRounds.For(round) : null;
            phase = GuessRound ? Phase.Guess : Phase.Ready;
            guess = -1;
            clock = releaseClock = fall = pause = 0;
            released = false;
            run = new DropRun(speed, DropRounds.PostX, Gravity);
            Place();
        }

        void Answer(int choice)
        {
            guess = choice;
            phase = Phase.Ready;
        }

        void Release(float x, float at)
        {
            released = true;
            releaseClock = at;
            run = new DropRun(speed, x, Gravity);
        }

        void Replay()
        {
            fall = 0;
            phase = Phase.Replay;
            Place(); // The labels are drawn this frame, so the arrows must be in place already.
        }

        void Next()
        {
            if (GuessRound) round++;
            else if (released && DropRounds.Hit(run.LandingX, DropRounds.Baskets[basket].X))
                basket = (basket + 1) % DropRounds.Baskets.Length;
            Begin();
        }

        void Update()
        {
            var keys = Keyboard.current;
            if (keys == null) return;
            if (!IsOpen)
            {
                if (keys.pKey.wasPressedThisFrame) Open();
                return;
            }
            if (keys.pKey.wasPressedThisFrame || keys.escapeKey.wasPressedThisFrame)
            {
                Leave();
                return;
            }

            float dt = Time.deltaTime;
            switch (phase)
            {
                case Phase.Guess:
                    if (keys.digit1Key.wasPressedThisFrame) Answer(0);
                    else if (keys.digit2Key.wasPressedThisFrame) Answer(1);
                    else if (keys.digit3Key.wasPressedThisFrame) Answer(2);
                    else if (keys.enterKey.wasPressedThisFrame) Answer(-1);
                    break;

                case Phase.Ready:
                    if (keys.spaceKey.wasPressedThisFrame) phase = Phase.Run;
                    break;

                case Phase.Run:
                    Advance(dt, keys.spaceKey.wasPressedThisFrame);
                    break;

                case Phase.Replay:
                    fall = Mathf.Min(run.FallTime, fall + dt * SlowMotion);
                    if (fall >= run.FallTime) phase = Phase.Done;
                    break;

                case Phase.Done:
                    if (released && keys.rKey.wasPressedThisFrame) Replay();
                    else if (keys.spaceKey.wasPressedThisFrame) Next();
                    break;
            }
            Place();
        }

        // The trolley runs at full speed until the pumpkin lands.
        void Advance(float dt, bool letGo)
        {
            if (pause > 0)
            {
                pause -= dt;
                if (pause <= 0) Replay();
                return;
            }
            clock += dt;
            float x = StartX + speed * clock;
            if (!released)
            {
                if (GuessRound)
                {
                    // Exactly at the post, whatever the frame rate.
                    if (x >= DropRounds.PostX) Release(DropRounds.PostX, (DropRounds.PostX - StartX) / speed);
                }
                else
                {
                    float last = DropRounds.LastRelease(speed, Gravity);
                    if (letGo && x <= last) Release(x, clock);
                    else if (x > last)
                    {
                        // Too far along to land on the deck: the trolley stops with the pumpkin.
                        clock = (last - StartX) / speed;
                        phase = Phase.Done;
                    }
                }
            }
            if (!released) return;
            fall = Mathf.Min(run.FallTime, clock - releaseClock);
            if (fall < run.FallTime) return;
            clock = releaseClock + run.FallTime;
            if (GuessRound) pause = ImpactPause;
            else phase = Phase.Done;
        }

        // Moves everything to the current time and draws the replay marks.
        void Place()
        {
            float x = released ? run.TrolleyX(fall) : StartX + speed * clock;
            rig.localPosition = new Vector3(x, FeetY, StageZ);

            var at = released
                ? new Vector3(run.PumpkinX(fall), PumpkinY - run.Fallen(fall), StageZ)
                : new Vector3(x, PumpkinY, StageZ);
            bool landed = released && fall >= run.FallTime;
            bool caught = !GuessRound && released && DropRounds.Hit(run.LandingX, DropRounds.Baskets[basket].X);
            pumpkin.localPosition = at;
            pumpkin.gameObject.SetActive(!landed || caught);
            splat.gameObject.SetActive(landed && !caught);
            splat.localPosition = new Vector3(run.LandingX, deckY, StageZ);

            postMarker.gameObject.SetActive(GuessRound);
            flags.SetActive(round == 0);
            basketRoot.gameObject.SetActive(!GuessRound);
            if (!GuessRound) basketRoot.localPosition = new Vector3(DropRounds.Baskets[basket].X, deckY, StageZ);

            bool marks = released && (phase == Phase.Replay || phase == Phase.Done);
            for (int i = 0; i < Dots; i++)
            {
                float time = Mathf.Min(i * DotTime, run.FallTime);
                bool reached = marks && time <= fall;
                pumpkinDots[i].gameObject.SetActive(reached);
                trolleyDots[i].gameObject.SetActive(reached);
                pumpkinDots[i].localPosition =
                    new Vector3(run.PumpkinX(time), PumpkinY - run.Fallen(time), StageZ - .3f);
                trolleyDots[i].localPosition = new Vector3(run.TrolleyX(time), CableY, StageZ - .2f);
            }
            float line = FeetY - at.y - PumpkinRadius;
            plumb.gameObject.SetActive(marks && line > .05f);
            plumb.localPosition = at + Vector3.up * PumpkinRadius;
            plumb.localScale = new Vector3(1, Mathf.Max(0, line), 1);

            if (!marks)
            {
                sideArrow.Hide();
                downArrow.Hide();
                pullArrow.Hide();
                return;
            }
            // Vertical arrows end at the pumpkin's height, so they never sink into the deck.
            var front = at + Vector3.back * .4f;
            float down = run.DownSpeed(fall) * DownScale, pull = run.Gravity * AccelerationScale;
            sideArrow.Set(front + Vector3.right * .38f, Vector3.right, speed * SideScale);
            downArrow.Set(front + new Vector3(-.55f, down, 0), Vector3.down, down);
            pullArrow.Set(front + new Vector3(-1.15f, pull, 0), Vector3.down, pull);
        }

        // ---- Text -------------------------------------------------------------------------

        void OnGUI()
        {
            float scale = Interface(out float width, out float height);
            if (!IsOpen)
            {
                if (!AnyOpen && !ListedElsewhere) GUI.Box(new Rect(width - 272, 50, 260, 32), "Press P for the pumpkin drop");
                return;
            }

            float tall = Panel(Message(), width);
            if (phase == Phase.Guess)
            {
                if (Choices(question, width, tall) is int picked) Answer(picked);
            }
            if (round == 0)
                for (int i = 0; i < 3; i++)
                    Label(FlagFoot(i) + Vector3.down * .75f, $"{i + 1}  {DropRounds.For(0).Choices[i]}",
                        Color.white, scale);
            if (!released || phase != Phase.Replay && phase != Phase.Done) return;

            var at = new Vector3(run.PumpkinX(fall), PumpkinY - run.Fallen(fall), StageZ);
            var yellow = new Color(1, .85f, .2f);
            Label(at + new Vector3(.9f + speed * SideScale + .5f, -.25f, 0), $"sideways {speed:0.0} m/s", yellow,
                scale);
            float above = Mathf.Max(run.DownSpeed(fall) * DownScale, run.Gravity * AccelerationScale) + .15f;
            Label(at + new Vector3(-.55f, above, 0), $"down {run.DownSpeed(fall):0.0} m/s", yellow, scale);
            Label(at + new Vector3(-2.8f, run.Gravity * AccelerationScale - .2f, 0),
                $"acceleration {run.Gravity:0.0} m/s\u00b2 down", new Color(1, .55f, .55f), scale);
        }

        string Message()
        {
            string leave = "P or Esc leaves";
            switch (phase)
            {
                case Phase.Guess:
                    return $"{question.Text}\nThere is no air resistance.   {leave}.";
                case Phase.Ready:
                    if (!GuessRound)
                        return $"Hit the basket, {basket + 1} of {DropRounds.Baskets.Length}. " +
                               $"The trolley goes {speed:0.0} m/s.\n" +
                               $"Space starts it. Space again lets the pumpkin go.   {leave}.";
                    return (guess >= 0 ? $"Your guess: {question.Choices[guess]}.\n" : "") +
                           "Space starts the trolley.";
                case Phase.Run:
                    if (GuessRound) return "Watch the pumpkin.";
                    return released ? "Gone!" : "Space lets go.";
                case Phase.Replay:
                    return $"Slow motion, one dot every {DotTime:0.0} s.   {fall:0.0} s";
            }
            if (!released) return $"You held on to it.\nSpace tries again.   {leave}.";

            string flight = $"It fell for {run.FallTime:0.0} s and moved {speed * run.FallTime:0.0} m sideways.";
            if (!GuessRound) return Throw(flight);

            string message = "";
            if (guess >= 0)
                message = $"Your guess: {question.Choices[guess]}. " +
                          (guess == question.Correct ? "Correct." : $"The answer: {question.Choices[question.Correct]}.") +
                          "\n";
            message += question.Why + "\n" + flight;
            if (question.Compares)
            {
                var last = new DropRun(DropRounds.Speeds[round - 1], DropRounds.PostX, Gravity);
                message += $" Last time: {last.FallTime:0.0} s and {last.Speed * last.FallTime:0.0} m.";
            }
            return message + $"\nR replays.   Space goes on.   {leave}.";
        }

        string Throw(string flight)
        {
            float target = DropRounds.Baskets[basket].X, miss = run.LandingX - target;
            string early = $"You let go {target - run.ReleaseX:0.0} m before the basket.";
            string leave = "P or Esc leaves";
            if (!DropRounds.Hit(run.LandingX, target))
                return $"Missed: it landed {Mathf.Abs(miss):0.0} m {(miss > 0 ? "past" : "short of")} the basket. " +
                       $"{early}\n{flight}\nR replays.   Space tries again.   {leave}.";
            string next = basket + 1 == DropRounds.Baskets.Length
                ? "All three baskets! Space starts them again."
                : "Space brings the next basket.";
            return $"In the basket! {early}\n{flight}\nR replays.   {next}   {leave}.";
        }
    }
}
