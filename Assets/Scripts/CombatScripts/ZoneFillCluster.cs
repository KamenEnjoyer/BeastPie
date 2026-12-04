using System.Collections.Generic;
using UnityEngine;

public class ZoneFillCluster
{
    [Header("Distribution")] 
    [Min(1)]
    [SerializeField] private int rejectionSamples = 30;
    [Min(1)]
    [SerializeField] private int maxPoints = 500;

    [Header("Spacing")]
    private float spacing;

    [Header("Boundary")]
    private float allowedOverlap;
    private int boundaryCheckPoints = 10;

    [Header("Scale")]
    private float minScale;
    private float maxScale;

    [Header("Rendering")]
    private string sortingLayer = "Background";
    private int sortingOrder = 10;

    private List<Sprite> sprites;

    private class DecorationPoint
    {
        public Vector2 position;
        public Sprite sprite;
        public float radius;
        public float scale;
    }
   
    public void Setup(float spacing = 0.1f, 
                    float minScale = 0.8f, float maxScale = 1.2f,
                    float allowedOverlap = 0.05f)
    {
        this.spacing = spacing;
        this.minScale = minScale;
        this.maxScale = maxScale;
        this.allowedOverlap = allowedOverlap;
    }

    public void Generate(CompositeCollider2D clusterCollider,
                        Transform decorationParent,
                        List<Sprite> sprites)
    {
        if (clusterCollider == null)
        {
            Debug.LogError("ZoneFillCluster: Collider is missing.");
            return;
        }

        if (sprites == null || sprites.Count == 0)
        {
            Debug.LogError("ZoneFillCluster: Sprite list is empty.");
            return;
        }

        this.sprites = sprites;

        Bounds bounds = clusterCollider.bounds;

        List<DecorationPoint> points = new();
        List<int> activePoints = new();

        while (points.Count < maxPoints)
        {
            if (activePoints.Count == 0)
            {
                DecorationPoint firstPoint = null;

                for (int i = 0; i < 1000; i++)
                {
                    Vector2 randomPosition = new Vector2(
                        Random.Range(bounds.min.x, bounds.max.x),
                        Random.Range(bounds.min.y, bounds.max.y)
                    );

                    if (!TryCreatePoint(
                        randomPosition,
                        clusterCollider,
                        decorationParent,
                        out firstPoint))
                    {
                        continue;
                    }

                    if (!HasEnoughSpace(
                        firstPoint.position,
                        firstPoint.radius,
                        points))
                    {
                        firstPoint = null;
                        continue;
                    }

                    break;
                }

                // Не удалось найти новую подходящую область.
                if (firstPoint == null) break;

                points.Add(firstPoint);
                activePoints.Add(points.Count - 1);
            }

            // Poisson Disk Sampling.
            int activeIndex = Random.Range(0, activePoints.Count);
            int pointIndex = activePoints[activeIndex];

            DecorationPoint sourcePoint = points[pointIndex];

            bool foundNewPoint = false;

            for (int attempt = 0; attempt < rejectionSamples; attempt++)
            {
                float angle = Random.Range(0f, Mathf.PI * 2f);

                Vector2 direction = new Vector2(
                    Mathf.Cos(angle),
                    Mathf.Sin(angle)
                );

                Sprite candidateSprite = sprites[Random.Range(0, sprites.Count)];

                float candidateScale = Random.Range(minScale, maxScale);

                float candidateRadius = CalculateRadius(
                    candidateSprite,
                    candidateScale,
                    decorationParent
                );

                float requiredDistance = sourcePoint.radius + candidateRadius + spacing;
                requiredDistance = Mathf.Max(0.02f, requiredDistance);
                float distance = Random.Range(
                    requiredDistance,
                    requiredDistance * 2f
                );

                Vector2 candidatePosition = sourcePoint.position + direction * distance;

                if (!IsSpriteInsideCluster(
                    candidatePosition,
                    candidateRadius,
                    clusterCollider))
                {
                    continue;
                }

                if (!HasEnoughSpace(
                    candidatePosition,
                    candidateRadius,
                    points))
                {
                    continue;
                }

                DecorationPoint newPoint = new()
                {
                    position = candidatePosition,
                    sprite = candidateSprite,
                    radius = candidateRadius,
                    scale = candidateScale
                };

                points.Add(newPoint);
                activePoints.Add(points.Count - 1);

                foundNewPoint = true;
                break;
            }

            if (!foundNewPoint)
            {
                activePoints.RemoveAt(activeIndex);
            }
        }

        // Создание декоративных объектов.
        foreach (DecorationPoint point in points)
        {
            CreateDecoration(point, decorationParent);
        }
    }

