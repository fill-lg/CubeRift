using UnityEngine;

namespace CubeRift
{
    // Keep the original script GUID valid for older authored scenes. Their raised
    // platforms used to heal the hero standing beside them. Retire the entire
    // object, including its light, trigger and cover collider, before play.
    [AddComponentMenu("")]
    public sealed class SafeIsland : MonoBehaviour
    {
        private void Awake() => gameObject.SetActive(false);
    }
}
