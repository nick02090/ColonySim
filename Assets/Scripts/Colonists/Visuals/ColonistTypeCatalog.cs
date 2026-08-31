using Core.EntityPrefabs;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;

namespace ColonySim.Colonists
{
    public static class ColonistTypeCatalog
    {
        /// <summary>
        /// Returns the key for the colonist type at the given index in the catalog.
        /// </summary>
        public static FixedString64Bytes KeyFor(int colonistType, in DynamicBuffer<EntityPrefabCatalogEntry> catalog)
        {
            return catalog[math.clamp(colonistType, 0, catalog.Length - 1)].Key;
        }
    }
}