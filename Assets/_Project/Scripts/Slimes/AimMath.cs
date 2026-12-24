using System.Collections.Generic;
using UnityEngine;

namespace GooGlory
{
    /// <summary>Aim assist: picks the candidate closest to the aim line inside a cone. Pure logic, unit-testable.</summary>
    public static class AimMath
    {
        /// <param name="coneDegrees">Total cone width centered on <paramref name="forward"/>.</param>
        /// <returns>true if a candidate was found; <paramref name="direction"/> then points at it (flat, normalized).</returns>
        public static bool TryPickTarget(Vector3 origin, Vector3 forward, IReadOnlyList<Vector3> candidates,
            float coneDegrees, float range, out Vector3 direction, out float distance)
        {
            direction = forward;
            distance = 0f;

            forward.y = 0f;
            if (forward.sqrMagnitude < 1e-4f || candidates == null) return false;
            forward.Normalize();

            float half = coneDegrees * 0.5f;
            float bestAngle = float.MaxValue;
            bool found = false;

            for (int i = 0; i < candidates.Count; i++)
            {
                Vector3 to = candidates[i] - origin;
                to.y = 0f;
                float d = to.magnitude;
                if (d < 0.01f || d > range) continue;

                float angle = Vector3.Angle(forward, to);
                if (angle > half || angle >= bestAngle) continue;

                bestAngle = angle;
                direction = to / d;
                distance = d;
                found = true;
            }
            return found;
        }
    }
}
