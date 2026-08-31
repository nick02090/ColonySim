using Unity.Entities;

namespace ColonySim.Spawning
{
    /// <summary>
    /// Configuration component for colonist spawning.
    /// </summary>
    public struct ColonistSpawnConfig : IComponentData
    {
        public Entity ColonistPrefab;
        public float ScatterRadius;
        public int MaxCount;
        public float ArenaHalfExtent;
    }
}