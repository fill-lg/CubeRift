using UnityEngine;

namespace CubeRift
{
    internal enum MarketStation { None, Merchant, Forge, Camp }

    // Room-owned market props. The run owns materials and the save owns rewards.
    public sealed class RiftMarket : MonoBehaviour
    {
        private GameFlow flow;
        private Transform player, vendor, head, lantern, chest, lid, coin;
        private float age, opening;

        // Use the working edges, not the NPC pivot. Keep a clear lane between the stalls.
        private const float Reach = 2.1f;
        private Transform counterEdge, anvilEdge;

        internal MarketStation NearestStation
        {
            get
            {
                if (player == null || !isActiveAndEnabled) return MarketStation.None;
                float counter = DistanceSquared(counterEdge);
                float forge = DistanceSquared(anvilEdge);
                float camp = flow.RoomEvent?.CampDistanceSquared ?? float.PositiveInfinity;
                float closest = Mathf.Min(counter, forge);
                if (camp <= 2.55f * 2.55f && (camp <= closest || closest > Reach * Reach))
                    return MarketStation.Camp;
                if (closest > Reach * Reach) return MarketStation.None;
                return counter <= forge ? MarketStation.Merchant : MarketStation.Forge;
            }
        }

        private float DistanceSquared(Transform edge)
        {
            if (edge == null || !edge.gameObject.activeInHierarchy) return float.PositiveInfinity;
            Vector3 offset = player.position - edge.position;
            return offset.x * offset.x + offset.z * offset.z;
        }

        internal static Transform Part(Transform parent, string name, Vector3 position, Vector3 size, Material material)
        {
            var obj = new GameObject(name);
            obj.transform.SetParent(parent,false);
            obj.transform.localPosition = position;
            obj.transform.localScale = size;
            obj.AddComponent<MeshFilter>().sharedMesh = VoxelGeometry.Cube;
            obj.AddComponent<MeshRenderer>().sharedMaterial = material;
            return obj.transform;
        }

