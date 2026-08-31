using Unity.Mathematics;
using Unity.NetCode;

namespace ColonySim.Deploy
{
    public struct DeploySquadRpc : IRpcCommand
    {
        public float3 Position;

        public int Count;
    }
}