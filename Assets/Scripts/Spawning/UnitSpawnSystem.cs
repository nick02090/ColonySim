using Core.EntityPrefabs;
using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Jobs;
using Unity.Mathematics;
using Unity.Transforms;
using Random = Unity.Mathematics.Random;

namespace ColonySim.Spawning
{
    [BurstCompile]
    [UpdateInGroup(typeof(SpawningSystemGroup))]
    public partial struct UnitSpawnSystem : ISystem
    {
        private EntityQuery _spawnRequestQuery;
        private EntityQuery _resolvedLoaderQuery;
        private ComponentLookup<LocalTransform> _localTransformLookup;

        [BurstCompile]
        public void OnCreate(ref SystemState state)
        {
            _spawnRequestQuery = new EntityQueryBuilder(Allocator.Temp)
                .WithAll<SpawnRequest>()
                .Build(ref state);
            _resolvedLoaderQuery = new EntityQueryBuilder(Allocator.Temp)
                .WithAll<EntityPrefabLoaderTag, EntityPrefabLoaderResolved>()
                .Build(ref state);

            _localTransformLookup = state.GetComponentLookup<LocalTransform>();

            state.RequireForUpdate(_spawnRequestQuery);
        }

        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            using NativeHashMap<FixedString64Bytes, Entity> resolvedPrefabs = BuildResolvedPrefabMap(ref state);
            if (resolvedPrefabs.IsEmpty)
            {
                return;
            }

            using NativeArray<Entity> requestEntities = _spawnRequestQuery.ToEntityArray(Allocator.Temp);
            using NativeArray<SpawnRequest> requests =
                _spawnRequestQuery.ToComponentDataArray<SpawnRequest>(Allocator.Temp);
            using NativeList<Entity> consumedRequests = new(requestEntities.Length, Allocator.Temp);

            JobHandle spawnDeps = state.Dependency;

            for (int i = 0; i < requests.Length; i++)
            {
                SpawnRequest request = requests[i];

                if (request.Count <= 0)
                {
                    consumedRequests.Add(requestEntities[i]);
                    continue;
                }

                if (!resolvedPrefabs.TryGetValue(request.Key, out Entity prefab))
                {
                    continue;
                }

                NativeArray<Entity> instances =
                    state.EntityManager.Instantiate(prefab, request.Count, Allocator.TempJob);
                _localTransformLookup.Update(ref state);

                ScatterTransformsJob job = new()
                {
                    Instances = instances,
                    LocalTransformLookup = _localTransformLookup,
                    Center = request.Center,
                    SpreadRadius = request.SpreadRadius,
                    Seed = request.RandomSeed
                };

                JobHandle scatterHandle = job.Schedule(instances.Length, 64, spawnDeps);
                spawnDeps = instances.Dispose(scatterHandle);

                consumedRequests.Add(requestEntities[i]);
            }

            state.Dependency = spawnDeps;

            if (consumedRequests.Length > 0)
            {
                state.EntityManager.DestroyEntity(consumedRequests.AsArray());
            }
        }

        private NativeHashMap<FixedString64Bytes, Entity> BuildResolvedPrefabMap(ref SystemState state)
        {
            int capacity = math.max(1, _resolvedLoaderQuery.CalculateEntityCount());
            NativeHashMap<FixedString64Bytes, Entity> map = new(capacity, Allocator.Temp);

            foreach ((RefRO<EntityPrefabLoaderTag> tag, RefRO<EntityPrefabLoaderResolved> resolved) in
                     SystemAPI.Query<RefRO<EntityPrefabLoaderTag>, RefRO<EntityPrefabLoaderResolved>>())
            {
                map.TryAdd(tag.ValueRO.Key, resolved.ValueRO.Prefab);
            }

            return map;
        }

        [BurstCompile]
        private struct ScatterTransformsJob : IJobParallelFor
        {
            [ReadOnly] public NativeArray<Entity> Instances;

            [NativeDisableParallelForRestriction] public ComponentLookup<LocalTransform> LocalTransformLookup;

            public float3 Center;
            public float SpreadRadius;
            public uint Seed;

            public void Execute(int index)
            {
                Random random = Random.CreateFromIndex(Seed + (uint)index);
                float3 position = SpawnMath.ScatterOnDisc(ref random, Center, SpreadRadius);
                LocalTransformLookup[Instances[index]] = LocalTransform.FromPosition(position);
            }
        }
    }
}