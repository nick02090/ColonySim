using ColonySim.Spawning;
using Unity.Burst;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace ColonySim.Colonists
{
    /// <summary>
    /// This system manages the movement of colonists in the simulation.
    /// Each colonist travels in a straight line along its heading and bounces off the arena edge.
    /// </summary>
    [BurstCompile]
    [WorldSystemFilter(WorldSystemFilterFlags.ServerSimulation)]
    [UpdateInGroup(typeof(SimulationSystemGroup))]
    public partial struct ColonistMovementSystem : ISystem
    {
        [BurstCompile]
        public void OnCreate(ref SystemState state)
        {
            state.RequireForUpdate<Colonist>();
            state.RequireForUpdate<ColonistSpawnConfig>();
        }

        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            state.Dependency = new BounceMovementJob
            {
                DeltaTime = SystemAPI.Time.DeltaTime,
                HalfExtent = SystemAPI.GetSingleton<ColonistSpawnConfig>().ArenaHalfExtent
            }.ScheduleParallel(state.Dependency);
        }

        [BurstCompile]
        private partial struct BounceMovementJob : IJobEntity
        {
            public float DeltaTime;
            public float HalfExtent;

            private void Execute(ref LocalTransform transform, ref MoveHeading heading, in Colonist colonist)
            {
                float3 position = transform.Position;
                MoveMath.StepWithBounce(ref position, ref heading.Value, colonist.MoveSpeed * DeltaTime, HalfExtent);

                transform.Position = position;
                transform.Rotation = quaternion.LookRotationSafe(heading.Value, math.up());
            }
        }
    }
}
