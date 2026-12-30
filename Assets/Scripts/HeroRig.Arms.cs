using UnityEngine;

namespace CubeRift
{
    internal sealed partial class HeroRig
    {
        private const float Upper = .34f, Lower = .34f;
        private static readonly Vector3 Palm = Vector3.down * Lower;
        private readonly Transform leftElbow, rightElbow, upperTip, lowerTip;
        private const float InnerLength = .245f, OuterLength = .37f;
        private readonly Transform upperLimb, lowerLimb;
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

        private readonly Transform drawHand;
        // Local +Z points at the target. The wrist sits behind and left of the
        // riser so the string travels on the inside of the bow arm.
        private static readonly Vector3 WristToGrip = new Vector3(.134f,.02f,.152f);
        private static readonly Vector3 HookToWrist = new Vector3(.106f,-.017f,-.115f);
        private static readonly Quaternion CarryInHand =
            Quaternion.Inverse(Quaternion.Euler(-24,0,-19) * Quaternion.Euler(-18,0,0)) *
            Quaternion.Euler(5,-69,-31);
        private const float Shelf = .152f;
        private const float DrawTravel = .354f;

        private Transform FitArcherHands()
        {

            // Narrow leather grip, with a cutout above the hand. The arrow
            // passes through the window on the left of the riser.
            Transform grip = Bow.Find("BowGrip");
            grip.localPosition = new Vector3(0,-.04f,0);
            grip.localScale = new Vector3(.092f,.30f,.10f);
            Block(Bow,"Shelf",trim,new Vector3(.018f,.119f,0),new Vector3(.145f,.033f,.117f));
            Block(Bow,"Window",trim,new Vector3(.069f,.173f,0),new Vector3(.046f,.132f,.109f));
            Block(Bow,"UpperBinding",accent,new Vector3(.016f,.221f,0),new Vector3(.17f,.044f,.137f));
            Block(Bow,"LowerBinding",accent,Vector3.down*.176f,new Vector3(.129f,.05f,.134f));

            Transform palm = leftElbow.Find("Glove_-1");
            palm.SetParent(Bow,false);
            palm.localPosition = new Vector3(-.085f,-.014f,-.113f);
            palm.localRotation = Quaternion.Euler(0,0,29);
            palm.localScale = new Vector3(.174f,.145f,.119f);
            // The pad presses into the back of the handle. The thumb and index
            // form a V around its neck. Remaining fingers step back at 45 degrees.
            Block(Bow,"ThumbPad",dark,new Vector3(.004f,.006f,-.082f),new Vector3(.103f,.125f,.078f));
            Block(Bow,"Thumb",dark,new Vector3(.077f,.044f,.005f),new Vector3(.058f,.067f,.179f))
                .localRotation = Quaternion.Euler(-7,7,-6);
            for (int i=0;i<4;i++)
            {
                float x = -.076f-i*.033f, y = .066f-i*.035f;
                float z = .083f - i*.019f;
                Block(Bow,"Knuckle",dark,new Vector3(x,y,(z-.114f)*.5f),
                    new Vector3(.052f,.051f,z+.115f+(i%2)*.012f),26);
                float span = .102f-i*.016f;
                Block(Bow,"Finger",dark,new Vector3(x+span*.43f,y-.01f,z),
                    new Vector3(span,.044f,.047f),-12);
            }

            // Right hand: index above the nock, two fingers underneath. The
            // middle gap remains open for the arrow all the way to release.
            var wrist = Joint(rightElbow,"DrawWrist",Palm);
            Transform back = rightElbow.Find("Glove_1");
            back.SetParent(wrist,false);
            back.localRotation = Quaternion.identity;
            back.localPosition = new Vector3(-.022f,.009f,.044f);
            back.localScale = new Vector3(.144f,.186f,.145f);
            Block(wrist,"Thumb",dark,new Vector3(-.089f,.034f,.012f),new Vector3(.066f,.069f,.109f),-12);
            Block(wrist,"Heel",dark,new Vector3(-.063f,-.044f,.058f),new Vector3(.117f,.093f,.107f));
            foreach (float y in new [] { .061f,-.024f,-.07f })
                Block(wrist,"Hook",dark,new Vector3(-.067f,y,.115f),new Vector3(.162f,.039f,.069f));
            return wrist;
        }

        private void PoseBow(float ready, float draw, float release)
        {
            float reach = Mathf.Clamp01(draw + release * .97f);
            Quaternion carry = leftElbow.rotation * CarryInHand;
            Quaternion rotation = Quaternion.Slerp(carry,Root.rotation,ready);
            Vector3 grip = Vector3.Lerp(new Vector3(.045f,1.22f,.64f), new Vector3(.156f,1.306f,1.125f), reach);
            Reach(Left,leftElbow,grip-WristToGrip,new Vector3(-1,-.38f,-.13f),ready);
            Bow.SetPositionAndRotation(leftElbow.TransformPoint(Palm) + rotation*WristToGrip,rotation);

            Vector3 top = BendLimb(bowTop, upperLimb, upperTip, 1, draw);
            Vector3 bottom = BendLimb(bowBottom, lowerLimb, lowerTip, -1, draw);
            Vector3 stringPoint = new Vector3(0,Shelf*ready,top.z - DrawTravel*draw);
            Cord(stringTop,top,stringPoint);
            Cord(stringBottom,bottom,stringPoint);
            arrowRest.localPosition = stringPoint;
            bool loaded = ready > .93f && release <= 0;
            if (arrowRest.gameObject.activeSelf != loaded) arrowRest.gameObject.SetActive(loaded);

            // The hand follows through behind the cheek while the cord snaps forward.
            var anchor = release > 0 ? new Vector3(0,Shelf,-.749f) : stringPoint;
            Vector3 hooked = Root.InverseTransformPoint(Bow.TransformPoint(anchor+HookToWrist));
            Vector3 recoil = new Vector3(.405f,1.444f,-.086f);
            Reach(Right,rightElbow,Vector3.Lerp(hooked,recoil,release),
                new Vector3(1,.49f*draw-.31f*release,-.85f),ready);
            drawHand.rotation = Quaternion.Slerp(rightElbow.rotation*Quaternion.Euler(90,0,0),rotation,ready);
        }

        private static Vector3 BendLimb(Transform inner, Transform outer, Transform tip, int side, float draw)
        {
            Vector3 axis = Vector3.up * side;
            Vector3 basePoint = axis * .19f;
            inner.localRotation = Quaternion.Euler(-side * (9 + 12 * draw), 0, 0);
            Vector3 bend = basePoint + inner.localRotation * axis * InnerLength;
            inner.localPosition = (basePoint + bend) * .5f;
            outer.localRotation = Quaternion.Euler(-side * (43 + 13 * draw), 0, 0);
            tip.localPosition = bend + outer.localRotation * axis * OuterLength;
            outer.localPosition = (bend + tip.localPosition) * .5f;
            tip.localRotation = outer.localRotation;
            return tip.localPosition;
        }

        internal Vector3 Muzzle => Bow != null ? Bow.TransformPoint(new Vector3(0,Shelf,.087f)) :
            crystal != null ? crystal.position : Root.position;
    }
}
