using System.Collections.Generic;
using UnityEngine;
using static CubeRift.HeroOutfits;

namespace CubeRift
{
    internal sealed partial class HeroRig
    {
        // Original materials are never edited. Keep at most one outfit per class in this scene.
        private readonly List<(MeshRenderer renderer, Material source, bool visible)> originals = new();
        private readonly List<(GameObject group, Mesh mesh)> ornaments = new();
        private Bounds headdress;
        private Material[] dyes;
        internal int OutfitId { get; private set; }

        internal void Dress(HeroClass hero, int id)
        {
            if (id == OutfitId) return;
            var model = Get(hero, id);
            if (originals.Count == 0)
                foreach (var r in Root.GetComponentsInChildren<MeshRenderer>(true))
                    originals.Add((r, r.sharedMaterial, r.enabled));

            ClearOutfit();
            OutfitId = model == null ? 0 : id;
            if (model != null) DyeMaterials(model);
            foreach (var item in originals)
            {
                var r = item.renderer;
                // Each replacement badge is mounted directly on Face. Retire only the
                // original badge, leaving the other jewels on the blade and helmet.
                bool badge = r.transform.parent != null && r.transform.parent.name == "Buckler" &&
                    (r.name == "Core" || r.name == "Sun" || r.name == "Jewel");
                r.enabled = item.visible && (model == null || (!badge && System.Array.IndexOf(model.Replaced,r.name) < 0));
                r.sharedMaterial = model == null ? item.source : Recolor(r.name,item.source);
            }
            if (model == null) return;

            // Bake static pieces together in joint space. Only the original skeleton animates them.
            var batches = new Dictionary<(Slot slot, Dye tone), List<CombineInstance>>();
            foreach (var part in model.Parts)
            {
                var key = (part.Pivot,part.Tone);
                if (!batches.TryGetValue(key,out var pieces))
                    batches.Add(key,pieces = new List<CombineInstance>());
                pieces.Add(new CombineInstance
                {
                    mesh = VoxelGeometry.Cube,
                    transform = Matrix4x4.TRS(part.LocalCenter,Quaternion.Euler(0,0,part.Angle),part.Size)
                });
            }
            foreach (var batch in batches)
            {
                Slot slot = batch.Key.slot;
                var pivot = Attachment(slot);
                var group = Joint(pivot, $"Outfit_{slot}_{batch.Key.tone}", Vector3.zero);
                if (slot == Slot.Upper || slot == Slot.Lower)
                {
                    // The animated tips use cube scale. Author the ornaments in metres.
                    var s = pivot.localScale;
                    group.localScale = new Vector3(1f/s.x,1f/s.y,1f/s.z);
                }
                var mesh = new Mesh { name = group.name };
                mesh.CombineMeshes(batch.Value.ToArray(),true,true);
                var filter = group.gameObject.AddComponent<MeshFilter>();
                filter.sharedMesh = mesh;
                ornaments.Add((group.gameObject, mesh));
                if (slot == Slot.Neck)
                {
                    if (headdress.size == Vector3.zero) headdress = mesh.bounds;
                    else headdress.Encapsulate(mesh.bounds);
                }
                var renderer = group.gameObject.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = dyes[(int)batch.Key.tone];
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }

        private Transform Attachment(Slot slot) => slot switch
        {
            Slot.Neck => Neck, Slot.Body => Spine, Slot.Cape => cloth[0], Slot.Middle => cloth[1], Slot.Hem => cloth[2],
            Slot.Sword => Sword, Slot.Shield => shield.Find("Buckler"), Slot.Quiver => quiver,
            Slot.Upper => upperTip, Slot.Lower => lowerTip, Slot.Staff => Staff, _ => Root
        };

        private void DyeMaterials(Outfit model)
        {
            dyes = new Material[model.Palette.Length];
            for (int i=0; i<dyes.Length; ++i)
            {
                Dye kind = (Dye)i;
                bool lit = kind == Dye.Glow;
                bool metal = kind == Dye.Plate || kind == Dye.Trim || kind == Dye.Steel;
                Material mat = dyes[i] = new Material(lit ? light : trim) { name = "Outfit " + kind };
                Color color = model.Palette[i];
                mat.SetColor("_BaseColor", color);
                mat.SetFloat("_Metallic", metal ? .36f : .03f);
                mat.SetFloat("_Smoothness", metal ? .48f : .19f);
                if (lit) mat.SetColor("_EmissionColor",color*.65f);
                else mat.DisableKeyword("_EMISSION");
            }
        }

        private Material Recolor(string part, Material source)
        {
            if (source == null || source == shadow || part.StartsWith("Cord") || part == "ArrowShaft")
                return source;
            if (source == light || source == accent) return dyes[(int)Dye.Glow];
            if (source == trim || part.StartsWith("QuiverArrow")) return dyes[(int)Dye.Trim];
            if (source == gloveLeather || part == "Finger" || part == "Knuckle" || part == "Thumb")
                return dyes[(int)Dye.Plate];
            if (part.StartsWith("Boot_") || part.StartsWith("Glove_")) return dyes[(int)Dye.Shade];
            if (part.StartsWith("MageHood") || part.StartsWith("ArcherHood")) return dyes[(int)Dye.Cloth];
            var role = part switch
            {
                "Torso" or "MageRobeSkirt" or "Scarf" or "HoodCrown" or "Fold" or "LeftArm" or "RightArm" => Dye.Cloth,
                "Cloth" or "Tail" or "Stole" or "Baldric" or "BowLower" or "BowUpper" => Dye.Lining,
                "Blade" or "BladeEdge" or "Helmet" or "Face" or "LeftLeg" or "RightLeg" => Dye.Steel,
                "Grip" or "BowGrip" or "Wrist" or "Belt" or "Sling" or "Mail" or "ThumbPad" or "Heel" => Dye.Shade,
                _ => Dye.Plate
            };
            return dyes[(int)role];
        }

        // Project the upper corners of the animated headpiece, including its rear edge.
        internal float CrownEdge(Camera camera)
        {
            if (OutfitId == 0) return 0f;
            float top = 0f;
            for (int i = 0; i < 4; i++)
            {
                Vector3 p = headdress.max;
                if ((i & 1) != 0) p.x = headdress.min.x;
                if ((i & 2) != 0) p.z = headdress.min.z;
                var projected = camera.WorldToViewportPoint(Neck.TransformPoint(p));
                if (projected.z > 0) top = Mathf.Max(top,projected.y);
            }
            return top;
        }

        private void ClearOutfit()
        {
            headdress = default;
            foreach (var item in ornaments)
            {
                if (item.mesh != null) Object.Destroy(item.mesh);
                if (item.group == null) continue;
                item.group.SetActive(false);
                Object.Destroy(item.group);
            }
            ornaments.Clear();
            if (dyes != null)
                foreach (var mat in dyes) if (mat != null) Object.Destroy(mat);
            dyes = null;
        }
    }
}
