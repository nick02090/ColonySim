using System.Collections;
using System.Collections.Generic;
using Unity.Entities;
using Unity.NetCode;
using Unity.Networking.Transport;
using Unity.Scenes;
using UnityEngine;

namespace ColonySim.Networking
{
    /// <summary>
    /// Controls the network connection lifecycle for hosting and joining multiplayer sessions.
    /// </summary>
    public sealed class NetworkConnectionController : MonoBehaviour
    {
        [SerializeField] private ushort port = 7979;
        [SerializeField] private SubScene gameContent;

        private bool _sessionActive;

        private void OnEnable()
        {
            SessionState.Failed += OnSessionFailed;
        }

        private void OnDisable()
        {
            SessionState.Failed -= OnSessionFailed;
        }

        /// <summary>
        /// Begins a new network session and hosts a server on the local machine, then connects a client to that server.
        /// </summary>
        public void Host()
        {
            if (!BeginSession())
            {
                return;
            }

            World server = ClientServerBootstrap.CreateServerWorld("ServerWorld");
            World client = ClientServerBootstrap.CreateClientWorld("ClientWorld");
            DisposeLocalWorld(client);

            RequestListen(server, NetworkEndpoint.AnyIpv4.WithPort(port));
            RequestConnect(client, NetworkEndpoint.LoopbackIpv4.WithPort(port));

            LoadGameContent(server);
            LoadGameContent(client);
        }

        /// <summary>
        /// Begins a new network session and connects to a server running on the local machine.
        /// </summary>
        public void Join()
        {
            if (!BeginSession())
            {
                return;
            }

            World client = ClientServerBootstrap.CreateClientWorld("ClientWorld");
            DisposeLocalWorld(client);

            RequestConnect(client, NetworkEndpoint.LoopbackIpv4.WithPort(port));

            LoadGameContent(client);
        }

        /// <summary>
        /// Begins a new network session if one is not already active. Resets the session state and marks the session as active.
        /// </summary>
        private bool BeginSession()
        {
            if (_sessionActive)
            {
                return false;
            }

            if (gameContent == null)
            {
                Debug.LogError("[NetworkConnectionController] No game content SubScene assigned.");
                return false;
            }

            SessionState.Reset();
            _sessionActive = true;
            return true;
        }

        /// <summary>
        /// Disposes of the local default world if it is a plain game world (not a Netcode client/server world) and
        /// repoints the default world to the specified world.
        /// </summary>
        private static void DisposeLocalWorld(World repointDefaultTo)
        {
            World local = World.DefaultGameObjectInjectionWorld;

            if (local == null || !local.IsCreated || local.Flags != WorldFlags.Game)
            {
                return;
            }

            ScriptBehaviourUpdateOrder.RemoveWorldFromCurrentPlayerLoop(local);
            local.Dispose();
            World.DefaultGameObjectInjectionWorld = repointDefaultTo;
        }

        /// <summary>
        /// Loads the specified game content SubScene into the given world and adds a marker entity to indicate that the scene has been loaded.
        /// </summary>
        private void LoadGameContent(World world)
        {
            Entity scene = SceneSystem.LoadSceneAsync(world.Unmanaged, gameContent.SceneGUID);
            Entity marker = world.EntityManager.CreateEntity();
            world.EntityManager.AddComponentData(marker, new GameContentScene { Scene = scene });
        }

        /// <summary>
        /// Handles a failed host or join attempt by returning the application to its pre-session
        /// state. The teardown is deferred by one frame because the signal originates from inside a
        /// Netcode world's system update, which cannot dispose its own world.
        /// </summary>
        private void OnSessionFailed(SessionFailure failure)
        {
            if (!_sessionActive)
            {
                return;
            }

            _sessionActive = false;
            StartCoroutine(TearDownNextFrame());
        }

        private IEnumerator TearDownNextFrame()
        {
            yield return null;
            TearDownSession();
        }

        /// <summary>
        /// Disposes any Netcode client/server worlds, recreates a fresh local world, and clears the
        /// session state so hosting or joining can be attempted again.
        /// </summary>
        private void TearDownSession()
        {
            List<World> netcodeWorlds = new();
            foreach (World world in World.All)
            {
                if (world.IsServer() || world.IsClient())
                {
                    netcodeWorlds.Add(world);
                }
            }

            foreach (World world in netcodeWorlds)
            {
                ScriptBehaviourUpdateOrder.RemoveWorldFromCurrentPlayerLoop(world);
                world.Dispose();
            }

            World local = ClientServerBootstrap.CreateLocalWorld("Default World");
            World.DefaultGameObjectInjectionWorld = local;

            SessionState.Reset();
            _sessionActive = false;
        }

        /// <summary>
        /// Requests the specified world to listen for incoming network connections on the given endpoint.
        /// The <see cref="NetworkStreamRequestListenResult"/> cleanup component lets
        /// <see cref="ServerListenResultSystem"/> observe whether the socket bound successfully.
        /// </summary>
        private static void RequestListen(World world, NetworkEndpoint endpoint)
        {
            Entity request = world.EntityManager.CreateEntity();
            world.EntityManager.AddComponentData(request, new NetworkStreamRequestListen { Endpoint = endpoint });
            world.EntityManager.AddComponentData(request, new NetworkStreamRequestListenResult());
        }

        /// <summary>
        /// Requests the specified world to connect to a remote network endpoint.
        /// </summary>
        private static void RequestConnect(World world, NetworkEndpoint endpoint)
        {
            Entity request = world.EntityManager.CreateEntity();
            world.EntityManager.AddComponentData(request, new NetworkStreamRequestConnect { Endpoint = endpoint });
        }
    }
}