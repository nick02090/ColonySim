using Unity.Entities;

namespace Core.EntityPrefabs
{
    /// <summary>
    /// A system group that manages the streaming of entity prefabs.
    /// This group is updated first in the SimulationSystemGroup to ensure that entity prefab loading and releasing
    /// occurs before other simulation systems run.
    /// </summary>
    [UpdateInGroup(typeof(SimulationSystemGroup), OrderFirst = true)]
    public partial class EntityPrefabStreamingSystemGroup : ComponentSystemGroup
    {
    }
}
