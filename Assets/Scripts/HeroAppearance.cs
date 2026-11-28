using UnityEngine;

namespace CubeRift
{
    public sealed class HeroAppearance : MonoBehaviour
    {
        [SerializeField] private VoxelActorAnimator animator;
        [SerializeField] private GameObject warriorVisual;
        [SerializeField] private GameObject archerVisual;
        [SerializeField] private GameObject mageVisual;

        public void ConfigureClass(HeroClass heroClass)
        {
            GameObject selected = heroClass == HeroClass.Archer ? archerVisual :
                heroClass == HeroClass.Mage ? mageVisual : warriorVisual;
            if (warriorVisual != null) warriorVisual.SetActive(selected == warriorVisual);
            if (archerVisual != null) archerVisual.SetActive(selected == archerVisual);
            if (mageVisual != null) mageVisual.SetActive(selected == mageVisual);
            if (selected == null || animator == null) return;

            Transform root = selected.transform;
            animator.ConfigureRig(root,
                root.Find("Torso"), root.Find("Head"),
                root.Find("LeftArmPivot"), root.Find("RightArmPivot"),
                root.Find("LeftLegPivot"), root.Find("RightLegPivot"),
                selected.GetComponentInChildren<TrailRenderer>(true));
            animator.ConfigureClass(heroClass);
        }
    }
}
