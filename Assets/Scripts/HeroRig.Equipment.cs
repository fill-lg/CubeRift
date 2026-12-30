using UnityEngine;

namespace CubeRift
{
    internal sealed partial class HeroRig
    {
        private Material light, shadow;
        internal void ReleaseResources()
        {
            ClearOutfit();
            if (light != null) Object.Destroy(light);
            if (shadow != null) Object.Destroy(shadow);
            if (gloveLeather != null) Object.Destroy(gloveLeather);
            if (mainFingers != null) Object.Destroy(mainFingers);
            if (shieldFingers != null) Object.Destroy(shieldFingers);
        }

        private void FitEquipment(HeroClass hero)
        {
            // The same leg meshes are shared by all three class templates.
            // Seat the greave inside the boot, with a solid heel behind it.
            FitBoot(Root.Find("LeftLegPivot"), "Left", "Boot_-1");
            FitBoot(Root.Find("RightLegPivot"), "Right", "Boot_1");
            Transform head = Neck.Find("Head");
            Transform torso = Spine.Find("Torso");
            Transform helm = VoxelGeometry.FitAttachments(head);
            Transform chest = VoxelGeometry.FitAttachments(torso);
            var cloth = torso.GetComponent<Renderer>().sharedMaterial;
            var plate = Spine.Find("Pauldron_1").GetComponent<Renderer>().sharedMaterial;
            shadow = new Material(dark) { name = hero+"Visor" };
            shadow.SetColor("_BaseColor", new Color(.05f,.095f,.16f));
            shadow.DisableKeyword("_EMISSION");
            light = new Material(accent) { name = hero+"Inlay" };
            Color tint = hero == HeroClass.Archer ? new Color(.34f,1f,.68f) :
                hero == HeroClass.Mage ? new Color(.52f,.89f,1f) : new Color(.36f,.91f,1f);
            light.SetColor("_BaseColor",tint);
            light.EnableKeyword("_EMISSION");
            light.SetColor("_EmissionColor",tint*.69f);

            head.GetComponent<Renderer>().sharedMaterial = shadow;
            foreach (string part in new []{"EyeL","EyeR"})
            {
                var eye = Neck.Find(part);
                if (eye == null) continue;
                eye.localScale = new Vector3(.112f,.066f,.032f);
                eye.GetComponent<Renderer>().sharedMaterial = light;
            }
            if (helm != null) helm.gameObject.SetActive(hero == HeroClass.Warrior);
            if (chest != null)
            {
                var gem = chest.Find("ChestEmblem");
                if (gem != null)
                {
                    gem.localScale = Vector3.one*.124f;
                    gem.localRotation = Quaternion.Euler(0,0,45);
                    gem.GetComponent<Renderer>().sharedMaterial = light;
                }
                if (hero == HeroClass.Archer) chest.gameObject.SetActive(false);
            }
            switch (hero)
            {
                case HeroClass.Warrior:
                    FitVisor(plate);
                    break;
                case HeroClass.Archer:
                    FitCowl(cloth,plate);
                    break;
                case HeroClass.Mage:
                    FitHat(cloth);
                    break;
            }
        }

        private static void FitBoot(Transform hip, string side, string bootName)
        {
            Transform leg = hip.Find(side + "Leg");
            Transform boot = hip.Find(bootName);
            leg.localPosition = new Vector3(0,-.3f,0);
            leg.localScale = new Vector3(.3f,.6f,.34f);
            boot.localPosition = new Vector3(0,-.67f,.045f);
            boot.localScale = new Vector3(.36f,.24f,.49f);
        }

        private void FitVisor(Material plate)
        {
            Block(Neck,"HelmBack",plate,new Vector3(0,.223f,-.265f),new Vector3(.62f,.47f,.106f));
            Block(Neck,"CrownLine",trim,new Vector3(0,.477f,0),new Vector3(.682f,.052f,.65f));
            Block(Neck,"Chin",plate,new Vector3(0,.078f,.292f),new Vector3(.45f,.156f,.088f));
            Block(Neck,"Crest",trim,new Vector3(0,.5f,.346f),new Vector3(.144f,.143f,.084f),45);
            Block(Neck,"Jewel",light,new Vector3(0,.5f,.394f),new Vector3(.077f,.077f,.021f),45);
            for (int s=-1; s<=1; s+=2)
            {
                Block(Neck,"EarGuard",plate,new Vector3(.296f*s,.262f,-.038f),new Vector3(.076f,.394f,.466f));
                Block(Neck,"Hinge",trim,new Vector3(.34f*s,.33f,.068f),new Vector3(.058f,.125f,.125f));
                Block(Neck,"Vent",shadow,new Vector3(.112f*s,.1f,.344f),new Vector3(.028f,.088f,.024f));
                Block(Spine,"Gorget",trim,new Vector3(s*.183f,.327f,.333f),new Vector3(.21f,.043f,.038f),s*28);
                Block(Spine,"Mail",dark,new Vector3(s*.158f,.17f,.315f),new Vector3(.272f,.048f,.05f));
                Block(Spine,"Rivet",trim,new Vector3(s*.529f,.61f,.31f),new Vector3(.089f,.089f,.035f),45);
            }
        }

