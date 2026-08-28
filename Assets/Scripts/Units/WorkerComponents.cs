using Unity.Entities;

namespace ColonySim.Units
{
    public struct WorkerTag : IComponentData
    {
    }

    public struct MoveSpeed : IComponentData
    {
        public float Value;
    }
}