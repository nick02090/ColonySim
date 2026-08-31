using Core.EntityPrefabs;
using Unity.Burst;
using Unity.Collections;
using Unity.Entities;

namespace ColonySim.Colonists
{
    /// <summary>
    /// System responsible for streaming in and out the visual representations of colonists based on their types.
    /// </summary>
    [BurstCompile]
    [WorldSystemFilter(WorldSystemFilterFlags.ClientSimulation)]
    [UpdateInGroup(typeof(EntityPrefabStreamingSystemGroup))]
    [UpdateBefore(typeof(EntityPrefabCatalogStreamingSystem))]
    public partial struct ColonistVisualStreamingSystem : ISystem
    {
        private NativeHashSet<FixedString64Bytes> _residentKeys;
        private EntityQuery _catalogQuery;

        [BurstCompile]
        public void OnCreate(ref SystemState state)
        {
            _residentKeys = new NativeHashSet<FixedString64Bytes>(8, Allocator.Persistent);
            _catalogQuery = new EntityQueryBuilder(Allocator.Temp)
                .WithAll<EntityPrefabCatalogEntry>().Build(ref state);
            state.RequireForUpdate(_catalogQuery);
        }

        [BurstCompile]
        public void OnDestroy(ref SystemState state)
        {
            if (_residentKeys.IsCreated)
            {
                _residentKeys.Dispose();
            }
        }

        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            DynamicBuffer<EntityPrefabCatalogEntry> catalogEntries =
                SystemAPI.GetBuffer<EntityPrefabCatalogEntry>(_catalogQuery.GetSingletonEntity());
            if (catalogEntries.Length == 0)
            {
                return;
            }

            EntityManager entityManager = state.EntityManager;
            using NativeHashSet<FixedString64Bytes> required = DetermineRequiredEntryKeys(ref state, catalogEntries);

            foreach (FixedString64Bytes key in required)
            {
                if (_residentKeys.Add(key))
                {
                    Entity request = entityManager.CreateEntity();
                    entityManager.AddComponentData(request, new EntityPrefabLoadRequest { Key = key });
                }
            }

            using NativeList<FixedString64Bytes> obsolete = new(Allocator.Temp);
            foreach (FixedString64Bytes key in _residentKeys)
            {
                if (!required.Contains(key))
                {
                    obsolete.Add(key);
                }
            }

            for (int i = 0; i < obsolete.Length; i++)
            {
                _residentKeys.Remove(obsolete[i]);
                Entity request = entityManager.CreateEntity();
                entityManager.AddComponentData(request, new EntityPrefabReleaseRequest { Key = obsolete[i] });
            }
        }

        /// <summary>
        /// Determines the set of required entry keys based on the current colonist types in the system.
        /// </summary>
        private NativeHashSet<FixedString64Bytes> DetermineRequiredEntryKeys(ref SystemState state,
            in DynamicBuffer<EntityPrefabCatalogEntry> catalogEntries)
        {
            NativeHashSet<FixedString64Bytes> required = new(16, Allocator.Temp);
            foreach (RefRO<ColonistType> colonistType in SystemAPI.Query<RefRO<ColonistType>>().WithAll<Colonist>())
            {
                required.Add(ColonistTypeCatalog.KeyFor(colonistType.ValueRO.Value, catalogEntries));
            }

            return required;
        }
    }
}