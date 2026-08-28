using Unity.Mathematics;
using Random = Unity.Mathematics.Random;

namespace ColonySim.Spawning
{
    public static class SpawnMath
    {
        public static float3 ScatterOnDisc(ref Random random, float3 center, float spreadRadius)
        {
            float angle = random.NextFloat(0f, 2f * math.PI);
            float radius = spreadRadius * math.sqrt(random.NextFloat());
            return center + new float3(math.cos(angle) * radius, 0f, math.sin(angle) * radius);
        }
    }
}