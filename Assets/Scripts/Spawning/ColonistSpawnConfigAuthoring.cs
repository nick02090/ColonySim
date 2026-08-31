using Unity.Entities;
using UnityEngine;

namespace ColonySim.Spawning
{
    /// <summary>
    /// Authoring component for <see cref="ColonistSpawnConfig"/>.
    /// </summary>
    public sealed class ColonistSpawnConfigAuthoring : MonoBehaviour
    {
        [SerializeField] private GameObject colonistPrefab;
        [SerializeField] [Min(0f)] private float scatterRadius = 3f;
        [SerializeField] [Min(1)] private int maxCount = 16;
        [SerializeField] [Min(1f)] private float arenaHalfExtent = 20f;

        private sealed class Baker : Baker<ColonistSpawnConfigAuthoring>
        {
            public override void Bake(ColonistSpawnConfigAuthoring authoring)
            {
                if (authoring.colonistPrefab == null)
                {
                    Debug.LogError(
                        $"{nameof(ColonistSpawnConfigAuthoring)} on '{authoring.name}' has no colonist prefab.",
                        authoring);
                    return;
                }

                Entity entity = GetEntity(TransformUsageFlags.None);
                AddComponent(entity, new ColonistSpawnConfig
                {
                    ColonistPrefab = GetEntity(authoring.colonistPrefab, TransformUsageFlags.Dynamic),
                    ScatterRadius = authoring.scatterRadius,
                    MaxCount = authoring.maxCount,
                    ArenaHalfExtent = authoring.arenaHalfExtent
                });
            }
        }
    }
}