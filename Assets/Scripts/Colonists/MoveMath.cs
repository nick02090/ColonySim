using Unity.Mathematics;
using Random = Unity.Mathematics.Random;

namespace ColonySim.Colonists
{
    public static class MoveMath
    {
        /// <summary>
        /// Picks a random travel direction as a unit vector on the XZ plane.
        /// </summary>
        public static float3 RandomHeading(ref Random rng)
        {
            float angle = rng.NextFloat(0f, 2f * math.PI);
            return new float3(math.cos(angle), 0f, math.sin(angle));
        }

        /// <summary>
        /// Moves a position along a heading by a given step size,
        /// reflecting the heading if the position exceeds the bounds defined by halfExtent.
        /// </summary>
        public static void StepWithBounce(ref float3 position, ref float3 heading, float step, float halfExtent)
        {
            position += heading * step;

            if (position.x > halfExtent)
            {
                position.x = 2f * halfExtent - position.x;
                heading.x = -heading.x;
            }
            else if (position.x < -halfExtent)
            {
                position.x = -2f * halfExtent - position.x;
                heading.x = -heading.x;
            }

            if (position.z > halfExtent)
            {
                position.z = 2f * halfExtent - position.z;
                heading.z = -heading.z;
            }
            else if (position.z < -halfExtent)
            {
                position.z = -2f * halfExtent - position.z;
                heading.z = -heading.z;
            }
        }
    }
}