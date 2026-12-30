using UnityEngine;

namespace CubeRift
{
    // One unscaled frame for both the authored character and existing serialized scenes.
    // The quiver accessories in the Sculta files already include the inclination.
    public static class ArcherQuiver
    {
        public static readonly Vector3 Centre = new Vector3(.25f,1.15f,-.55f);
        public static readonly Quaternion Inclination = Quaternion.Euler(0,0,-16f);
        public static readonly Vector3 Size = new Vector3(.32f,.9f,.28f);
        public static readonly Vector3 Shaft = new Vector3(.035f,.65f,.035f);

        public static Vector3 Slot(int index)
        {
            float lift = index % 2 == 0 ? .047f : .103f;
            float depth = index % 2 == 0 ? -.08f : -.046f;
            return new Vector3((index-1.5f)*.068f,Size.y*.5f+lift+index*.014f,depth);
        }
    }
}
