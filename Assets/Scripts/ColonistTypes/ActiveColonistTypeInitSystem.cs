using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.NetCode;

namespace ColonySim.ColonistTypes
{
    /// <summary>
    /// System that initializes the ActiveColonistType component for all connected clients that do not have it yet.
    /// </summary>
    [BurstCompile]
    [WorldSystemFilter(WorldSystemFilterFlags.ServerSimulation)]
    [UpdateInGroup(typeof(SimulationSystemGroup))]
    public partial struct ActiveColonistTypeInitSystem : ISystem
    {
        private EntityQuery _uninitialised;

        [BurstCompile]
        public void OnCreate(ref SystemState state)
        {
            _uninitialised = new EntityQueryBuilder(Allocator.Temp)
                .WithAll<NetworkId, NetworkStreamInGame>()
                .WithNone<ActiveColonistType>()
                .Build(ref state);
            state.RequireForUpdate(_uninitialised);
        }

        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            using NativeArray<Entity> connections = _uninitialised.ToEntityArray(Allocator.Temp);
            state.EntityManager.AddComponent<ActiveColonistType>(connections);
        }
    }
}