    /*public void Generate(CompositeCollider2D clusterCollider, Transform decorationParent, List<Sprite> sprites)
    {
        if (clusterCollider == null)
        {
            Debug.LogError("ZoneFillCluster: Collider is missing.");
            return;
        }

        this.sprites = sprites;
        Bounds bounds = clusterCollider.bounds;

        List<DecorationPoint> points = new();
        List<int> activePoints = new();

        // Initial point
        DecorationPoint firstPoint = null;

        for (int i = 0; i < 1000; i++)
        {
            Vector2 randomPosition = new Vector2(
                Random.Range(bounds.min.x, bounds.max.x),
                Random.Range(bounds.min.y, bounds.max.y)
            );

            if (!TryCreatePoint(randomPosition, clusterCollider, decorationParent, out firstPoint)) continue;

            break;
        }

        if (firstPoint == null) return;

        points.Add(firstPoint);
        activePoints.Add(0);

        // Poisson Disk Sampling
        while (activePoints.Count > 0 && points.Count < maxPoints)
        {
            int activeIndex = Random.Range(0, activePoints.Count);
            int pointIndex = activePoints[activeIndex];

            DecorationPoint sourcePoint = points[pointIndex];

            bool foundNewPoint = false;

            for (int attempt = 0; attempt < rejectionSamples; attempt++)
            {
                float angle = Random.Range(0f, Mathf.PI * 2f);

                Vector2 direction = new Vector2(
                    Mathf.Cos(angle),
                    Mathf.Sin(angle)
                );

                // Select a sprite and calculate its size.
                Sprite candidateSprite = sprites[Random.Range(0, sprites.Count)];
                float candidateScale = Random.Range(minScale, maxScale);
                float candidateRadius = CalculateRadius(candidateSprite, candidateScale, decorationParent);

                // Required distance between centers.
                float requiredDistance = sourcePoint.radius + candidateRadius + spacing;
                requiredDistance = Mathf.Max(0.02f, requiredDistance);
                float distance = Random.Range(requiredDistance, requiredDistance * 2f);

                Vector2 candidatePosition = sourcePoint.position + direction * distance;

                // Check cluster boundary.
                if (!IsSpriteInsideCluster(candidatePosition,
                                        candidateRadius,
                                        clusterCollider))
                {
                    continue;
                }

                // Check distance from other objects.
                if (!HasEnoughSpace(candidatePosition,
                                candidateRadius,
                                points))
                {
                    continue;
                }

                DecorationPoint newPoint = new()
                {
                    position = candidatePosition,
                    sprite = candidateSprite,
                    radius = candidateRadius,
                    scale = candidateScale
                };

                points.Add(newPoint);
                activePoints.Add(points.Count - 1);

                foundNewPoint = true;
                break;
            }

            if (!foundNewPoint)
            {
                activePoints.RemoveAt(activeIndex);
            }
        }

        // Create decorative objects.
        foreach (DecorationPoint point in points)
        {
            CreateDecoration(point, decorationParent);
        }
    }*/

    private bool TryCreatePoint(Vector2 position,
                                CompositeCollider2D collider,
                                Transform parent,
                                out DecorationPoint point)
    {
        point = null;

        Sprite sprite = sprites[Random.Range(0, sprites.Count)];

        float scale = Random.Range(minScale, maxScale); //Надо ли

        float radius = CalculateRadius(sprite, scale, parent);

        if (!IsSpriteInsideCluster(position, radius, collider)) return false;

        point = new DecorationPoint
        {
            position = position,
            sprite = sprite,
            radius = radius,
            scale = scale
        };

        return true;
    }

    private float CalculateRadius(Sprite sprite, float scale, Transform parent)
    {
        Vector2 extents = sprite.bounds.extents;

        float parentScale = Mathf.Max(
            Mathf.Abs(parent.lossyScale.x),
            Mathf.Abs(parent.lossyScale.y)
        );

        return extents.magnitude * scale * parentScale;
    }

    private bool IsSpriteInsideCluster(Vector2 center, float radius, CompositeCollider2D collider)
    {
        // Reduce the checked radius to allow slight
        // visible overlap beyond the cluster boundary.
        radius = Mathf.Max(0f, radius - allowedOverlap);

        // Center must be inside.
        if (!collider.OverlapPoint(center)) return false;

        if (radius <= 0f) return true;

        // Check points around the sprite's bounding circle.
        for (int i = 0; i < boundaryCheckPoints; i++)
        {
            float angle = (Mathf.PI * 2f / boundaryCheckPoints) * i;

            Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));

            Vector2 checkPosition = center + direction * radius;

            if (!collider.OverlapPoint(checkPosition)) return false;
        }

        return true;
    }

    private bool HasEnoughSpace(Vector2 position, float radius, List<DecorationPoint> existingPoints)
    {
        foreach (DecorationPoint existing in existingPoints)
        {
            float requiredDistance = radius + existing.radius + spacing;

            requiredDistance = Mathf.Max(0.02f, requiredDistance);

            float distanceSqr = (position - existing.position).sqrMagnitude;

            if (distanceSqr < requiredDistance * requiredDistance)
            {
                return false;
            }
        }

        return true;
    }

    private void CreateDecoration(DecorationPoint point, Transform parent)
    {
        GameObject decoration = new GameObject("ClusterDecoration_" + point.sprite.name);

        decoration.transform.SetParent(parent, false);

        decoration.transform.position = new Vector3(
            point.position.x,
            point.position.y,
            0f
        );

        decoration.transform.localScale = Vector3.one * point.scale;

        SpriteRenderer renderer = decoration.AddComponent<SpriteRenderer>();

        renderer.sprite = point.sprite;
        renderer.sortingLayerName = sortingLayer;
        renderer.sortingOrder = sortingOrder;
    }
}