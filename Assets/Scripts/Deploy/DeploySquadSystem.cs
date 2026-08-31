using ColonySim.ColonistTypes;
using ColonySim.Spawning;
using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.NetCode;

namespace ColonySim.Deploy
{
    /// <summary>
    /// System that handles deploying a squad of colonists when a DeploySquadRpc is received.
    /// </summary>
    [BurstCompile]
    [WorldSystemFilter(WorldSystemFilterFlags.ServerSimulation)]
    [UpdateInGroup(typeof(SimulationSystemGroup))]
    public partial struct DeploySquadSystem : ISystem
    {
        private EntityQuery _requestQuery;

        [BurstCompile]
        public void OnCreate(ref SystemState state)
        {
            _requestQuery = new EntityQueryBuilder(Allocator.Temp)
                .WithAll<DeploySquadRpc, ReceiveRpcCommandRequest>()
                .Build(ref state);

            state.RequireForUpdate<ColonistSpawnConfig>();
            state.RequireForUpdate(_requestQuery);
        }

        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            float scatterRadius = SystemAPI.GetSingleton<ColonistSpawnConfig>().ScatterRadius;

            using NativeArray<DeploySquadRpc> requests =
                _requestQuery.ToComponentDataArray<DeploySquadRpc>(Allocator.Temp);
            using NativeArray<ReceiveRpcCommandRequest> envelopes =
                _requestQuery.ToComponentDataArray<ReceiveRpcCommandRequest>(Allocator.Temp);

            NativeArray<int> ownerIds = new(requests.Length, Allocator.Temp);
            NativeArray<int> typeIds = new(requests.Length, Allocator.Temp);
            for (int i = 0; i < requests.Length; i++)
            {
                Entity connection = envelopes[i].SourceConnection;
                ownerIds[i] = SystemAPI.HasComponent<NetworkId>(connection)
                    ? SystemAPI.GetComponent<NetworkId>(connection).Value
                    : -1;
                typeIds[i] = SystemAPI.HasComponent<ActiveColonistType>(connection)
                    ? SystemAPI.GetComponent<ActiveColonistType>(connection).Value
                    : 0;
            }

            state.EntityManager.DestroyEntity(_requestQuery);

            for (int i = 0; i < requests.Length; i++)
            {
                if (ownerIds[i] < 0)
                {
                    continue;
                }

                Entity spawnRequest = state.EntityManager.CreateEntity();
                state.EntityManager.AddComponentData(spawnRequest, new SpawnRequest
                {
                    Count = requests[i].Count,
                    Center = requests[i].Position,
                    SpreadRadius = scatterRadius,
                    OwnerId = ownerIds[i],
                    ColonistType = typeIds[i]
                });
            }

            ownerIds.Dispose();
            typeIds.Dispose();
        }
    }
}