        internal static Transform Joint(Transform parent, string name, Vector3 position)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent,false);
            t.localPosition = position;
            return t;
        }

        internal void Build(GameFlow owner, Transform hero, Material ink, Material robe, Material gold, Material light, Material crimson)
        {
            flow = owner;
            player = hero;
            vendor = Joint(transform,"Merchant",new Vector3(3.55f,.08f,-8.7f));
            head = Joint(vendor,"Hood",Vector3.up*1.72f);
            Part(vendor,"Cloak",new Vector3(0,.78f,0),new Vector3(.9f,1.42f,.68f),robe);
            Part(vendor,"Collar",new Vector3(0,1.35f,0),new Vector3(1.07f,.17f,.8f),gold);
            Part(head,"Cowl",Vector3.zero,new Vector3(.94f,.87f,.88f),robe);
            Part(head,"Mask",new Vector3(0,-.04f,.43f),new Vector3(.77f,.56f,.08f),ink);
            Part(head,"Brim",new Vector3(0,.31f,.08f),new Vector3(1.12f,.15f,1.1f),ink);
            foreach (int side in new[]{-1,1})
            {
                Part(head,"Eye",new Vector3(side*.16f,.02f,.49f),new Vector3(.094f,.13f,.04f),light);
                Part(vendor,"Sleeve",new Vector3(side*.55f,1.04f,.27f),new Vector3(.29f,.49f,.41f),robe);
            }
            counterEdge = Joint(vendor,"CounterEdge",Vector3.forward * 1.19f);
            Part(vendor,"Counter",new Vector3(0,.44f,.83f),new Vector3(1.84f,.88f,.72f),ink);
            Part(vendor,"Inlay",new Vector3(0,.79f,.84f),new Vector3(1.91f,.07f,.75f),gold);
            for (int i=0;i<3;i++)
            {
                Part(vendor,"Potion",new Vector3(i*.31f-.3f,1f,.86f),new Vector3(.21f,.24f,.21f),light);
                Part(vendor,"Stopper",new Vector3(i*.31f-.3f,1.16f,.86f),new Vector3(.105f,.09f,.105f),gold);
            }
            lantern = Part(vendor,"Beacon",Vector3.up*2.7f,Vector3.one*.32f,gold);
            stallBlock = Block(vendor, new Vector3(0,.66f,.42f), new Vector3(1.84f,1.32f,1.56f));
            if (flow.RoomInLocation == 1)
            {
                var altar = Joint(transform,"Altar",new Vector3(-3.55f,.08f,-8.7f));
                altarBlock = Block(altar, Vector3.up*.75f,new Vector3(1.7f,1.5f,1.1f));
                Part(altar,"Base",Vector3.up*.19f,new Vector3(1.8f,.38f,1.15f),ink);
                Part(altar,"Basin",Vector3.up*.51f,new Vector3(1.3f,.26f,.89f),gold);
                Part(altar,"Stone",Vector3.up*.66f,new Vector3(1.5f,.2f,1f),ink);
                foreach (int side in new[]{-1,1})
                {
                    Part(altar,"Spire",new Vector3(.69f*side,1f,0),new Vector3(.3f,1.39f,.48f),ink);
                    Part(altar,"Seal",new Vector3(.69f*side,1.45f,0),new Vector3(.33f,.1f,.51f),gold);
                }
                heart = Part(altar,"Heart",Vector3.up*1.5f,Vector3.one*.58f,crimson);
                return;
            }
            if (flow.RoomInLocation == 3)
            {
                var forge = Joint(transform, "Forge", new Vector3(-3.55f,.08f,-8.7f));
                anvilEdge = Joint(forge,"AnvilEdge",Vector3.forward * .60f);
                forgeBlock = Block(forge, Vector3.up*.62f, new Vector3(1.7f,1.24f,1.2f));
                Part(forge,"Plinth",Vector3.up*.32f,new Vector3(1.56f,.64f,1.2f),ink);
                Part(forge,"Rim",Vector3.up*.68f,new Vector3(1.62f,.1f,1.22f),gold);
                Part(forge,"Stand",Vector3.up*.89f,new Vector3(.69f,.33f,.71f),robe);
                Part(forge,"Anvil",Vector3.up*1.17f,new Vector3(1.65f,.29f,.87f),ink);
                ember = Part(forge,"Ember",Vector3.up*1.84f,Vector3.one*.46f,gold);
                if (flow.Progression.LastForgeDepth >= flow.RoomDepth)
                    ember.gameObject.SetActive(false);
                else if (!GameSettings.Current.ReducedFlashes)
                {
                    sparks = new Transform[10];
                    for (int i = 0; i < sparks.Length; ++i)
                        sparks[i] = Part(forge,"Spark",Vector3.zero,Vector3.zero,gold);
                }
                return;
            }
            if (flow.RoomInLocation != 2) return;
            chest = Joint(transform,"Treasury",new Vector3(-3.55f,.08f,-8.7f));
            chestBlock = Block(chest, Vector3.up*.55f, new Vector3(1.7f,1.1f,1.1f));
            Part(chest,"Coffer",Vector3.up*.39f,new Vector3(1.7f,.78f,1.1f),ink);
            lid = Joint(chest,"Hinge",new Vector3(0,.79f,-.55f));
            Part(lid,"Lid",new Vector3(0,.18f,.55f),new Vector3(1.7f,.36f,1.1f),robe);
            foreach (int side in new[]{-1,1})
            {
                Part(chest,"Band",new Vector3(side*.62f,.39f,0),new Vector3(.14f,.79f,1.14f),gold);
                Part(lid,"Band",new Vector3(side*.62f,.18f,.55f),new Vector3(.14f,.38f,1.14f),gold);
            }
            Part(lid,"Clasp",new Vector3(0,.02f,1.13f),new Vector3(.32f,.38f,.1f),gold);
            coinMaterial = gold;
            coin = Part(chest,"Reward",Vector3.up*1.7f,Vector3.one*.43f,gold);
            opening = flow.Progression.LastChestDepth == flow.RoomDepth ? 1f : 0f;
        }

        private Material coinMaterial;
        private Transform[] rewardCoins;
        private float coinTime;

        // Only a new payout starts the short arc. Opening an old save just raises the lid.
        private void ScatterReward()
        {
            rewardCoins = new Transform[6];
            for (int i=0; i<rewardCoins.Length; i++)
                rewardCoins[i] = Part(chest,"Coin",Vector3.zero,Vector3.zero,coinMaterial);
        }

        private void AnimateReward()
        {
            if (rewardCoins == null) return;
            coinTime += Time.deltaTime;
            if (coinTime >= 1.1f || GameSettings.Current.ReducedFlashes)
            {
                foreach (var piece in rewardCoins) Destroy(piece.gameObject);
                rewardCoins = null;
                return;
            }
            Vector3 destination = chest.InverseTransformPoint(player.position + Vector3.up*1.15f);
            for (int i=0; i<rewardCoins.Length; i++)
            {
                float t = Mathf.Clamp01((coinTime - .15f - .04f*i)/.73f);
                float rise = 4f*t*(1f-t);
                var piece = rewardCoins[i];
                float side = (i%2 == 0 ? 1f : -1f)*(.38f + .35f*(i/2));
                Vector3 arc = new Vector3(side, 1.8f - .25f*(i/2), .17f*(i%3));
                piece.localPosition = Vector3.Lerp(Vector3.up*.89f, destination,t*t) + rise*arc;
                piece.localRotation = Quaternion.Euler(12, 365f*t+i*24f, 45);
                piece.localScale = new Vector3(.2f,.2f,.085f) * Mathf.Clamp01(rise*2);
            }
        }

        private BoxCollider stallBlock, chestBlock, forgeBlock;
        private Transform ember, heart;
        private BoxCollider altarBlock;
        private Transform[] sparks;
        private float forgeTime;

        private void UpdateForge()
        {
            if (!ember.gameObject.activeSelf) return;
            if (flow.Progression.LastForgeDepth < flow.RoomDepth)
            {
                ember.localRotation = Quaternion.Euler(35,age*75,45);
                ember.localPosition = Vector3.up*(1.9f+.08f*Mathf.Sin(age*3));
                return;
            }

            // Collapse into the anvil, then scatter a single fan of cooling fragments.
            forgeTime += Time.deltaTime;
            float drop = Mathf.Clamp01(forgeTime / .17f);
            ember.localPosition = Vector3.up * Mathf.Lerp(1.9f,1.32f,drop*drop);
            ember.localScale = Vector3.one * (.46f * (1f - drop*drop));
            if (drop < 1f) return;
            float t = Mathf.Clamp01((forgeTime - .17f) / .64f);
            if (GameSettings.Current.ReducedFlashes || sparks == null) t = 1f;
            if (sparks != null)
            {
                for (int i = 0; i < sparks.Length; ++i)
                {
                    float angle = 2f * Mathf.PI * i / sparks.Length;
                    float radius = (.85f + .24f * (i % 3)) * t;
                    float y = 1.34f + (3.4f + .5f * (i % 3)) * t - 4.6f * t * t;
                    sparks[i].localPosition = new Vector3(Mathf.Cos(angle)*radius,y,Mathf.Sin(angle)*radius);
                    sparks[i].localRotation = Quaternion.Euler(t*360f,i*36f,t*220f);
                    sparks[i].localScale = new Vector3(.085f,.19f,.085f) * (1f-t);
                    if (t >= 1f) sparks[i].gameObject.SetActive(false);
                }
            }
            if (t >= 1f) ember.gameObject.SetActive(false);
        }

        private static BoxCollider Block(Transform root, Vector3 center, Vector3 size)
        {
            var box = root.gameObject.AddComponent<BoxCollider>();
            box.enabled = false;
            box.center = center;
            box.size = size;
            return box;
        }

        private void Update()
        {
            if (flow.State != GameState.RiftOpen) return;
            age += Time.deltaTime;
            Vector3 look = player.position - vendor.position;
            look.y = 0;
            // A room may clear with the player standing inside the new stall.
            if (!stallBlock.enabled && look.sqrMagnitude > 5f) stallBlock.enabled = true;
            if (look.sqrMagnitude > .1f) head.rotation = Quaternion.LookRotation(look);
            lantern.localRotation = Quaternion.Euler(35,age*60,45);
            lantern.localPosition = Vector3.up*(2.68f+.08f*Mathf.Sin(age*3));
            if (altarBlock != null)
            {
                var distance = player.position - altarBlock.transform.position;
                distance.y = 0;
                if (!altarBlock.enabled && distance.sqrMagnitude > 4f) altarBlock.enabled = true;
                heart.gameObject.SetActive(flow.Progression.LastAltarDepth < flow.RoomDepth);
                heart.localRotation = Quaternion.Euler(35,age*40,45);
                heart.localPosition = Vector3.up*((flow.ConfirmOffering ? 1.87f : 1.45f)+.065f*Mathf.Sin(age*3));
            }
            if (forgeBlock != null)
            {
                Vector3 delta = player.position - forgeBlock.transform.position;
                delta.y = 0;
                if (!forgeBlock.enabled && delta.sqrMagnitude > 4f) forgeBlock.enabled = true;
                UpdateForge();
            }
            if (chest == null) return;
            Vector3 offset = player.position - chest.position;
            offset.y = 0;
            if (!chestBlock.enabled && offset.sqrMagnitude > 4f) chestBlock.enabled = true;
            if (offset.sqrMagnitude < 2.25f && flow.Progression.LastChestDepth < flow.RoomDepth)
            {
                int award = flow.CollectTreasury();
                if (award > 0 && !GameSettings.Current.ReducedFlashes) ScatterReward();
            }
            AnimateReward();
            if (flow.Progression.LastChestDepth == flow.RoomDepth)
                opening = Mathf.Min(1f, opening + Time.deltaTime*2.3f);
            lid.localRotation = Quaternion.Euler(-105f*Mathf.SmoothStep(0,1,opening),0,0);
            coin.localPosition = Vector3.up*(1.72f + .1f*Mathf.Sin(age*3) + opening*1.2f);
            coin.localScale = Vector3.one*(.43f*(1f-opening));
            coin.localRotation = Quaternion.Euler(35,age*100,45);
        }
    }
}
