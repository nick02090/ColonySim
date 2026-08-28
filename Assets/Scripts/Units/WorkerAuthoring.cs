using Unity.Entities;
using UnityEngine;

namespace ColonySim.Units
{
    public class WorkerAuthoring : MonoBehaviour
    {
        [SerializeField] [Min(0f)] private float moveSpeed = 3f;

        private class Baker : Baker<WorkerAuthoring>
        {
            public override void Bake(WorkerAuthoring authoring)
            {
                Entity entity = GetEntity(TransformUsageFlags.Dynamic);
                AddComponent<WorkerTag>(entity);
                AddComponent(entity, new MoveSpeed { Value = authoring.moveSpeed });
            }
        }
    }
}