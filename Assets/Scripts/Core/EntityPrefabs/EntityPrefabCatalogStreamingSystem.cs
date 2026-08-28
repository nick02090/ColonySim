using Core.EntitiesHelpers;
using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Scenes;

namespace Core.EntityPrefabs
{
    /// <summary>
    /// Manages the lifecycle of entity prefab loaders based on load and release requests.
    /// </summary>
    /// <remarks>
    /// Listens for <see cref="EntityPrefabLoadRequest"/> / <see cref="EntityPrefabReleaseRequest"/>,
    /// maintains a per-key reference count, and creates or destroys one loader entity per key whose
    /// count crosses zero.
    /// </remarks>
    [BurstCompile]
    [UpdateInGroup(typeof(EntityPrefabStreamingSystemGroup))]
    public partial struct EntityPrefabCatalogStreamingSystem : ISystem
    {
        private NativeHashMap<FixedString64Bytes, int> _refCounts;
        private EntityArchetype _loaderArchetype;
        private EntityQuery _catalogQuery;
        private EntityQuery _loadRequestQuery;
        private EntityQuery _releaseRequestQuery;

        [BurstCompile]
        public void OnCreate(ref SystemState state)
        {
            _refCounts = new NativeHashMap<FixedString64Bytes, int>(16, Allocator.Persistent);
            _loaderArchetype = state.EntityManager.CreateArchetype(
                stackalloc ComponentType[]
                {
                    ComponentType.ReadWrite<EntityPrefabLoaderTag>(),
                    ComponentType.ReadWrite<RequestEntityPrefabLoaded>()
                });

            _catalogQuery = new EntityQueryBuilder(Allocator.Temp).WithAll<EntityPrefabCatalogEntry>().Build(ref state);
            _loadRequestQuery = new EntityQueryBuilder(Allocator.Temp).WithAll<EntityPrefabLoadRequest>()
                .Build(ref state);
            _releaseRequestQuery = new EntityQueryBuilder(Allocator.Temp).WithAll<EntityPrefabReleaseRequest>()
                .Build(ref state);
            state.RequireForUpdate(_catalogQuery);
        }

        [BurstCompile]
        public void OnDestroy(ref SystemState state)
        {
            if (_refCounts.IsCreated)
            {
                _refCounts.Dispose();
            }
        }

        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            if (_loadRequestQuery.IsEmpty && _releaseRequestQuery.IsEmpty)
            {
                return;
            }

            if (!_loadRequestQuery.IsEmpty)
            {
                HandleLoadRequests(ref state);
            }

            if (!_releaseRequestQuery.IsEmpty)
            {
                HandleReleaseRequests(ref state);
            }
        }

        #region Load Request Handling

        /// <summary>
        /// Increments ref-counts for the pending load requests and creates loaders for keys that went from zero.
        /// </summary>
        private void HandleLoadRequests(ref SystemState state)
        {
            using NativeArray<EntityPrefabLoadRequest> loadRequests =
                _loadRequestQuery.ToComponentDataArray<EntityPrefabLoadRequest>(Allocator.Temp);
            using NativeArray<EntityPrefabCatalogEntry> catalogEntries =
                SystemAPI.GetBuffer<EntityPrefabCatalogEntry>(_catalogQuery.GetSingletonEntity())
                    .ToNativeArray(Allocator.Temp);
            using NativeList<EntityPrefabCatalogEntry> loadersToCreate = new(Allocator.Temp);

            ApplyLoadRequests(loadRequests, catalogEntries, loadersToCreate);
            CreateLoaders(ref state, loadersToCreate);
            state.EntityManager.DestroyEntity(_loadRequestQuery);
        }

        /// <summary>
        /// For each request: increments an existing count, or (for the first reference to a known key) sets the count to
        /// one and queues the catalog entry in <paramref name="loadersToCreate"/>. An unknown key is warned and skipped.
        /// </summary>
        private void ApplyLoadRequests(NativeArray<EntityPrefabLoadRequest> loadRequests,
            NativeArray<EntityPrefabCatalogEntry> catalogEntries, NativeList<EntityPrefabCatalogEntry> loadersToCreate)
        {
            for (int i = 0; i < loadRequests.Length; i++)
            {
                FixedString64Bytes key = loadRequests[i].Key;

                if (_refCounts.TryGetValue(key, out int count))
                {
                    _refCounts[key] = count + 1;
                    continue;
                }

                if (!TryFindEntry(catalogEntries, key, out EntityPrefabCatalogEntry entry))
                {
                    FixedString128Bytes format =
                        "EntityPrefabLoadRequest for '{0}' — no matching catalog entry. Rebuild the catalog or fix the key.";
                    EntityLogging.LogWarning(format, key);
                    continue;
                }

                _refCounts[key] = 1;
                loadersToCreate.Add(entry);
            }
        }

