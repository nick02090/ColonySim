using Unity.Entities;
using Unity.Mathematics;
using Unity.Rendering;
using UnityEngine;

namespace ColonySim.Colonists
{
    /// <summary>
    /// Authoring component for the visual representation of a colonist.
    /// </summary>
    public sealed class ColonistVisualAuthoring : MonoBehaviour
    {
        private sealed class Baker : Baker<ColonistVisualAuthoring>
        {
            public override void Bake(ColonistVisualAuthoring authoring)
            {
                Entity entity = GetEntity(TransformUsageFlags.Dynamic);
                AddComponent<ColonistVisualTag>(entity);
                AddComponent(entity, new URPMaterialPropertyBaseColor { Value = new float4(1f, 1f, 1f, 1f) });
            }
        }
    }
}