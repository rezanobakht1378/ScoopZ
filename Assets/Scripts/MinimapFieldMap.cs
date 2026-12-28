using UnityEngine;

namespace ScoopZ
{
    [DisallowMultipleComponent]
    public sealed class MinimapFieldMap : MonoBehaviour
    {
        [SerializeField] private Transform[] fieldPoints = new Transform[8];

        public Transform[] FieldPoints => fieldPoints;

        public void Configure(Transform[] points)
        {
            fieldPoints = points;
        }

        public bool TryGetRandomPoint(
            float areaScale,
            float worldY,
            out Vector3 point)
        {
            return TryGetRandomPoint(areaScale, 0f, worldY, out point);
        }

        public bool TryGetRandomPoint(
            float areaScale,
            float minimumRadiusScale,
            float worldY,
            out Vector3 point)
        {
            point = Vector3.zero;
            if (!TryGetCenter(out Vector2 center))
            {
                return false;
            }

            float scale = Mathf.Clamp(areaScale, 0.1f, 1f);
            float innerScale = Mathf.Clamp(minimumRadiusScale, 0f, scale);
            for (int attempt = 0; attempt < 24; attempt++)
            {
                float angle = Random.Range(0f, Mathf.PI * 2f);
                if (!TryGetEdgeRadius(center, angle, out float edgeRadius))
                {
                    continue;
                }

                float innerRadius = edgeRadius * innerScale;
                float outerRadius = edgeRadius * scale;
                float radius = Mathf.Lerp(
                    innerRadius,
                    outerRadius,
                    Mathf.Sqrt(Random.value));
                point = new Vector3(
                    center.x + Mathf.Sin(angle) * radius,
                    worldY,
                    center.y + Mathf.Cos(angle) * radius);
                return true;
            }

            point = new Vector3(center.x, worldY, center.y);
            return true;
        }

        public bool Contains(Vector3 worldPosition, float areaScale)
        {
            if (!TryGetCenter(out Vector2 center))
            {
                return false;
            }

            Vector2 point = new Vector2(worldPosition.x, worldPosition.z);
            Vector2 offset = point - center;
            float distance = offset.magnitude;
            if (distance <= 0.0001f)
            {
                return true;
            }

            float angle = Mathf.Atan2(offset.x, offset.y);
            if (!TryGetEdgeRadius(center, angle, out float edgeRadius))
            {
                return false;
            }

            float scale = Mathf.Clamp(areaScale, 0.1f, 1f);
            return distance <= edgeRadius * scale + 0.001f;
        }

        public bool TryClampToArea(
            Vector3 worldPosition,
            float areaScale,
            out Vector3 clamped)
        {
            clamped = worldPosition;
            if (!TryGetCenter(out Vector2 center))
            {
                return false;
            }

            Vector2 point = new Vector2(worldPosition.x, worldPosition.z);
            Vector2 offset = point - center;
            float distance = offset.magnitude;
            if (distance <= 0.0001f)
            {
                return true;
            }

            float angle = Mathf.Atan2(offset.x, offset.y);
            if (!TryGetEdgeRadius(center, angle, out float edgeRadius))
            {
                return false;
            }

            float maxDistance =
                edgeRadius * Mathf.Clamp(areaScale, 0.1f, 1f);
            if (distance <= maxDistance)
            {
                return true;
            }

            Vector2 limited =
                center + offset / distance * maxDistance;
            clamped = new Vector3(
                limited.x,
                worldPosition.y,
                limited.y);
            return true;
        }

        public Vector2 WorldToNormalized(Vector3 worldPosition)
        {
            if (!TryGetCenter(out Vector2 center))
            {
                return Vector2.zero;
            }

            Vector2 point = new Vector2(worldPosition.x, worldPosition.z);
            Vector2 offset = point - center;
            float distance = offset.magnitude;
            if (distance <= 0.0001f)
            {
                return Vector2.zero;
            }

            float angle = Mathf.Atan2(offset.x, offset.y);
            if (!TryGetEdgeRadius(center, angle, out float edgeRadius) ||
                edgeRadius <= 0.0001f)
            {
                return Vector2.zero;
            }

            float ratio = Mathf.Clamp01(distance / edgeRadius);
            return new Vector2(Mathf.Sin(angle), Mathf.Cos(angle)) * ratio;
        }

