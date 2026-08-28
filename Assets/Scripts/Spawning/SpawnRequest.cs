using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;

namespace ColonySim.Spawning
{
    public struct SpawnRequest : IComponentData
    {
        public FixedString64Bytes Key;

        public int Count;

        public float3 Center;

        public float SpreadRadius;

        public uint RandomSeed;
    }
}