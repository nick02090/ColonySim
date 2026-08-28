using Core.EntityPrefabs;
using Unity.Entities;
using UnityEngine;

namespace ColonySim.Spawning
{
    [DisallowMultipleComponent]
    public class UnitBulkSpawnerAuthoring : MonoBehaviour
    {
        [SerializeField] private string prefabKey = PrefabKeys.Worker;

        [SerializeField] [Min(0)] private int count = 1000;

        [SerializeField] [Min(0f)] private float spreadRadius = 25f;

        [SerializeField] private uint randomSeed = 1;

        private class Baker : Baker<UnitBulkSpawnerAuthoring>
        {
            public override void Bake(UnitBulkSpawnerAuthoring authoring)
            {
                if (string.IsNullOrEmpty(authoring.prefabKey))
                {
                    Debug.LogError(
                        $"{nameof(UnitBulkSpawnerAuthoring)} on '{authoring.name}' has no prefab key.",
                        authoring);
                    return;
                }

                Entity loadRequest =
                    CreateAdditionalEntity(TransformUsageFlags.None, false, "UnitBulkSpawner_LoadRequest");
                AddComponent(loadRequest, new EntityPrefabLoadRequest { Key = authoring.prefabKey });

                Entity spawnRequest = GetEntity(TransformUsageFlags.None);
                AddComponent(spawnRequest, new SpawnRequest
                {
                    Key = authoring.prefabKey,
                    Count = authoring.count,
                    Center = authoring.transform.position,
                    SpreadRadius = authoring.spreadRadius,
                    RandomSeed = authoring.randomSeed
                });
            }
        }
    }
}