        private bool TryGetCenter(out Vector2 center)
        {
            center = Vector2.zero;
            int count = 0;
            if (fieldPoints == null)
            {
                return false;
            }

            for (int i = 0; i < fieldPoints.Length; i++)
            {
                if (fieldPoints[i] == null)
                {
                    continue;
                }

                center += new Vector2(
                    fieldPoints[i].position.x,
                    fieldPoints[i].position.z);
                count++;
            }

            if (count < 3)
            {
                return false;
            }

            center /= count;
            return true;
        }

        private bool TryGetEdgeRadius(
            Vector2 center,
            float angle,
            out float edgeRadius)
        {
            edgeRadius = 0f;
            int count = fieldPoints.Length;
            int firstIndex = -1;
            int secondIndex = -1;
            float firstDelta = float.MaxValue;
            float secondDelta = float.MaxValue;

            for (int i = 0; i < count; i++)
            {
                if (fieldPoints[i] == null)
                {
                    continue;
                }

                Vector2 point = new Vector2(
                    fieldPoints[i].position.x,
                    fieldPoints[i].position.z);
                float pointAngle =
                    Mathf.Atan2(point.x - center.x, point.y - center.y);
                float delta = Mathf.Abs(Mathf.DeltaAngle(
                    angle * Mathf.Rad2Deg,
                    pointAngle * Mathf.Rad2Deg));
                if (delta < firstDelta)
                {
                    secondDelta = firstDelta;
                    secondIndex = firstIndex;
                    firstDelta = delta;
                    firstIndex = i;
                }
                else if (delta < secondDelta)
                {
                    secondDelta = delta;
                    secondIndex = i;
                }
            }

            if (firstIndex < 0 || secondIndex < 0)
            {
                return false;
            }

            Vector2 first = new Vector2(
                fieldPoints[firstIndex].position.x,
                fieldPoints[firstIndex].position.z);
            Vector2 second = new Vector2(
                fieldPoints[secondIndex].position.x,
                fieldPoints[secondIndex].position.z);
            Vector2 direction = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle));
            if (!TryRaySegmentDistance(center, direction, first, second, out edgeRadius))
            {
                edgeRadius = Vector2.Distance(center, first);
            }

            return edgeRadius > 0.0001f;
        }

        private static bool TryRaySegmentDistance(
            Vector2 origin,
            Vector2 direction,
            Vector2 start,
            Vector2 end,
            out float distance)
        {
            distance = 0f;
            Vector2 segment = end - start;
            float denominator =
                direction.x * segment.y - direction.y * segment.x;
            if (Mathf.Abs(denominator) < 0.0001f)
            {
                return false;
            }

            Vector2 toStart = start - origin;
            float rayDistance =
                (toStart.x * segment.y - toStart.y * segment.x) /
                denominator;
            float segmentT =
                (toStart.x * direction.y - toStart.y * direction.x) /
                denominator;
            if (rayDistance < 0f || segmentT < 0f || segmentT > 1f)
            {
                return false;
            }

            distance = rayDistance;
            return true;
        }

        private void OnDrawGizmos()
        {
            if (fieldPoints == null)
            {
                return;
            }

            Gizmos.color = new Color(1f, 0.35f, 0.2f, 0.95f);
            Transform previous = null;
            Transform first = null;
            for (int i = 0; i < fieldPoints.Length; i++)
            {
                Transform point = fieldPoints[i];
                if (point == null)
                {
                    continue;
                }

                Gizmos.DrawSphere(point.position, 0.28f);
                if (first == null)
                {
                    first = point;
                }

                if (previous != null)
                {
                    Gizmos.DrawLine(previous.position, point.position);
                }

                previous = point;
            }

            if (previous != null && first != null)
            {
                Gizmos.DrawLine(previous.position, first.position);
            }
        }
    }
}
