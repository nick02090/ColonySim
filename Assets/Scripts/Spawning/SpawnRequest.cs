using Unity.Entities;
using Unity.Mathematics;

namespace ColonySim.Spawning
{
    /// <summary>
    /// A request for the server to spawn a batch of colonist ghosts. Consumed by
    /// <see cref="ColonistSpawnSystem"/>.
    /// </summary>
    public struct SpawnRequest : IComponentData
    {
        public int Count;

        public float3 Center;

        public float SpreadRadius;

        public int OwnerId;

        public int ColonistType;
    }
}