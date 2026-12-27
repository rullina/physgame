using UnityEngine;

namespace Meadow.Movement
{
    public sealed partial class ExplorerRagdoll
    {
        sealed class Hand
        {
            public Part Arm, Forearm;
            public Vector3 Lower, Palm;
            public Quaternion UpperPose, LowerPose;
        }

        readonly Hand[] hands = new Hand[2];
        internal MeadowGrip Grip { get; set; }
        internal Vector3 PhysicalChest => torso.Body.position + torso.Body.rotation * new Vector3(0, .24f, 0);

        void BindHand(Part arm, Part forearm, Vector3 palm)
        {
            hands[arm.Side > 0 ? 1 : 0] = new Hand
            {
                Arm = arm, Forearm = forearm, Lower = forearm.Rest - arm.Rest, Palm = palm
            };
        }

        internal Vector3 Palm(int side)
        {
            var hand = hands[side > 0 ? 1 : 0];
            if (hand == null) return Chest;
            var body = hand.Forearm.Body;
            return body.position + body.rotation * hand.Palm;
        }

        internal bool AnyContactIgnored(Collider prop)
        {
            foreach (var shape in shapes)
                if (shape && Physics.GetIgnoreCollision(shape, prop)) return true;
            return false;
        }

        internal bool AllContactsIgnored(Collider prop)
        {
            foreach (var shape in shapes)
                if (shape && !Physics.GetIgnoreCollision(shape, prop)) return false;
            return true;
        }

        internal void PropContacts(Collider prop, bool enabled)
        {
            if (!prop) return;
            foreach (var shape in shapes)
                if (shape) Physics.IgnoreCollision(shape, prop, !enabled);
        }

        internal void Recoil(Vector3 velocityChange)
        {
            foreach (var part in parts) part.Body.AddForce(velocityChange, ForceMode.VelocityChange);
        }

        // Solve the elbow in torso space. Respect the physical hinge and let the drives lag.
        void AimHand(Hand hand, Vector3 target)
        {
            var inverse = Quaternion.Inverse(torso.Body.rotation);
            Vector3 goal = inverse * (target - hand.Arm.Body.position);
            float a = hand.Lower.magnitude, b = hand.Palm.magnitude;
            float length = Mathf.Clamp(goal.magnitude, Mathf.Abs(a - b) + .012f, a + b - .006f);
            Vector3 dir = goal.sqrMagnitude > .001f ? goal.normalized : Vector3.down;
            float extension = (a * a + length * length - b * b) / (2 * length);
            var pole = new Vector3(.66f * hand.Arm.Side, -.94f, -.34f);
            var outward = Vector3.ProjectOnPlane(pole, dir).normalized;
            var elbow = dir * extension + outward * Mathf.Sqrt(Mathf.Max(0, a * a - extension * extension));
            var fore = dir * length - elbow;
            var hinge = Vector3.Cross(fore, elbow).normalized;
            if (hinge.sqrMagnitude < .4f) hinge = Vector3.right;
            var upper = Quaternion.LookRotation(elbow, hinge) *
                        Quaternion.Inverse(Quaternion.LookRotation(hand.Lower, Vector3.right));
            var local = Quaternion.Inverse(upper) * fore;
            float bend = Vector3.SignedAngle(Vector3.ProjectOnPlane(hand.Palm, Vector3.right),
                Vector3.ProjectOnPlane(local, Vector3.right), Vector3.right);
            hand.UpperPose = upper;
            hand.LowerPose = Quaternion.AngleAxis(Mathf.Clamp(bend, -130, 12), Vector3.right);
        }

        void PoseGrips()
        {
            if (!Grip || !Grip.PoseArms) return;
            foreach (var hand in hands)
            {
                if (hand == null) continue;
                int side = hand.Arm.Side;
                var goal = Grip.Contact(side);
                AimHand(hand, goal);
                bool low = Grip.State == MeadowGrip.Phase.Reaching && Grip.Item.Kind == PropKind.Plank;
                if (!low && Grip.State != MeadowGrip.Phase.Carrying) continue;
                var palm = Palm(side);
                var forearm = hand.Forearm.Body;
                var relative = Grip.Item.Body.GetPointVelocity(goal) - forearm.GetPointVelocity(palm);
                // Bias the glove into the grip through sudden starts and landings.
                var correction = (goal - palm) * 510 + relative * 17;
                forearm.AddForceAtPosition(Vector3.ClampMagnitude(correction, low ? 48 : 72), palm, ForceMode.Force);
            }
        }
    }
}
