using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.NetCode;
using Unity.Scenes;

namespace ColonySim.Networking
{
    /// <summary>
    /// Marks the world's game-content SubScene for the in-game gate.
    /// </summary>
    public struct GameContentScene : IComponentData
    {
        public Entity Scene;
    }

    /// <summary>
    /// Automatically sets the NetworkStreamInGame component on all clients when the game-content SubScene is loaded.
    /// </summary>
    [BurstCompile]
    [WorldSystemFilter(WorldSystemFilterFlags.ClientSimulation | WorldSystemFilterFlags.ServerSimulation)]
    [UpdateInGroup(typeof(InitializationSystemGroup))]
    public partial struct AutoInGameSystem : ISystem
    {
        [BurstCompile]
        public void OnCreate(ref SystemState state)
        {
            state.RequireForUpdate<GameContentScene>();
            state.RequireForUpdate(new EntityQueryBuilder(Allocator.Temp)
                .WithAll<NetworkId>()
                .WithNone<NetworkStreamInGame>()
                .Build(ref state));
        }

        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            Entity scene = SystemAPI.GetSingleton<GameContentScene>().Scene;
            if (!SceneSystem.IsSceneLoaded(state.WorldUnmanaged, scene))
            {
                return;
            }

            EntityCommandBuffer entityCommandBuffer = new(Allocator.Temp);

            foreach ((RefRO<NetworkId> _, Entity entity) in
                     SystemAPI.Query<RefRO<NetworkId>>().WithNone<NetworkStreamInGame>().WithEntityAccess())
            {
                entityCommandBuffer.AddComponent<NetworkStreamInGame>(entity);
            }

            entityCommandBuffer.Playback(state.EntityManager);
            entityCommandBuffer.Dispose();
        }
    }
}