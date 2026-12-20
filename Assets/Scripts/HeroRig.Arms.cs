using UnityEngine;

namespace CubeRift
{
    internal sealed partial class HeroRig
    {
        private const float Upper = .34f, Lower = .34f;
        private static readonly Vector3 Palm = Vector3.down * Lower;
        private readonly Transform leftElbow, rightElbow, upperTip, lowerTip;
        private Transform shield;

        private static Transform BendArm(Transform arm, string side, string suffix)
        {
            Transform sleeve = arm.Find(side + "Arm");
            sleeve.localPosition = Vector3.down * (Upper * .5f);
            sleeve.localScale = new Vector3(.24f, Upper + .05f, .28f);
            var elbow = Joint(arm, side + "Elbow", Vector3.down * Upper);
            arm.Find("Bracer_" + suffix).SetParent(elbow, true);
            arm.Find("Cuff").SetParent(elbow, true);
            Transform glove = arm.Find("Glove_" + suffix);
            glove.SetParent(elbow, false);
            glove.localPosition = Palm;
            return elbow;
        }

        // Two fixed-length links. The pole chooses the outward bend, so the drawing
        // hand can follow the nock without scaling the bracer or dislocating the shoulder.
        private void Reach(Transform shoulder, Transform elbow, Vector3 goal, Vector3 pole, float weight)
        {
            if (weight <= 0) return;
            Vector3 shoulderPos = Root.InverseTransformPoint(shoulder.position);
            Vector3 hand = Root.InverseTransformPoint(elbow.TransformPoint(Palm));
            Vector3 delta = Vector3.Lerp(hand, goal, weight) - shoulderPos;
            float span = Mathf.Clamp(delta.magnitude, .04f, Upper + Lower - .001f);
            Vector3 axis = delta.normalized;
            Vector3 hinge = Vector3.ProjectOnPlane(pole, axis).normalized;
            Vector3 upper = axis * (.5f * span) + hinge * Mathf.Sqrt(Upper * Upper - .25f * span * span);
            Vector3 fore = axis * span - upper;
            Quaternion a = Root.rotation * Quaternion.FromToRotation(Vector3.down, upper);
            Quaternion b = Root.rotation * Quaternion.FromToRotation(Vector3.down, fore);
            Quaternion restFore = elbow.rotation;
            float ease = Mathf.SmoothStep(0f, 1f, weight * 2f);
            shoulder.rotation = Quaternion.Slerp(shoulder.rotation, a, ease);
            elbow.rotation = Quaternion.Slerp(restFore, b, ease);
        }

        private void PoseBow(float ready, float draw, float release)
        {
            float reach = draw + release * .91f;
            Vector3 grip = Vector3.Lerp(new Vector3(-.06f,1.28f,.51f), new Vector3(.115f,1.4f,.91f), reach);
            Reach(Left, leftElbow, grip, new Vector3(-1,-.28f,-.2f), ready);
            Quaternion carry = Spine.rotation * Quaternion.Euler(12,51,20);
            Bow.rotation = Quaternion.Slerp(carry, Root.rotation * Quaternion.Euler(0,0,-5), ready);
            // Rotate limbs about their inner ends, and keep tips and cord on the moving ends.
            Vector3 top = BendLimb(bowTop, upperTip, 1, draw);
            Vector3 bottom = BendLimb(bowBottom, lowerTip, -1, draw);
            Vector3 stringPoint = new Vector3(.112f * ready, .132f * ready, top.z - .345f * draw);
            Cord(stringTop, top, stringPoint);
            Cord(stringBottom, bottom, stringPoint);
            arrowRest.localPosition = stringPoint;
            bool loaded = ready > .68f && release <= 0;
            if (arrowRest.gameObject.activeSelf != loaded) arrowRest.gameObject.SetActive(loaded);
            Vector3 nock = Root.InverseTransformPoint(Bow.TransformPoint(stringPoint));
            Vector3 recoil = new Vector3(.31f, 1.49f, .055f);
            Reach(Right, rightElbow, Vector3.Lerp(nock, recoil, release), new Vector3(1,.08f,-.85f), ready);
        }

        private static Vector3 BendLimb(Transform limb, Transform tip, int side, float draw)
        {
            Vector3 basePoint = Vector3.up * (.115f * side);
            limb.localRotation = Quaternion.Euler(-side * (19 + 13 * draw), 0, 0);
            Vector3 axis = limb.localRotation * Vector3.up * (.31f * side);
            limb.localPosition = basePoint + axis;
            tip.localPosition = basePoint + axis * 2;
            tip.localRotation = limb.localRotation;
            return tip.localPosition;
        }

        internal Vector3 Muzzle => Bow != null ? Bow.TransformPoint(new Vector3(.112f,.132f,.087f)) :
            crystal != null ? crystal.position : Root.position;
    }
}
