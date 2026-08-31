using Unity.NetCode;

namespace ColonySim.Networking
{
    /// <summary>
    /// A bootstrap class for initializing the Netcode client-server environment.
    /// </summary>
    public sealed class NetcodeBootstrap : ClientServerBootstrap
    {
        public override bool Initialize(string defaultWorldName)
        {
            AutoConnectPort = 0;
            CreateLocalWorld(defaultWorldName);
            return true;
        }
    }
}