using Core.EntityPrefabs;
using Unity.Entities;

namespace ColonySim.Spawning
{
    [UpdateInGroup(typeof(SimulationSystemGroup), OrderFirst = true)]
    [UpdateAfter(typeof(EntityPrefabStreamingSystemGroup))]
    public partial class SpawningSystemGroup : ComponentSystemGroup
    {
    }
}