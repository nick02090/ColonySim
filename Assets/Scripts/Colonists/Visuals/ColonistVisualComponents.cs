using Unity.Entities;

namespace ColonySim.Colonists
{
    /// <summary>
    /// Tag component indicating that a ghost has been linked with visual identity.
    /// </summary>
    public struct ColonistVisualLink : IComponentData
    {
    }

    /// <summary>
    /// Tag component indicating that an entity is a visual representation of a colonist.
    /// </summary>
    public struct ColonistVisualTag : IComponentData
    {
    }
}