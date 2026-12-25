using UnityEngine;

namespace Meadow.Lesson
{
    /// <summary>
    /// One push up a straight slope without friction. The motion is exact rather than simulated
    /// by PhysX, so the arrows in the replay are true. Distance and velocity are measured along
    /// the slope, positive uphill. Units: meters, seconds, degrees.
    /// </summary>
    public readonly struct SlopeRun
    {
        public readonly float Degrees, PushSpeed, Gravity;

        public SlopeRun(float degrees, float pushSpeed, float gravity)
        {
            Degrees = degrees;
            PushSpeed = pushSpeed;
            Gravity = gravity;
        }

        /// <summary>Size of the downhill acceleration, g sin(angle). The same for the whole slide.</summary>
        public float Acceleration => Gravity * Mathf.Sin(Degrees * Mathf.Deg2Rad);
        public float TopTime => PushSpeed / Acceleration;
        public float TopDistance => PushSpeed * PushSpeed / (2 * Acceleration);
        /// <summary>Time until the sled is back where it started.</summary>
        public float Duration => 2 * TopTime;

        public float Velocity(float time) => PushSpeed - Acceleration * Mathf.Clamp(time, 0, Duration);

        public float Distance(float time)
        {
            time = Mathf.Clamp(time, 0, Duration);
            return PushSpeed * time - .5f * Acceleration * time * time;
        }
    }

    /// <summary>What the player is asked to predict before a replay.</summary>
    public sealed class Question
    {
        /// <summary>Pushes closer than this count as the same push.</summary>
        public const float SamePush = .5f;

        public string Text, Why;
        public string[] Choices;
        public int Correct;
        /// <summary>True when the answer compares this run with the one before.</summary>
        public bool Compares;

        public static Question For(SlopeRun? previous, SlopeRun run)
        {
            if (previous is SlopeRun last)
            {
                if (!Mathf.Approximately(last.Degrees, run.Degrees))
                {
                    bool steeper = run.Degrees > last.Degrees;
                    return Compare(
                        $"This slope is {(steeper ? "steeper" : "gentler")} than last time. " +
                        "At the top, how long will the acceleration arrow be?",
                        steeper ? 0 : 2,
                        $"A {(steeper ? "steeper slope gives a larger" : "gentler slope gives a smaller")} " +
                        "acceleration. It still points downhill.");
                }
                if (Mathf.Abs(run.PushSpeed - last.PushSpeed) >= SamePush)
                    return Compare(
                        $"You pushed {(run.PushSpeed > last.PushSpeed ? "harder" : "softer")} than last time. " +
                        "At the top, how long will the acceleration arrow be?",
                        1,
                        "The push changes how far the sled goes and for how long, not the acceleration.");
            }
            return new Question
            {
                Text = "At the highest point, which way does the acceleration point?",
                Choices = new[] { "Uphill", "Downhill", "It is zero" },
                Correct = 1,
                Why = "The velocity is zero for an instant, but gravity still pulls the sled down the slope."
            };
        }

        static Question Compare(string text, int correct, string why) => new Question
        {
            Text = text,
            Choices = new[] { "Longer", "The same", "Shorter" },
            Correct = correct,
            Why = why,
            Compares = true
        };
    }
}
