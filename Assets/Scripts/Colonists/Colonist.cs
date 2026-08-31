using Unity.Entities;
using Unity.Mathematics;

namespace ColonySim.Colonists
{
    /// <summary>
    /// Represents a colonist entity in the simulation, containing data related to its movement and behavior.
    /// </summary>
    public struct Colonist : IComponentData
    {
        public float MoveSpeed;
    }

    /// <summary>
    /// The direction a colonist is currently travelling, as a unit vector on the XZ plane.
    /// Chosen randomly once at spawn and reflected whenever the colonist reaches the arena edge.
    /// </summary>
    public struct MoveHeading : IComponentData
    {
        public float3 Value;
    }
}