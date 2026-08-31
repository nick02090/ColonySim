using Core.EntityPrefabs;
using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.NetCode;

namespace ColonySim.ColonistTypes
{
    /// <summary>
    /// System that handles cycling the colonist type for a connection when a CycleColonistTypeRpc is received.
    /// </summary>
    [BurstCompile]
    [WorldSystemFilter(WorldSystemFilterFlags.ServerSimulation)]
    [UpdateInGroup(typeof(SimulationSystemGroup))]
    public partial struct CycleColonistTypeSystem : ISystem
    {
        private EntityQuery _rpcQuery;
        private EntityQuery _catalogQuery;

        [BurstCompile]
        public void OnCreate(ref SystemState state)
        {
            _rpcQuery = new EntityQueryBuilder(Allocator.Temp)
                .WithAll<CycleColonistTypeRpc, ReceiveRpcCommandRequest>()
                .Build(ref state);
            _catalogQuery = new EntityQueryBuilder(Allocator.Temp)
                .WithAll<EntityPrefabCatalogEntry>()
                .Build(ref state);

            state.RequireForUpdate(_catalogQuery);
            state.RequireForUpdate(_rpcQuery);
        }

        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            int catalogEntriesCount =
                SystemAPI.GetBuffer<EntityPrefabCatalogEntry>(_catalogQuery.GetSingletonEntity()).Length;

            using NativeArray<ReceiveRpcCommandRequest> envelopes =
                _rpcQuery.ToComponentDataArray<ReceiveRpcCommandRequest>(Allocator.Temp);
            state.EntityManager.DestroyEntity(_rpcQuery);

            if (catalogEntriesCount <= 0)
            {
                return;
            }

            for (int i = 0; i < envelopes.Length; i++)
            {
                Entity connection = envelopes[i].SourceConnection;
                if (!SystemAPI.HasComponent<ActiveColonistType>(connection))
                {
                    continue;
                }

                int next = (SystemAPI.GetComponent<ActiveColonistType>(connection).Value + 1) % catalogEntriesCount;
                state.EntityManager.SetComponentData(connection, new ActiveColonistType { Value = next });
            }
        }
    }
}