        private void BladeAndBuckler()
        {
            Material steel = Neck.Find("Helmet").GetComponent<Renderer>().sharedMaterial;
            Block(Sword,"BladeEdge",steel,new Vector3(.082f,-.552f,0),new Vector3(.046f,.965f,.112f));
            Block(Sword,"Crossguard",trim,new Vector3(0,-.071f,.04f),new Vector3(.44f,.083f,.146f));
            Block(Sword,"Jewel",light,new Vector3(0,-.084f,.137f),new Vector3(.09f,.09f,.052f),45);
            shield = Joint(leftElbow,"ShieldHand",Palm);
            Block(shield,"Grip",dark,Vector3.zero,new Vector3(.10f,.354f,.10f));
            for (int end=-1; end<=1; end+=2)
                Block(shield,"HandleMount",steel,new Vector3(0,end*.167f,.079f),new Vector3(.122f,.073f,.205f));
            Transform face = Joint(shield,"Buckler",Vector3.forward*.215f);
            Block(face,"Rim",trim,Vector3.zero,new Vector3(.54f,.56f,.127f));
            Block(face,"Tip",trim,new Vector3(0,-.278f,0),new Vector3(.328f,.16f,.12f));
            Block(face,"Face",steel,new Vector3(0,0,.056f),new Vector3(.468f,.483f,.083f));
            Block(face,"Core",shadow,new Vector3(0,0,.104f),new Vector3(.225f,.225f,.045f),45);
            Block(face,"Sun",trim,new Vector3(0,0,.136f),new Vector3(.16f,.16f,.03f),45);
            Block(face,"Jewel",light,new Vector3(0,0,.164f),new Vector3(.08f,.08f,.026f),45);
        }

        private void FitCowl(Material cloth,Material leather)
        {
            Block(Neck,"HoodCrown",cloth,new Vector3(0,.688f,-.078f),new Vector3(.49f,.142f,.535f));
            Block(Neck,"Scarf",cloth,new Vector3(0,.115f,.24f),new Vector3(.624f,.188f,.173f));
            Block(Neck,"CowlEdge",trim,new Vector3(0,.19f,.335f),new Vector3(.56f,.04f,.035f));
            for (int s=-1; s<=1; s+=2)
            {
                Block(Neck,"Fold",cloth,new Vector3(.205f*s,.399f,.32f),new Vector3(.284f,.105f,.09f),s*13);
                Block(Spine,"Satchel",leather,new Vector3(.302f*s,.099f,.212f),new Vector3(.186f,.203f,.156f));
                Block(Spine,"Snap",trim,new Vector3(.302f*s,.104f,.303f),new Vector3(.058f,.058f,.02f));
            }
            Block(Spine,"Baldric",leather,new Vector3(.012f,.352f,.236f),new Vector3(.123f,.806f,.097f),-44);
            Block(Spine,"Clasp",trim,new Vector3(.054f,.404f,.299f),new Vector3(.162f,.162f,.06f),45);
            Block(Spine,"Stud",light,new Vector3(.054f,.404f,.344f),new Vector3(.08f,.08f,.038f),45);
        }

        private void FitHat(Material cloth)
        {
            Block(Neck,"Brim",dark,new Vector3(0,.435f,-.012f),new Vector3(.929f,.105f,.885f));
            Block(Neck,"Crown",cloth,new Vector3(.046f,.75f,-.053f),new Vector3(.545f,.205f,.506f),-6);
            Block(Neck,"Point",cloth,new Vector3(.129f,.89f,-.079f),new Vector3(.385f,.16f,.327f),-10);
            Block(Neck,"Crook",cloth,new Vector3(.279f,.94f,-.098f),new Vector3(.209f,.115f,.205f),-24);
            Block(Neck,"Girdle",trim,new Vector3(0,.538f,-.017f),new Vector3(.75f,.07f,.744f));
            Block(Neck,"Clasp",shadow,new Vector3(0,.549f,.361f),new Vector3(.165f,.165f,.079f),45);
            Block(Neck,"Gem",light,new Vector3(0,.549f,.412f),new Vector3(.10f,.10f,.046f),45);
            for (int s=-1; s<=1; s+=2)
            {
                Block(Spine,"Trim",trim,new Vector3(s*.225f,.31f,.328f),new Vector3(.054f,.487f,.04f),-s*14);
                Block(Root,"Tabard",trim,new Vector3(s*.151f,.586f,.262f),new Vector3(.049f,.402f,.033f));
            }
        }
    }
}
