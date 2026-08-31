using Unity.Entities;
using Unity.NetCode;
using UnityEngine;
using UnityEngine.UI;

namespace ColonySim.ColonistTypes
{
    /// <summary>
    /// A button that, when clicked, sends a request to the server to cycle the active colonist type.
    /// </summary>
    public sealed class CycleColonistTypeButton : MonoBehaviour
    {
        [SerializeField] private Button button;

        private void Start()
        {
            button.onClick.AddListener(Cycle);
        }

        private static void Cycle()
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
                Debug.LogWarning("[CycleColonistTypeButton] Not connected yet — cycle ignored.");
                return;
            }

            Entity request = entityManager.CreateEntity();
            entityManager.AddComponentData(request, new CycleColonistTypeRpc());
            entityManager.AddComponentData(request, new SendRpcCommandRequest { TargetConnection = Entity.Null });
        }
    }
}