        /// <summary>
        /// Batch-creates the queued loaders from the cached archetype.
        /// </summary>
        private void CreateLoaders(ref SystemState state, NativeList<EntityPrefabCatalogEntry> loadersToCreate)
        {
            if (loadersToCreate.IsEmpty)
            {
                return;
            }

            EntityManager entityManager = state.EntityManager;
            using NativeArray<Entity> loaders =
                entityManager.CreateEntity(_loaderArchetype, loadersToCreate.Length, Allocator.Temp);

            for (int i = 0; i < loaders.Length; i++)
            {
                entityManager.SetComponentData(loaders[i], new EntityPrefabLoaderTag { Key = loadersToCreate[i].Key });
                entityManager.SetComponentData(loaders[i],
                    new RequestEntityPrefabLoaded { Prefab = loadersToCreate[i].EntityPrefabReference });
            }
        }

        /// <summary>
        /// Searches the catalog entries for a matching key and returns the entry if found.
        /// </summary>
        private static bool TryFindEntry(NativeArray<EntityPrefabCatalogEntry> catalogEntries, FixedString64Bytes key,
            out EntityPrefabCatalogEntry entry)
        {
            for (int i = 0; i < catalogEntries.Length; i++)
            {
                if (!catalogEntries[i].Key.Equals(key))
                {
                    continue;
                }

                entry = catalogEntries[i];
                return true;
            }

            entry = default;
            return false;
        }

        #endregion

        #region Release Request Handling

        /// <summary>
        /// Decrements ref-counts for the pending release requests and destroys loaders for keys that reached zero.
        /// </summary>
        private void HandleReleaseRequests(ref SystemState state)
        {
            using NativeArray<EntityPrefabReleaseRequest> releaseRequests =
                _releaseRequestQuery.ToComponentDataArray<EntityPrefabReleaseRequest>(Allocator.Temp);
            using NativeHashSet<FixedString64Bytes> keysToDestroy = new(8, Allocator.Temp);

            ApplyReleaseRequests(releaseRequests, keysToDestroy);
            DestroyLoaders(ref state, keysToDestroy);
            state.EntityManager.DestroyEntity(_releaseRequestQuery);
        }

        /// <summary>
        /// For each request: decrements an existing count, or (for the last reference to a known key) removes it from the
        /// ref-count map and queues it in <paramref name="keysToDestroy"/>. An unknown key is warned and skipped.
        /// </summary>
        private void ApplyReleaseRequests(NativeArray<EntityPrefabReleaseRequest> releaseRequests,
            NativeHashSet<FixedString64Bytes> keysToDestroy)
        {
            for (int i = 0; i < releaseRequests.Length; i++)
            {
                FixedString64Bytes key = releaseRequests[i].Key;

                if (!_refCounts.TryGetValue(key, out int count))
                {
                    FixedString128Bytes format =
                        "EntityPrefabReleaseRequest for '{0}' — not currently loaded. Ignored.";
                    EntityLogging.LogWarning(format, key);
                    continue;
                }

                if (count > 1)
                {
                    _refCounts[key] = count - 1;
                    continue;
                }

                _refCounts.Remove(key);
                keysToDestroy.Add(key);
            }
        }

        /// <summary>
        /// Destroys the loader entity for each dropped key.
        /// </summary>
        private void DestroyLoaders(ref SystemState state, NativeHashSet<FixedString64Bytes> keysToDestroy)
        {
            if (keysToDestroy.IsEmpty)
            {
                return;
            }

            using NativeList<Entity> loadersToDestroy = new(Allocator.Temp);
            foreach ((RefRO<EntityPrefabLoaderTag> tag, Entity entity) in SystemAPI
                         .Query<RefRO<EntityPrefabLoaderTag>>().WithEntityAccess())
            {
                if (keysToDestroy.Contains(tag.ValueRO.Key))
                {
                    loadersToDestroy.Add(entity);
                }
            }

            state.EntityManager.DestroyEntity(loadersToDestroy.AsArray());
        }

        #endregion
    }
}