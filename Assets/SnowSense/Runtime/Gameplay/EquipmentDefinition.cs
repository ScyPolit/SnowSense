using UnityEngine;
namespace SnowSense.Gameplay
{
    [CreateAssetMenu(menuName = "SnowSense/Equipment Definition")]
    public sealed class EquipmentDefinition : ScriptableObject
    {
        public string id, displayName, description;
        public GameObject skiPrefab, polePrefab;
        public float stanceWidth = .32f;
        public string productSku, contentVersion = "1";
    }
}
