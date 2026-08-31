using Unity.Entities;

namespace ColonySim.Colonists
{
    public struct ColonistLifetime : IComponentData
    {
        public float Remaining;
    }
}