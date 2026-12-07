using UnityEngine;

namespace CubeRift
{
    /// <summary>Lightweight runtime decoration for the flanker rig; creates renderers only.</summary>
    public static class FlankerVisual
    {
        private const string DecorRootName = "FlankerDecor";

        public static void Build(Transform visualRoot, Material body, Material armor, Material glow)
        {
            if (visualRoot == null || visualRoot.Find(DecorRootName) != null) return;

            SlimExisting(visualRoot.Find("Torso"), new Vector3(0.78f, 0.92f, 0.8f));
            SlimExisting(visualRoot.Find("Head"), new Vector3(0.9f, 0.9f, 0.9f));
            SlimExisting(visualRoot.Find("LeftArmPivot/LeftArm"), new Vector3(0.82f, 0.9f, 0.85f));
            SlimExisting(visualRoot.Find("RightArmPivot/RightArm"), new Vector3(0.82f, 0.9f, 0.85f));
            SlimExisting(visualRoot.Find("LeftLegPivot/LeftLeg"), new Vector3(0.82f, 0.9f, 0.82f));
            SlimExisting(visualRoot.Find("RightLegPivot/RightLeg"), new Vector3(0.82f, 0.9f, 0.82f));

            Transform decor = Pivot(DecorRootName, visualRoot, Vector3.zero);
            BuildLightArmor(decor, body, armor, glow);
            BuildScarfAndFins(decor, body, armor, glow);

            Transform leftArm = visualRoot.Find("LeftArmPivot");
            Transform rightArm = visualRoot.Find("RightArmPivot");
            if (leftArm != null) BuildBlade("FlankerLeftBlade", leftArm, -1, body, armor, glow);

            Transform existingRightBlade = rightArm != null ? rightArm.Find("OrcCleaver") : null;
            if (existingRightBlade != null)
            {
                existingRightBlade.localScale = Vector3.Scale(existingRightBlade.localScale,
                    new Vector3(0.62f, 0.76f, 0.72f));
                foreach (MeshRenderer meshRenderer in existingRightBlade.GetComponentsInChildren<MeshRenderer>(true))
                    meshRenderer.sharedMaterial = meshRenderer.name == "Guard" ? body : armor;
                Cube("FlankerRightBladeRune", existingRightBlade,
                    new Vector3(0f, -0.52f, 0.075f), new Vector3(0.045f, 0.72f, 0.025f), glow);
            }
            else if (rightArm != null)
            {
                BuildBlade("FlankerRightBlade", rightArm, 1, body, armor, glow);
            }
        }

        private static void BuildLightArmor(Transform parent, Material body, Material armor, Material glow)
        {
            Cube("FlankerChestPlate", parent, new Vector3(0f, 1.36f, 0.32f),
                new Vector3(0.52f, 0.42f, 0.08f), armor);
            Cube("FlankerChestInset", parent, new Vector3(0f, 1.38f, 0.37f),
                new Vector3(0.3f, 0.25f, 0.035f), body);
            GameObject chestRune = Cube("FlankerChestRune", parent, new Vector3(0f, 1.4f, 0.395f),
                new Vector3(0.09f, 0.19f, 0.025f), glow);
            chestRune.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);

            for (int side = -1; side <= 1; side += 2)
            {
                GameObject shoulder = Cube($"FlankerShoulder_{side}", parent,
                    new Vector3(side * 0.43f, 1.53f, 0f), new Vector3(0.3f, 0.12f, 0.36f), armor);
                shoulder.transform.localRotation = Quaternion.Euler(0f, 0f, side * -9f);
            }

            Cube("FlankerHood", parent, new Vector3(0f, 2.04f, -0.025f),
                new Vector3(0.56f, 0.14f, 0.52f), armor);
            Cube("FlankerVisor", parent, new Vector3(0f, 1.96f, 0.3f),
                new Vector3(0.4f, 0.075f, 0.055f), glow);
            Cube("FlankerBelt", parent, new Vector3(0f, 1.02f, 0f),
                new Vector3(0.57f, 0.1f, 0.39f), body);
        }

        private static void BuildScarfAndFins(Transform parent, Material body, Material armor, Material glow)
        {
            Cube("FlankerScarfCollar", parent, new Vector3(0f, 1.7f, -0.2f),
                new Vector3(0.54f, 0.11f, 0.34f), body);
            Cube("FlankerScarfPin", parent, new Vector3(-0.2f, 1.69f, 0.02f),
                new Vector3(0.1f, 0.1f, 0.08f), glow);

            for (int side = -1; side <= 1; side += 2)
            {
                GameObject scarfTail = Cube($"FlankerScarfTail_{side}", parent,
                    new Vector3(side * 0.13f, 1.43f, -0.39f), new Vector3(0.11f, 0.44f, 0.07f), body);
                scarfTail.transform.localRotation = Quaternion.Euler(18f, 0f, side * 8f);

                GameObject fin = Cube($"FlankerBackFin_{side}", parent,
                    new Vector3(side * 0.36f, 1.44f, -0.34f), new Vector3(0.1f, 0.38f, 0.22f), armor);
                fin.transform.localRotation = Quaternion.Euler(-18f, 0f, side * -24f);
                Cube($"FlankerFinTip_{side}", fin.transform, new Vector3(0f, 0.38f, 0f),
                    new Vector3(0.65f, 0.28f, 0.7f), glow);
            }
        }

        private static void BuildBlade(string name, Transform arm, int side,
            Material body, Material armor, Material glow)
        {
            Transform blade = Pivot(name, arm, new Vector3(0f, -0.52f, 0.14f));
            blade.localRotation = Quaternion.Euler(0f, 0f, side * 8f);
            Cube("BladeGrip", blade, new Vector3(0f, 0.06f, 0f),
                new Vector3(0.1f, 0.2f, 0.1f), body);
            Cube("BladeGuard", blade, new Vector3(0f, -0.06f, 0f),
                new Vector3(0.36f, 0.075f, 0.13f), body);
            Cube("Blade", blade, new Vector3(0f, -0.39f, 0f),
                new Vector3(0.13f, 0.68f, 0.085f), armor);
            Cube("BladeTip", blade, new Vector3(0f, -0.76f, 0f),
                new Vector3(0.09f, 0.14f, 0.065f), armor);
            Cube("BladeEdge", blade, new Vector3(side * 0.055f, -0.39f, 0.05f),
                new Vector3(0.025f, 0.59f, 0.025f), glow);
        }

        private static void SlimExisting(Transform target, Vector3 multiplier)
        {
            if (target != null) target.localScale = Vector3.Scale(target.localScale, multiplier);
        }

        private static Transform Pivot(string name, Transform parent, Vector3 localPosition)
        {
            Transform pivot = new GameObject(name).transform;
            pivot.SetParent(parent, false);
            pivot.localPosition = localPosition;
            return pivot;
        }

        private static GameObject Cube(string name, Transform parent, Vector3 localPosition,
            Vector3 localScale, Material material)
        {
            GameObject cube = new GameObject(name);
            cube.transform.SetParent(parent, false);
            cube.transform.localPosition = localPosition;
            cube.transform.localScale = localScale;
            cube.AddComponent<MeshFilter>().sharedMesh = VoxelGeometry.Cube;
            cube.AddComponent<MeshRenderer>().sharedMaterial = material;
            return cube;
        }
    }
}
