using UnityEngine;

namespace Meadow.Lesson
{
    /// <summary>
    /// One pumpkin released from a trolley on a level cable, with no air resistance. The motion is
    /// exact rather than simulated by PhysX, so the arrows in the replay are true. x runs along the
    /// cable in the direction of travel. Time counts from the release. Units: meters, seconds.
    /// </summary>
    public readonly struct DropRun
    {
        /// <summary>From the underside of the held pumpkin to the deck: a fall of almost exactly 1 s.</summary>
        public const float Height = 4.9f;

        public readonly float Speed, ReleaseX, Gravity;

        public DropRun(float speed, float releaseX, float gravity)
        {
            Speed = speed;
            ReleaseX = releaseX;
            Gravity = gravity;
        }

        public float FallTime => Mathf.Sqrt(2 * Height / Gravity);
        public float LandingX => ReleaseX + Speed * FallTime;

        /// <summary>The trolley keeps its speed, before and after the release.</summary>
        public float TrolleyX(float time) => ReleaseX + Speed * time;

        /// <summary>The pumpkin keeps the trolley's sideways speed until it lands.</summary>
        public float PumpkinX(float time) => ReleaseX + Speed * Mathf.Clamp(time, 0, FallTime);

        public float Fallen(float time)
        {
            time = Mathf.Clamp(time, 0, FallTime);
            return .5f * Gravity * time * time;
        }

        public float DownSpeed(float time) => Gravity * Mathf.Clamp(time, 0, FallTime);
    }

    /// <summary>The rounds of the pumpkin drop: three guesses, then three baskets to hit.</summary>
    public static class DropRounds
    {
        public const float Slow = 3, Fast = 6, New = 4.5f;
        /// <summary>The guess rounds let go above this post.</summary>
        public const float PostX = -2.5f;
        /// <summary>How far from the middle of the basket still counts as a hit.</summary>
        public const float BasketReach = .55f;
        /// <summary>The landing strip ends here. The pumpkin must come down on it.</summary>
        public const float DeckEndX = 7;

        public static readonly float[] Speeds = { Slow, Fast, New };
        /// <summary>Basket position and trolley speed for each throw.</summary>
        public static readonly (float X, float Speed)[] Baskets = { (2.5f, New), (-.5f, Slow), (4.5f, Fast) };

        public static bool Hit(float landingX, float basketX) => Mathf.Abs(landingX - basketX) <= BasketReach;

        /// <summary>Farthest the trolley can still let go and have the pumpkin land on the deck.</summary>
        public static float LastRelease(float speed, float gravity) =>
            DeckEndX - .5f - new DropRun(speed, 0, gravity).LandingX;

        public static Question For(int round)
        {
            switch (round)
            {
                case 0:
                    return new Question
                    {
                        Text = $"The trolley goes {Slow:0} m/s and lets go above the post. " +
                               "Where will the pumpkin land?",
                        Choices = new[] { "Behind the post", "Under the post", "Ahead of the post" },
                        Correct = 2,
                        Why = $"The pumpkin was already moving with you at {Slow:0} m/s. Letting go does not " +
                              "take that speed away. Gravity only adds speed downward."
                    };
                case 1:
                    return new Question
                    {
                        Text = $"Now the trolley goes {Fast:0} m/s, twice as fast. " +
                               "Compared with last time, how long will the fall take?",
                        Choices = new[] { "Longer", "The same", "Shorter" },
                        Correct = 1,
                        Why = "Gravity sets how long the fall takes. The sideways speed only changes how far " +
                              "the pumpkin travels meanwhile.",
                        Compares = true
                    };
                default:
                    return new Question
                    {
                        Text = $"The trolley goes {New:0.0} m/s. " +
                               "When the pumpkin hits, where will you be?",
                        Choices = new[] { "Behind it", "Right above it", "Ahead of it" },
                        Correct = 1,
                        Why = "You and the pumpkin keep the same sideways speed, so it stays right under " +
                              "your boots the whole way down."
                    };
            }
        }
    }
}
