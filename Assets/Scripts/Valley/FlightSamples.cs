using UnityEngine;

namespace Meadow.Movement
{
    // One body per history. Call Clear on selection changes and known resets.
    internal sealed class FlightSamples
    {
        const int Capacity = 601; // Both endpoints at up to 500 Hz.
        const double Window = 1.2;
        readonly Vector3[] positions = new Vector3[Capacity];
        readonly double[] times = new double[Capacity];
        int first;
        double time;
        Vector3 lastVelocity, previous, older;

        internal int Count { get; private set; }
        internal Vector3 Acceleration { get; private set; }

        internal Vector3 At(int index)
        {
            if ((uint)index >= (uint)Count)
                throw new System.ArgumentOutOfRangeException(nameof(index));
            return positions[(first + index) % Capacity];
        }

        internal void Clear()
        {
            first = Count = 0;
            time = 0;
            previous = older = Acceleration = Vector3.zero;
        }

        internal void Sample(Vector3 position, Vector3 velocity, float dt)
        {
            if (!(dt > 0) || !float.IsFinite(dt) ||
                !float.IsFinite(position.sqrMagnitude) || !float.IsFinite(velocity.sqrMagnitude))
            {
                Clear();
                return;
            }

            if (Count > 0)
            {
                var dv = velocity - lastVelocity;
                var step = position - At(Count - 1);
                // Allow an impulse anywhere in the step plus 15 cm of contact correction.
                var error = step - (lastVelocity + velocity) * (.5f * dt);
                if (dt > .25f || error.magnitude > .15f + dv.magnitude * (.5f * dt))
                    Clear();
                else
                    Measure(dv / dt);
            }

            lastVelocity = velocity;
            time += dt;
            // Keep the oldest endpoint despite float timestep rounding.
            while (Count > 0 && (Count == Capacity || time - times[first] > Window + 1e-6))
            {
                first = (first + 1) % Capacity;
                Count--;
            }

            int next = (first + Count) % Capacity;
            positions[next] = position;
            times[next] = time;
            Count++;
        }

        void Measure(Vector3 current)
        {
            // Show ordinary acceleration immediately. A large first delta needs a second reading.
            if (Count == 1 && current.sqrMagnitude <= 20f * 20f)
                previous = current;

            // Component medians reject a single impulse without testing speed at the apex.
            var low = Vector3.Min(previous, older);
            var high = Vector3.Max(previous, older);
            Acceleration = Vector3.Max(low, Vector3.Min(high, current));
            older = previous;
            previous = current;
        }
    }
}
