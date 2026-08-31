using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

namespace ColonySim.Colonists
{
    /// <summary>
    /// Authoring component for a colonist entity.
    /// </summary>
    public sealed class ColonistAuthoring : MonoBehaviour
    {
        [SerializeField] [Min(0f)] private float moveSpeed = 3f;
        [SerializeField] [Min(0f)] private float lifetimeSeconds = 10f;

        private sealed class Baker : Baker<ColonistAuthoring>
        {
            public override void Bake(ColonistAuthoring authoring)
            {
                Entity entity = GetEntity(TransformUsageFlags.Dynamic);
                AddComponent(entity, new Colonist { MoveSpeed = authoring.moveSpeed });

                AddComponent(entity, new ColonistType { Value = 0 });

                AddComponent(entity, new MoveHeading { Value = new float3(0f, 0f, 1f) });
                AddComponent(entity, new ColonistLifetime { Remaining = authoring.lifetimeSeconds });
            }
        }
    }
}