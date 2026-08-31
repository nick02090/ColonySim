using System;
using Unity.Entities;
using Unity.NetCode;

namespace ColonySim.Networking
{
    /// <summary>
    /// A system that listens for client connection events and triggers session start and end events accordingly.
    /// </summary>
    [WorldSystemFilter(WorldSystemFilterFlags.ClientSimulation)]
    [UpdateInGroup(typeof(SimulationSystemGroup))]
    public partial struct ClientConnectionEventSystem : ISystem
    {
        public void OnCreate(ref SystemState state)
        {
            state.RequireForUpdate<NetworkStreamDriver>();
        }

        public void OnUpdate(ref SystemState state)
        {
            foreach (NetCodeConnectionEvent evt in
                     SystemAPI.GetSingleton<NetworkStreamDriver>().ConnectionEventsForTick)
            {
                switch (evt.State)
                {
                    case ConnectionState.State.Connected:
                        SessionState.TriggerStart();
                        break;
                    case ConnectionState.State.Disconnected:
                        if (SessionState.HasStarted)
                        {
                            SessionState.TriggerEnd();
                        }
                        else
                        {
                            SessionState.TriggerFailed(SessionFailure.NoHost);
                        }

                        break;
                    case ConnectionState.State.Unknown:
                    case ConnectionState.State.Connecting:
                    case ConnectionState.State.Handshake:
                    case ConnectionState.State.Approval:
                        break;
                    default:
                        throw new ArgumentOutOfRangeException();
                }
            }
        }
    }
}