using Unity.Entities;
using Unity.NetCode;

namespace ColonySim.Colonists
{
    /// <summary>
    /// Component that stores the colonist type for a ghost entity.
    /// </summary>
    public struct ColonistType : IComponentData
    {
        [GhostField] public int Value;
    }
}