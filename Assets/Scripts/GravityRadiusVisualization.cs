using System.Collections.Generic;
using UnityEngine;

/// \brief Podgląd zasięgu grawitacji.
public class GravityRadiusVisualization : MonoBehaviour
{
    /// \brief Widoczność zasięgu grawitacji.
    public bool showGravityRadius = true;
    /// \brief Materiał linii zasięgu.
    public Material lineMaterial;
    /// \brief Kolor linii zasięgu.
    public Color radiusColor = new Color(0.3f, 1f, 0.6f, 0.65f);
    /// \brief Grubość linii zasięgu.
    [Min(0.001f)] public float lineWidth = 0.04f;
    /// \brief Liczba odcinków okręgu.
    [Range(16, 128)] public int segments = 64;

    /// \brief Dane wizualizacji zasięgu.
    private class RadiusVisual
    {
        /// \brief Rodzic linii zasięgu.
        public GameObject root;
        /// \brief Okręgi zasięgu.
        public LineRenderer[] circles = new LineRenderer[3];
        /// \brief Zapamiętany zasięg.
        public float range = -1f;
        /// \brief Liczba odcinków okręgu.
        public int segments;
    }

    /// \brief Wizualizacje źródeł.
    private readonly Dictionary<GravitySource, RadiusVisual> visuals =
        new Dictionary<GravitySource, RadiusVisual>();
    /// \brief Aktywne źródła.
    private readonly HashSet<GravitySource> activeSources = new HashSet<GravitySource>();
    /// \brief Źródła do usunięcia.
    private readonly List<GravitySource> removeList = new List<GravitySource>();

    /// \brief Odświeża zasięgi grawitacji.
    void LateUpdate()
    {
        if (!showGravityRadius || lineMaterial == null)
        {
            // Wizualizacja źródła.
            foreach (RadiusVisual visual in visuals.Values)
                visual.root.SetActive(false);
            return;
        }

        activeSources.Clear();
        // Bieżące źródło.
        foreach (GravitySource source in FindObjectsByType<GravitySource>(FindObjectsSortMode.None))
        {
            // Zerowy zasięg oznacza brak limitu.
            if (!source.isActiveAndEnabled || !source.enabledGravity ||
                source.range <= 0f || float.IsNaN(source.range) || float.IsInfinity(source.range))
                continue;

            activeSources.Add(source);
            // Wizualizacja źródła.
            if (!visuals.TryGetValue(source, out RadiusVisual visual))
            {
                visual = CreateVisual(source);
                visuals.Add(source, visual);
            }

            visual.root.SetActive(true);
            visual.root.transform.position = source.Center;
            // Liczba odcinków.
            int count = Mathf.Clamp(segments, 16, 128);
            if (visual.range != source.range || visual.segments != count)
            {
                // Indeks osi.
                for (int axis = 0; axis < 3; axis++)
                    DrawCircle(visual.circles[axis], source.range, count, axis);
                visual.range = source.range;
                visual.segments = count;
            }

            // Komponent linii.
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
        // Źródło z wizualizacją.
        foreach (var pair in visuals)
        {
            if (!activeSources.Contains(pair.Key))
            {
                pair.Value.root.SetActive(false);
                Destroy(pair.Value.root);
                removeList.Add(pair.Key);
            }
        }
        // Bieżące źródło.
        foreach (GravitySource source in removeList)
            visuals.Remove(source);
    }

    /// \brief Tworzy wizualizację zasięgu.
    /// \param source Źródło grawitacji.
    /// \return Nowa wizualizacja.
    RadiusVisual CreateVisual(GravitySource source)
    {
        // Wizualizacja źródła.
        RadiusVisual visual = new RadiusVisual();
        visual.root = new GameObject(source.name + " - Gravity Radius");
        // Oddzielny rodzic uniezależnia zasięg od skali źródła.
        visual.root.transform.position = source.Center;

        // Indeks iteracji.
        for (int i = 0; i < 3; i++)
        {
            // Linia okręgu.
            GameObject circle = new GameObject("Radius Circle " + i);
            circle.transform.SetParent(visual.root.transform, false);
            // Komponent linii.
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

    /// \brief Rysuje okrąg zasięgu.
    /// \param line Komponent linii.
    /// \param radius Promień okręgu.
    /// \param count Liczba odcinków.
    /// \param axis Oś prostopadła.
    void DrawCircle(LineRenderer line, float radius, int count, int axis)
    {
        line.positionCount = count;
        // Indeks iteracji.
        for (int i = 0; i < count; i++)
        {
            // Kąt punktu.
            float angle = i * 2f * Mathf.PI / count;
            // Pierwsza współrzędna okręgu.
            float x = Mathf.Cos(angle) * radius;
            // Druga współrzędna okręgu.
            float y = Mathf.Sin(angle) * radius;

            // Punkt okręgu.
            Vector3 point = axis == 0 ? new Vector3(x, y, 0f) :
                            axis == 1 ? new Vector3(x, 0f, y) :
                                        new Vector3(0f, x, y);
            line.SetPosition(i, point);
        }
    }

    /// \brief Przełącza widoczność zasięgu.
    /// \param value Stan widoczności.
    public void SetShowGravityRadius(bool value)
    {
        showGravityRadius = value;
        if (!value)
            // Wizualizacja źródła.
            foreach (RadiusVisual visual in visuals.Values)
                visual.root.SetActive(false);
    }

    /// \brief Usuwa wizualizacje zasięgu.
    void OnDisable()
    {
        // Wizualizacja źródła.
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
