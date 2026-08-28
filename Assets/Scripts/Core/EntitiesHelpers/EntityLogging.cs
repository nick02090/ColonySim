using Unity.Collections;
using UnityEngine;

namespace Core.EntitiesHelpers
{
    /// <summary>
    /// Burst-compatible logging helpers for ECS systems and jobs.
    /// </summary>
    public static class EntityLogging
    {
        /// <summary>
        /// Logs a warning whose <paramref name="format"/> string interpolates a single <see cref="FixedString64Bytes"/>
        /// argument at <c>{0}</c>.
        /// </summary>
        public static void LogWarning(in FixedString128Bytes format, in FixedString64Bytes arg0)
        {
            FixedString512Bytes message = default;
            message.AppendFormat(format, arg0);
            Debug.LogWarning(message);
        }
    }
}