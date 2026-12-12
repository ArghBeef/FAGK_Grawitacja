using System.Collections.Generic;
using UnityEngine;

public class GravityRadiusVisualization : MonoBehaviour
{
    public bool showGravityRadius = true;
    public Material lineMaterial;
    public Color radiusColor = new Color(0.3f, 1f, 0.6f, 0.65f);
    [Min(0.001f)] public float lineWidth = 0.04f;
    [Range(16, 128)] public int segments = 64;

    private class RadiusVisual
    {
        public GameObject root;
        public LineRenderer[] circles = new LineRenderer[3];
        public float range = -1f;
        public int segments;
    }

    private readonly Dictionary<GravitySource, RadiusVisual> visuals =
        new Dictionary<GravitySource, RadiusVisual>();
    private readonly HashSet<GravitySource> activeSources = new HashSet<GravitySource>();
    private readonly List<GravitySource> removeList = new List<GravitySource>();

    void LateUpdate()
    {
        if (!showGravityRadius || lineMaterial == null)
        {
            foreach (RadiusVisual visual in visuals.Values)
                visual.root.SetActive(false);
            return;
        }

        activeSources.Clear();
        foreach (GravitySource source in FindObjectsByType<GravitySource>(FindObjectsSortMode.None))
        {
            // A range of zero means unlimited gravity in GravitySource.cs.
            if (!source.isActiveAndEnabled || !source.enabledGravity ||
                source.range <= 0f || float.IsNaN(source.range) || float.IsInfinity(source.range))
                continue;

            activeSources.Add(source);
            if (!visuals.TryGetValue(source, out RadiusVisual visual))
            {
                visual = CreateVisual(source);
                visuals.Add(source, visual);
            }

            visual.root.SetActive(true);
            visual.root.transform.position = source.Center;
            int count = Mathf.Clamp(segments, 16, 128);
            if (visual.range != source.range || visual.segments != count)
            {
                for (int axis = 0; axis < 3; axis++)
                    DrawCircle(visual.circles[axis], source.range, count, axis);
                visual.range = source.range;
                visual.segments = count;
            }

            foreach (LineRenderer line in visual.circles)
            {
                line.sharedMaterial = lineMaterial;
                line.startColor = radiusColor;
                line.endColor = radiusColor;
                line.startWidth = lineWidth;
                line.endWidth = lineWidth;
            }
        }

        removeList.Clear();
        foreach (var pair in visuals)
        {
            if (!activeSources.Contains(pair.Key))
            {
                pair.Value.root.SetActive(false);
                Destroy(pair.Value.root);
                removeList.Add(pair.Key);
            }
        }
        foreach (GravitySource source in removeList)
            visuals.Remove(source);
    }

    RadiusVisual CreateVisual(GravitySource source)
    {
        RadiusVisual visual = new RadiusVisual();
        visual.root = new GameObject(source.name + " - Gravity Radius");
        // Independent root keeps the radius unaffected by the source's scale.
        visual.root.transform.position = source.Center;

        for (int i = 0; i < 3; i++)
        {
            GameObject circle = new GameObject("Radius Circle " + i);
            circle.transform.SetParent(visual.root.transform, false);
            LineRenderer line = circle.AddComponent<LineRenderer>();
            line.useWorldSpace = false;
            line.loop = true;
            line.sharedMaterial = lineMaterial;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            visual.circles[i] = line;
        }
        return visual;
    }

    void DrawCircle(LineRenderer line, float radius, int count, int axis)
    {
        line.positionCount = count;
        for (int i = 0; i < count; i++)
        {
            float angle = i * 2f * Mathf.PI / count;
            float x = Mathf.Cos(angle) * radius;
            float y = Mathf.Sin(angle) * radius;

            Vector3 point = axis == 0 ? new Vector3(x, y, 0f) :
                            axis == 1 ? new Vector3(x, 0f, y) :
                                        new Vector3(0f, x, y);
            line.SetPosition(i, point);
        }
    }

    public void SetShowGravityRadius(bool value)
    {
        showGravityRadius = value;
        if (!value)
            foreach (RadiusVisual visual in visuals.Values)
                visual.root.SetActive(false);
    }

    void OnDisable()
    {
        foreach (RadiusVisual visual in visuals.Values)
        {
            if (visual.root != null)
            {
                visual.root.SetActive(false);
                Destroy(visual.root);
            }
        }
        visuals.Clear();
        activeSources.Clear();
        removeList.Clear();
    }
}
