using Unity.Entities;
using Unity.Mathematics;
using Unity.NetCode;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace ColonySim.Deploy
{
    /// <summary>
    /// Component that listens for mouse clicks and sends <see cref="DeploySquadRpc"/> requests to the server.
    /// </summary>
    public sealed class DeployInputController : MonoBehaviour
    {
        [SerializeField] [Min(1)] private int squadCount = 6;
        [SerializeField] private float groundHeight;

        private Camera _mainCamera;

        private void Awake()
        {
            _mainCamera = Camera.main;
        }

        private void Update()
        {
            Mouse mouse = Mouse.current;
            if (mouse == null || !mouse.leftButton.wasPressedThisFrame)
            {
                return;
            }

            if (EventSystem.current && EventSystem.current.IsPointerOverGameObject())
            {
                return;
            }

            if (!_mainCamera)
            {
                return;
            }

            Ray ray = _mainCamera.ScreenPointToRay(mouse.position.ReadValue());
            Plane ground = new(Vector3.up, new Vector3(0f, groundHeight, 0f));
            if (!ground.Raycast(ray, out float distance))
            {
                return;
            }

            SendDeploy(ray.GetPoint(distance), squadCount);
        }

        /// <summary>
        /// Sends a <see cref="DeploySquadRpc"/> to the server requesting a squad of <paramref name="count"/>
        /// colonists at <paramref name="point"/>. No-op until the client world has a <see cref="NetworkId"/>.
        /// </summary>
        private static void SendDeploy(float3 point, int count)
        {
            World clientWorld = ClientServerBootstrap.ClientWorld;
            if (clientWorld is not { IsCreated: true })
            {
                return;
            }

            EntityManager entityManager = clientWorld.EntityManager;

            using EntityQuery connectionQuery = entityManager.CreateEntityQuery(ComponentType.ReadOnly<NetworkId>());
            if (connectionQuery.IsEmpty)
            {
                Debug.LogWarning("[DeployInputController] Not connected yet — deploy click ignored.");
                return;
            }

            Entity request = entityManager.CreateEntity();
            entityManager.AddComponentData(request, new DeploySquadRpc { Position = point, Count = count });
            entityManager.AddComponentData(request, new SendRpcCommandRequest { TargetConnection = Entity.Null });
        }
    }
}