using Unity.Entities;
using Unity.Entities.Serialization;
using UnityEngine;

namespace Core.EntityPrefabs
{
    /// <summary>
    /// Authoring component that converts the <see cref="EntityPrefabCatalogAsset"/> into ECS components and buffers.
    /// </summary>
    public class EntityPrefabCatalogAuthoring : MonoBehaviour
    {
        [SerializeField] private EntityPrefabCatalogAsset catalog;

        private class Baker : Baker<EntityPrefabCatalogAuthoring>
        {
            public override void Bake(EntityPrefabCatalogAuthoring authoring)
            {
                Entity entity = GetEntity(TransformUsageFlags.None);
                DynamicBuffer<EntityPrefabCatalogEntry> entries = AddBuffer<EntityPrefabCatalogEntry>(entity);

                if (authoring.catalog == null)
                {
                    Debug.LogError(
                        $"{nameof(EntityPrefabCatalogAuthoring)} on '{authoring.name}' " +
                        "has no catalog asset assigned.", authoring);
                    return;
                }

                // Re-bake whenever the generated asset's contents change - the
                // baker reads the SO's rows, which are not tracked automatically.
                DependsOn(authoring.catalog);

                foreach (EntityPrefabCatalogAsset.Entry entry in authoring.catalog.Entries)
                {
                    if (string.IsNullOrEmpty(entry.prefabGuid))
                    {
                        Debug.LogError($"Entity prefab catalog row '{entry.key}' has no GUID " +
                                       "- rebuild the catalog.", authoring);
                        continue;
                    }

                    entries.Add(new EntityPrefabCatalogEntry
                    {
                        Key = entry.key,
                        EntityPrefabReference = new EntityPrefabReference(new Unity.Entities.Hash128(entry.prefabGuid))
                    });
                }
            }
        }
    }
}