using UnityEngine;

namespace CubeRift
{
    internal sealed partial class HeroRig
    {
        private Material gloveLeather;
        private Mesh mainFingers, shieldFingers;
        private Transform castingHand, castingThumb;
        private Transform[] fingers, tips;

        private void FitWrist(Transform elbow, string suffix)
        {
            Transform guard = elbow.Find("Bracer_" + suffix);
            guard.localPosition = Vector3.down*.148f;
            guard.localScale = new Vector3(.23f,.27f,.24f);
            elbow.Find("Cuff").localScale = new Vector3(.247f,.045f,.255f);
            Block(elbow,"Wrist",dark,Vector3.down*.307f,new Vector3(.167f,.146f,.175f));
        }

        private void FitHands()
        {
            gloveLeather = new Material(dark) { name = Sword ? "Gauntlet" : "SpellGlove" };
            gloveLeather.SetColor("_BaseColor", Sword
                ? new Color(.26f,.345f,.45f) : new Color(.36f,.28f,.545f));
            var right = rightElbow.Find("Glove_1");
            var left = leftElbow.Find("Glove_-1");
            if (Sword)
            {
                mainFingers = CloseHand(Sword,right,1);
                shieldFingers = CloseHand(shield,left,-1);
            }
            else
            {
                mainFingers = CloseHand(Staff,right,1);
                FitCastingHand(left);
            }
        }

        // Coordinates in a hand around a vertical handle. +Y is the index end,
        // +Z is the far side of the handle. Mirror X for the left hand.
        private Mesh CloseHand(Transform grip, Transform palm, int side)
        {
            float radius = grip.Find("Grip").localScale.x*.5f;
            if (grip == Sword)
            {
                // The blade extends along -Y. Index finger nearest the guard.
                grip = Joint(Sword,"SwordHand",Vector3.zero);
                grip.localRotation = Quaternion.Euler(180,0,0);
            }
            palm.SetParent(grip,false);
            palm.localPosition = new Vector3(side*.037f,0,-radius-.052f);
            palm.localRotation = Quaternion.identity;
            palm.localScale = new Vector3(.152f,.19f,.113f);
            Block(grip,"ThumbPad",dark,new Vector3(-side*(radius+.016f),.034f,-radius-.026f),
                new Vector3(.105f,.122f,.095f),side*15);
            Block(grip,"Thumb",gloveLeather,new Vector3(-side*(radius+.060f),.044f,.017f),
                new Vector3(.064f,.07f,2*radius+.076f)).localRotation = Quaternion.Euler(24,-side*9,0);
            // The closed fingers never move relative to one another. Bake the
            // twelve bevelled blocks once so each hand adds just one finger mesh.
            var segments = new CombineInstance[12];
            int next = 0;
            void Segment(Vector3 center, Vector3 size, Quaternion rotation)
            {
                segments[next++] = new CombineInstance
                {
                    mesh = VoxelGeometry.Cube,
                    transform = Matrix4x4.TRS(center,rotation,size)
                };
            }
            for (int i=0; i<4; ++i)
            {
                // The middle knuckle leads, the ring finger and pinky step
                // back. Keep the glove closed around the near edge as well.
                float y = .081f-.054f*i;
                float width = i==3 ? .042f : .048f;
                float x = radius + (i==1 ? .039f : i==3 ? .026f : .031f);
                float z = radius + (i==1 ? .038f : i==3 ? .017f : .027f);
                float tip = radius+.018f;
                float shorten = i==3 ? .028f : i==2 ? .009f : 0;
                Segment(new Vector3(side*x,y,(z-radius-.062f)*.5f),
                    new Vector3(.066f,width,z+radius+.084f),Quaternion.identity);
                Segment(new Vector3(side*(x-tip+shorten)*.5f,y,z),
                    new Vector3(x+tip+.039f-shorten,width*.94f,.054f),Quaternion.Euler(0,0,side*(2.5f-i*1.6f)));
                Segment(new Vector3(-side*tip,y,z-.038f+shorten*.5f),
                    new Vector3(.05f,width*.94f,.11f-shorten),Quaternion.Euler(0,side*(3+i*8),0));
            }
            var mesh = new Mesh { name = "Closed fingers" };
            mesh.CombineMeshes(segments);
            mesh.UploadMeshData(!VoxelGeometry.InspectSurfaces);
            Block(grip,"ClosedFingers",gloveLeather,Vector3.zero,Vector3.one)
                .GetComponent<MeshFilter>().sharedMesh = mesh;
            return mesh;
        }

        private void FitCastingHand(Transform palm)
        {
            castingHand = Joint(leftElbow,"CastingHand",Palm);
            palm.SetParent(castingHand,false);
            palm.localPosition = Vector3.forward*.071f;
            palm.localScale = new Vector3(.107f,.205f,.172f);
            palm.localRotation = Quaternion.identity;
            castingThumb = Joint(castingHand,"ThumbPivot",new Vector3(.039f,.071f,.04f));
            Block(castingThumb,"ThumbPad",dark,new Vector3(0,0,.043f),new Vector3(.082f,.081f,.103f));
            Block(castingThumb,"Thumb",gloveLeather,new Vector3(0,0,.118f),new Vector3(.066f,.071f,.079f));
            fingers = new Transform[4];
            tips = new Transform[4];
            for (int i=0; i<4; ++i)
            {
                fingers[i] = Joint(castingHand,"FingerRoot",new Vector3(0,.084f-i*.056f,.128f));
                float length = i==1 ? .102f : i==3 ? .071f : .09f;
                float width = i==3 ? .043f : .05f;
                Block(fingers[i],"Knuckle",gloveLeather,Vector3.forward*(length*.5f),
                    new Vector3(.065f,width,length+.024f));
                tips[i] = Joint(fingers[i],"TipJoint",Vector3.forward*length);
                Block(tips[i],"Finger",gloveLeather,Vector3.forward*(length*.38f),
                    new Vector3(.055f,width*.95f,length*.88f));
            }
        }

        private void PoseCastingHand(float weight, float cast)
        {
            // The off hand uncurls on the wind-up. The palm faces forward
            // on release and follows the arm back to a loose resting pose.
            var rest = leftElbow.rotation * Quaternion.Euler(90,0,0);
            var open = Root.rotation * Quaternion.LookRotation(new Vector3(-.25f,1,.38f),Vector3.right);
            castingHand.rotation = Quaternion.Slerp(rest,open,cast*.84f);
            castingThumb.localRotation = Quaternion.Euler(-28-25*weight,41-12*weight,0);
            for (int i=0; i<4; ++i)
            {
                float spread = (i-1.42f)*(2+10*weight);
                fingers[i].localRotation = Quaternion.Euler(spread,Mathf.Lerp(22+6*i,2,weight),0);
                tips[i].localRotation = Quaternion.Euler(0,Mathf.Lerp(53+3*i,8,weight),0);
            }
        }
    }
}
