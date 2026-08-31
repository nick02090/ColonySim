using Unity.Burst;
using Unity.Collections;
using Unity.Entities;

namespace ColonySim.Colonists
{
    /// <summary>
    /// This system manages the lifetime of colonists in the simulation.
    /// It decrements the remaining lifetime of each colonist and destroys the entity when its lifetime reaches zero.
    /// </summary>
    [BurstCompile]
    [WorldSystemFilter(WorldSystemFilterFlags.ServerSimulation)]
    [UpdateInGroup(typeof(SimulationSystemGroup))]
    public partial struct ColonistLifetimeSystem : ISystem
    {
        [BurstCompile]
        public void OnCreate(ref SystemState state)
        {
            state.RequireForUpdate<ColonistLifetime>();
        }

        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            float deltaTime = SystemAPI.Time.DeltaTime;

            EntityCommandBuffer entityCommandBuffer = new(Allocator.Temp);
            foreach ((RefRW<ColonistLifetime> lifetime, Entity entity) in
                     SystemAPI.Query<RefRW<ColonistLifetime>>().WithAll<Colonist>().WithEntityAccess())
            {
                lifetime.ValueRW.Remaining -= deltaTime;
                if (lifetime.ValueRO.Remaining <= 0f)
                {
                    entityCommandBuffer.DestroyEntity(entity);
                }
            }

            entityCommandBuffer.Playback(state.EntityManager);
            entityCommandBuffer.Dispose();
        }
    }
}