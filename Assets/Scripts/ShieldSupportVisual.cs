using UnityEngine;

namespace CubeRift
{
    /// <summary>Adds a compact shield-projector silhouette without replacing the base actor or its materials.</summary>
    public static class ShieldSupportVisual
    {
        private const string DecorRootName = "ShieldSupportDecor";

        public static void Build(Transform visualRoot, Material body, Material armor, Material glow)
        {
            if (visualRoot == null || visualRoot.Find(DecorRootName) != null) return;

            Transform decor = Pivot(DecorRootName, visualRoot, Vector3.zero);
            BuildShoulders(decor, armor, glow);

            Transform torso = visualRoot.Find("Torso");
            Transform projectorParent = torso != null ? torso : decor;
            Vector3 projectorOffset = torso != null ? Vector3.zero : Vector3.up * 1.2f;
            Transform projector = Pivot("ShieldProjector", projectorParent, projectorOffset);
            BuildProjector(projector, body, armor, glow);

            Transform head = visualRoot.Find("Head");
            Transform antennaParent = head != null ? head : decor;
            Vector3 antennaOffset = head != null ? Vector3.zero : Vector3.up * 2.05f;
            Transform antenna = Pivot("SupportAntenna", antennaParent, antennaOffset);
            BuildAntenna(antenna, armor, glow);
        }

        private static void BuildShoulders(Transform parent, Material armor, Material glow)
        {
            Transform shoulders = Pivot("SupportPauldrons", parent, Vector3.zero);
            for (int side = -1; side <= 1; side += 2)
            {
                GameObject plate = Cube($"SupportPauldron_{side}", shoulders,
                    new Vector3(side * 0.61f, 1.52f, -0.02f), new Vector3(0.52f, 0.24f, 0.64f), armor);
                plate.transform.localRotation = Quaternion.Euler(0f, 0f, side * -7f);
                Cube($"PauldronTop_{side}", shoulders, new Vector3(side * 0.61f, 1.67f, -0.02f),
                    new Vector3(0.42f, 0.09f, 0.54f), armor);
                GameObject outer = Cube($"PauldronOuter_{side}", shoulders,
                    new Vector3(side * 0.86f, 1.4f, -0.02f), new Vector3(0.13f, 0.34f, 0.46f), armor);
                outer.transform.localRotation = Quaternion.Euler(0f, 0f, side * -10f);
                GameObject node = Cube($"PauldronGlow_{side}", shoulders,
                    new Vector3(side * 0.62f, 1.78f, 0.08f), new Vector3(0.13f, 0.18f, 0.13f), glow);
                node.transform.localRotation = Quaternion.Euler(12f, 45f, side * 12f);
            }
        }

        private static void BuildProjector(Transform parent, Material body, Material armor, Material glow)
        {
            Cube("ProjectorHousing", parent, new Vector3(0f, 0.02f, -0.42f),
                new Vector3(0.6f, 0.72f, 0.2f), body);
            Cube("ProjectorBackplate", parent, new Vector3(0f, 0.02f, -0.535f),
                new Vector3(0.48f, 0.58f, 0.07f), armor);
            Cube("ProjectorTop", parent, new Vector3(0f, 0.39f, -0.46f),
                new Vector3(0.66f, 0.09f, 0.25f), armor);
            Cube("ProjectorBottom", parent, new Vector3(0f, -0.35f, -0.46f),
                new Vector3(0.66f, 0.09f, 0.25f), armor);
            for (int side = -1; side <= 1; side += 2)
            {
                Cube($"ProjectorRail_{side}", parent, new Vector3(side * 0.29f, 0.02f, -0.49f),
                    new Vector3(0.08f, 0.64f, 0.16f), armor);
                GameObject prong = Cube($"ProjectorProng_{side}", parent,
                    new Vector3(side * 0.23f, 0.02f, -0.61f), new Vector3(0.09f, 0.42f, 0.1f), glow);
                prong.transform.localRotation = Quaternion.Euler(0f, 0f, side * -8f);
            }

            GameObject core = Cube("ShieldProjectorCore", parent, new Vector3(0f, 0.02f, -0.61f),
                new Vector3(0.27f, 0.38f, 0.12f), glow);
            core.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            Cube("ProjectorFocus", parent, new Vector3(0f, 0.02f, -0.7f),
                new Vector3(0.12f, 0.2f, 0.08f), glow);
        }

        private static void BuildAntenna(Transform parent, Material armor, Material glow)
        {
            GameObject mast = Cube("AntennaMast", parent, new Vector3(0.25f, 0.47f, -0.12f),
                new Vector3(0.065f, 0.5f, 0.065f), armor);
            mast.transform.localRotation = Quaternion.Euler(0f, 0f, -8f);
            Cube("AntennaBase", parent, new Vector3(0.22f, 0.22f, -0.12f),
                new Vector3(0.17f, 0.12f, 0.16f), armor);
            GameObject tip = Cube("AntennaTip", parent, new Vector3(0.285f, 0.75f, -0.12f),
                new Vector3(0.15f, 0.15f, 0.15f), glow);
            tip.transform.localRotation = Quaternion.Euler(18f, 45f, 18f);
            Cube("AntennaCrossbar", parent, new Vector3(0.27f, 0.61f, -0.12f),
                new Vector3(0.28f, 0.055f, 0.055f), armor);
            Cube("AntennaReceiver", parent, new Vector3(0.13f, 0.61f, -0.12f),
                new Vector3(0.07f, 0.11f, 0.07f), glow);
        }

        private static Transform Pivot(string name, Transform parent, Vector3 localPosition)
        {
            Transform pivot = new GameObject(name).transform;
            pivot.SetParent(parent, false);
            pivot.localPosition = localPosition;
            return pivot;
        }

        private static GameObject Cube(string name, Transform parent, Vector3 localPosition, Vector3 scale, Material material)
        {
            GameObject cube = new GameObject(name);
            cube.transform.SetParent(parent, false);
            cube.transform.localPosition = localPosition;
            cube.transform.localScale = scale;
            cube.AddComponent<MeshFilter>().sharedMesh = VoxelGeometry.Cube;
            cube.AddComponent<MeshRenderer>().sharedMaterial = material;
            return cube;
        }
    }
}
