using System;
using UnityEngine;

namespace SnowSense.Gameplay
{
    [CreateAssetMenu(menuName = "SnowSense/Equipment Catalog")]
    public sealed class EquipmentCatalog : ScriptableObject
    {
        public EquipmentDefinition[] items = Array.Empty<EquipmentDefinition>();
        public EquipmentDefinition Find(string id) => Array.Find(items, item => item && item.id == id);
    }
    // Replace the local provider when inventory, accounts or downloadable equipment are introduced.
    public interface IEquipmentEntitlements { bool CanUse(string equipmentId); }
    public sealed class DemoEquipmentEntitlements : IEquipmentEntitlements { public bool CanUse(string equipmentId) => true; }

}
