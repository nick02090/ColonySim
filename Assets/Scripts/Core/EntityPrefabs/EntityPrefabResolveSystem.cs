using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Scenes;

namespace Core.EntityPrefabs
{
    /// <summary>
    /// Resolves entity prefab loaders by adding the <see cref="EntityPrefabLoaderResolved"/> component to loader entities
    /// once their <see cref="PrefabLoadResult"/> has been populated. This allows consumers to resolve a prefab key
    /// by scanning loader entities for the resolved component.
    /// </summary>
    [BurstCompile]
    [UpdateInGroup(typeof(EntityPrefabStreamingSystemGroup))]
    [UpdateAfter(typeof(EntityPrefabCatalogStreamingSystem))]
    public partial struct EntityPrefabResolveSystem : ISystem
    {
        private EntityQuery _unresolvedLoadersQuery;

        [BurstCompile]
        public void OnCreate(ref SystemState state)
        {
            _unresolvedLoadersQuery = new EntityQueryBuilder(Allocator.Temp)
                .WithAll<EntityPrefabLoaderTag, PrefabLoadResult>()
                .WithNone<EntityPrefabLoaderResolved>()
                .Build(ref state);

            state.RequireForUpdate(_unresolvedLoadersQuery);
        }

        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            using NativeArray<Entity> unresolvedLoaders = _unresolvedLoadersQuery.ToEntityArray(Allocator.Temp);
            using NativeArray<PrefabLoadResult> loadResults =
                _unresolvedLoadersQuery.ToComponentDataArray<PrefabLoadResult>(Allocator.Temp);

            EntityManager entityManager = state.EntityManager;
            entityManager.AddComponent<EntityPrefabLoaderResolved>(unresolvedLoaders);
            for (int i = 0; i < unresolvedLoaders.Length; i++)
            {
                entityManager.SetComponentData(unresolvedLoaders[i],
                    new EntityPrefabLoaderResolved { Prefab = loadResults[i].PrefabRoot });
            }
        }
    }
}