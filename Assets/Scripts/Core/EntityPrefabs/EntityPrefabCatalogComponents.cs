using Unity.Collections;
using Unity.Entities;
using Unity.Entities.Serialization;

namespace Core.EntityPrefabs
{
    #region Catalog Components

    /// <summary>
    /// Represents an entry in the entity prefab catalog, containing a runtime key and a reference to the entity prefab.
    /// </summary>
    [InternalBufferCapacity(16)]
    public struct EntityPrefabCatalogEntry : IBufferElementData
    {
        public FixedString64Bytes Key;
        public EntityPrefabReference EntityPrefabReference;
    }

    #endregion

    #region Request Components

    /// <summary>
    /// Represents a request to load an entity prefab.
    /// </summary>
    public struct EntityPrefabLoadRequest : IComponentData
    {
        public FixedString64Bytes Key;
    }

    /// <summary>
    /// Represents a request to release an entity prefab.
    /// </summary>
    public struct EntityPrefabReleaseRequest : IComponentData
    {
        public FixedString64Bytes Key;
    }

    #endregion

    #region Loader Components

    /// <summary>
    /// Marks the loader entity for one entity prefab key and carries that key.
    /// Present from loader creation, before streaming has finished.
    /// </summary>
    public struct EntityPrefabLoaderTag : IComponentData
    {
        public FixedString64Bytes Key;
    }

    /// <summary>
    /// Added to a loader entity by <see cref="EntityPrefabResolveSystem"/> once its <c>PrefabLoadResult</c> has landed.
    /// Carries the baked prefab entity so consumers resolve a key by scanning loaders (<see cref="EntityPrefabLoaderTag"/> + this).
    /// The handle is valid only as long as the loader lives - it dies with the loader on release.
    /// </summary>
    public struct EntityPrefabLoaderResolved : IComponentData
    {
        public Entity Prefab;
    }

    #endregion
}