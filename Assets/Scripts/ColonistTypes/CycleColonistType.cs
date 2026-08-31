using Unity.Entities;
using Unity.NetCode;

namespace ColonySim.ColonistTypes
{
    /// <summary>
    /// Component that stores the currently active colonist type for a client.
    /// This component is used to determine which colonist type should be displayed for the client.
    /// </summary>
    public struct ActiveColonistType : IComponentData
    {
        public int Value;
    }

    /// <summary>
    /// RPC command for cycling through colonist types.
    /// </summary>
    public struct CycleColonistTypeRpc : IRpcCommand
    {
    }
}