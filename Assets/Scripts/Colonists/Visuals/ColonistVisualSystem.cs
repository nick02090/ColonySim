using Core.EntityPrefabs;
using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.NetCode;
using Unity.Rendering;
using Unity.Transforms;

namespace ColonySim.Colonists
{
    /// <summary>
    /// System responsible for instantiating and linking visual representations of colonists to their corresponding ghost entities.
    /// </summary>
    [BurstCompile]
    [WorldSystemFilter(WorldSystemFilterFlags.ClientSimulation)]
    [UpdateInGroup(typeof(EntityPrefabStreamingSystemGroup))]
    [UpdateAfter(typeof(EntityPrefabResolveSystem))]
    public partial struct ColonistVisualSystem : ISystem
    {
        private EntityQuery _catalogQuery;

        [BurstCompile]
        public void OnCreate(ref SystemState state)
        {
            _catalogQuery = new EntityQueryBuilder(Allocator.Temp)
                .WithAll<EntityPrefabCatalogEntry>().Build(ref state);
            state.RequireForUpdate(_catalogQuery);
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
            using NativeHashMap<FixedString64Bytes, Entity> resolved = BuildResolvedMap(ref state);

            using NativeList<BuildOperation> toBuild = new(Allocator.Temp);
            foreach ((RefRO<ColonistType> colonistType, RefRO<GhostOwner> owner, Entity ghost) in
                     SystemAPI.Query<RefRO<ColonistType>, RefRO<GhostOwner>>()
                         .WithAll<Colonist>().WithNone<ColonistVisualLink>().WithEntityAccess())
            {
                FixedString64Bytes key = ColonistTypeCatalog.KeyFor(colonistType.ValueRO.Value, catalogEntries);
                if (resolved.TryGetValue(key, out Entity prefab))
                {
                    toBuild.Add(new BuildOperation
                    {
                        Ghost = ghost, Prefab = prefab, NetworkId = owner.ValueRO.NetworkId
                    });
                }
            }

            for (int i = 0; i < toBuild.Length; i++)
            {
                BuildOperation operation = toBuild[i];
                Entity visual = entityManager.Instantiate(operation.Prefab);

                entityManager.AddComponentData(visual, new Parent { Value = operation.Ghost });
                entityManager.SetComponentData(visual, LocalTransform.Identity);
                entityManager.SetComponentData(visual,
                    new URPMaterialPropertyBaseColor { Value = FactionPalette.ForNetworkId(operation.NetworkId) });

                entityManager.RemoveComponent<SceneTag>(visual);
                entityManager.RemoveComponent<SceneTag>(operation.Ghost);

                entityManager.GetBuffer<LinkedEntityGroup>(operation.Ghost)
                    .Add(new LinkedEntityGroup { Value = visual });
                entityManager.AddComponent<ColonistVisualLink>(operation.Ghost);
            }
        }

        /// <summary>
        /// Builds a map of resolved (loaded) prefabs.
        /// </summary>
        private NativeHashMap<FixedString64Bytes, Entity> BuildResolvedMap(ref SystemState state)
        {
            NativeHashMap<FixedString64Bytes, Entity> map = new(16, Allocator.Temp);
            foreach ((RefRO<EntityPrefabLoaderTag> tag, RefRO<EntityPrefabLoaderResolved> loaded) in
                     SystemAPI.Query<RefRO<EntityPrefabLoaderTag>, RefRO<EntityPrefabLoaderResolved>>())
            {
                map.TryAdd(tag.ValueRO.Key, loaded.ValueRO.Prefab);
            }

            return map;
        }

        private struct BuildOperation
        {
            public Entity Ghost;
            public Entity Prefab;
            public int NetworkId;
        }
    }
}