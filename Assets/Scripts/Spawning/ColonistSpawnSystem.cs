using ColonySim.Colonists;
using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.NetCode;
using Unity.Transforms;
using Random = Unity.Mathematics.Random;

namespace ColonySim.Spawning
{
    /// <summary>
    /// System that handles spawning colonists when a SpawnRequest is received.
    /// </summary>
    [BurstCompile]
    [WorldSystemFilter(WorldSystemFilterFlags.ServerSimulation)]
    [UpdateInGroup(typeof(SpawningSystemGroup))]
    public partial struct ColonistSpawnSystem : ISystem
    {
        private EntityQuery _spawnRequestQuery;

        [BurstCompile]
        public void OnCreate(ref SystemState state)
        {
            _spawnRequestQuery = new EntityQueryBuilder(Allocator.Temp).WithAll<SpawnRequest>().Build(ref state);
            state.RequireForUpdate<ColonistSpawnConfig>();
            state.RequireForUpdate<NetworkTime>();
            state.RequireForUpdate(_spawnRequestQuery);
        }

        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            ColonistSpawnConfig config = SystemAPI.GetSingleton<ColonistSpawnConfig>();

            uint tick = SystemAPI.GetSingleton<NetworkTime>().ServerTick.SerializedData;
            Random rng = Random.CreateFromIndex(tick + 1u);

            using NativeArray<SpawnRequest> requests =
                _spawnRequestQuery.ToComponentDataArray<SpawnRequest>(Allocator.Temp);
            state.EntityManager.DestroyEntity(_spawnRequestQuery);

            for (int i = 0; i < requests.Length; i++)
            {
                Spawn(ref state, config, requests[i], ref rng);
            }
        }

        [BurstCompile]
        private static void Spawn(ref SystemState state, in ColonistSpawnConfig config, in SpawnRequest request,
            ref Random rng)
        {
            int count = math.clamp(request.Count, 0, config.MaxCount);
            if (count == 0)
            {
                return;
            }

            using NativeArray<Entity> batch =
                state.EntityManager.Instantiate(config.ColonistPrefab, count, Allocator.Temp);

            state.EntityManager.RemoveComponent<SceneTag>(batch);

            for (int i = 0; i < batch.Length; i++)
            {
                float3 position = SpawnMath.ScatterOnDisc(ref rng, request.Center, request.SpreadRadius);

                state.EntityManager.SetComponentData(batch[i], LocalTransform.FromPosition(position));
                state.EntityManager.SetComponentData(batch[i], new GhostOwner { NetworkId = request.OwnerId });
                state.EntityManager.SetComponentData(batch[i], new ColonistType { Value = request.ColonistType });
                state.EntityManager.SetComponentData(batch[i],
                    new MoveHeading { Value = MoveMath.RandomHeading(ref rng) });
            }
        }
    }
}