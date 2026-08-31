using Unity.Collections;
using Unity.Entities;
using Unity.NetCode;

namespace ColonySim.Networking
{
    /// <summary>
    /// Watches the outcome of the server's listen request and reports a session failure when the
    /// socket could not be bound (for example, another host already owns the port).
    /// </summary>
    [WorldSystemFilter(WorldSystemFilterFlags.ServerSimulation)]
    [UpdateInGroup(typeof(SimulationSystemGroup))]
    public partial struct ServerListenResultSystem : ISystem
    {
        private EntityQuery _listenResultQuery;

        public void OnCreate(ref SystemState state)
        {
            _listenResultQuery = new EntityQueryBuilder(Allocator.Temp)
                .WithAll<NetworkStreamRequestListenResult>()
                .Build(ref state);
            state.RequireForUpdate(_listenResultQuery);
        }

        public void OnUpdate(ref SystemState state)
        {
            using NativeArray<NetworkStreamRequestListenResult> results =
                _listenResultQuery.ToComponentDataArray<NetworkStreamRequestListenResult>(Allocator.Temp);

            bool listenFailed = false;
            foreach (NetworkStreamRequestListenResult result in results)
            {
                if (result.RequestState == NetworkStreamRequestListenResult.State.Pending)
                {
                    return;
                }

                if (result.RequestState != NetworkStreamRequestListenResult.State.Succeeded)
                {
                    listenFailed = true;
                }
            }

            state.EntityManager.RemoveComponent<NetworkStreamRequestListenResult>(_listenResultQuery);

            if (listenFailed)
            {
                SessionState.TriggerFailed(SessionFailure.HostUnavailable);
            }
        }
    }
}