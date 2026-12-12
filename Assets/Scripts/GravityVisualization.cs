using System.Collections.Generic;
using UnityEngine;

/// \brief Wizualizacja sił grawitacji.
[RequireComponent(typeof(GravityManager))]
public class GravityVisualization : MonoBehaviour
{
    /// \brief Widoczność śladów ruchu.
    [Header("Widoczność")]
    public bool showTrails = true;
    /// \brief Widoczność wektorów sił.
    public bool showForces = true;
    /// \brief Kamera sceny.
    public Camera sceneCamera;
    /// \brief Materiał linii podglądu.
    public Material lineMaterial;

    /// \brief Kolor śladu.
    [Header("Ślady ruchu")]
    public Color trailColor = new Color(0.2f, 0.65f, 1f);
    /// \brief Czas widoczności śladu.
    [Min(0.01f)] public float trailTime = 8f;
    /// \brief Szerokość śladu.
    [Min(0.001f)] public float trailWidth = 0.06f;
    /// \brief Minimalny odstęp punktów.
    [Min(0.001f)] public float minVertexDistance = 0.05f;

    /// \brief Kolor strzałki siły.
    [Header("Strzałki sił")]
    public Color forceColor = new Color(1f, 0.25f, 0.25f);
    /// \brief Skala strzałki siły.
    [Min(0)] public float forceScale = 0.1f;
    /// \brief Maksymalna długość strzałki.
    [Min(0.01f)] public float maxArrowLength = 8f;
    /// \brief Grubość linii strzałki.
    [Min(0.001f)] public float arrowWidth = 0.04f;
    /// \brief Rozmiar grotu strzałki.
    [Min(0.001f)] public float arrowHeadSize = 0.25f;

    /// \brief Dane wizualizacji obiektu.
    private class Visual
    {
        /// \brief Rodzic elementów podglądu.
        public GameObject root;
        /// \brief Komponent śladu.
        public TrailRenderer trail;
        /// \brief Linia strzałki.
        public LineRenderer arrow;
        /// \brief Ostatnia siła grawitacji.
        public Vector3 force;
    }

    /// \brief Wizualizacje obiektów.
    private readonly Dictionary<PhysicsObject, Visual> visuals = new Dictionary<PhysicsObject, Visual>();
    /// \brief Obiekty do usunięcia.
    private readonly List<PhysicsObject> removeList = new List<PhysicsObject>();
    /// \brief Menedżer grawitacji.
    private GravityManager gravityManager;

    /// \brief Pobiera menedżer grawitacji.
    void Awake()
    {
        gravityManager = GetComponent<GravityManager>();
        if (lineMaterial == null)
            Debug.LogWarning("GravityVisualization: assign a vertex-color line material in the Inspector.", this);
    }

    /// \brief Zapisuje siłę grawitacji.
    /// \param obj Obiekt fizyczny.
    /// \param force Przyłożona siła.
    public void RecordForce(PhysicsObject obj, Vector3 force)
    {
        if (lineMaterial == null || !isActiveAndEnabled) return;

        // Wizualizacja obiektu.
        if (!visuals.TryGetValue(obj, out Visual visual))
        {
            if (!showTrails && !showForces) return;
            visual = CreateVisual(obj);
            visuals.Add(obj, visual);
        }

        visual.force = force;
    }

    /// \brief Tworzy wizualizację obiektu.
    /// \param obj Obiekt fizyczny.
    /// \return Nowa wizualizacja.
    Visual CreateVisual(PhysicsObject obj)
    {
        // Rodzic wizualizacji.
        GameObject root = new GameObject(obj.name + " - Gravity Visuals");
        root.transform.SetParent(transform, true);
        root.transform.position = obj.Body.worldCenterOfMass;

        // Obiekt śladu.
        GameObject trailObject = new GameObject("Motion Trail");
        trailObject.transform.SetParent(root.transform, false);
        // Komponent śladu.
        TrailRenderer trail = trailObject.AddComponent<TrailRenderer>();
        trail.sharedMaterial = lineMaterial;
        trail.emitting = false;
        trail.enabled = false;
        trail.autodestruct = false;
        trail.time = trailTime;
        trail.minVertexDistance = minVertexDistance;
        trail.startWidth = trailWidth;
        trail.endWidth = 0f;
        trail.startColor = trailColor;
        // Przezroczysty kolor końcowy.
        Color transparent = trailColor;
        transparent.a = 0f;
        trail.endColor = transparent;
        trail.Clear();

        // Obiekt strzałki.
        GameObject arrowObject = new GameObject("Gravity Force Arrow");
        arrowObject.transform.SetParent(root.transform, false);
        // Linia strzałki.
        LineRenderer arrow = arrowObject.AddComponent<LineRenderer>();
        arrow.sharedMaterial = lineMaterial;
        arrow.useWorldSpace = true;
        arrow.positionCount = 5;
        arrow.enabled = false;
        arrow.startWidth = arrowWidth;
        arrow.endWidth = arrowWidth;
        arrow.startColor = forceColor;
        arrow.endColor = forceColor;

        return new Visual { root = root, trail = trail, arrow = arrow };
    }

    /// \brief Odświeża wizualizację grawitacji.
    void LateUpdate()
    {
        // Kamera widoku.
        Camera cam = sceneCamera != null ? sceneCamera : Camera.main;
        removeList.Clear();

        // Obiekt z wizualizacją.
        foreach (KeyValuePair<PhysicsObject, Visual> pair in visuals)
        {
            // Bieżący obiekt.
            PhysicsObject obj = pair.Key;
            // Wizualizacja obiektu.
            Visual visual = pair.Value;

            if (obj == null || !obj.isActiveAndEnabled || !obj.isPhysics ||
                obj.Body == null || obj.Body.isKinematic)
            {
                visual.root.SetActive(false);
                Destroy(visual.root);
                removeList.Add(obj);
                continue;
            }

            // Początek strzałki.
            Vector3 origin = obj.Body.worldCenterOfMass;
            visual.root.transform.position = origin;
            UpdateTrail(visual.trail);

            // Wektor siły.
            Vector3 force = gravityManager.isActiveAndEnabled && Time.timeScale > 0f
                ? visual.force : Vector3.zero;
            UpdateArrow(visual.arrow, origin, force, cam);
        }

        // Bieżący obiekt.
        foreach (PhysicsObject obj in removeList)
            visuals.Remove(obj);
    }

    /// \brief Ustawia wygląd śladu.
    /// \param trail Komponent śladu.
    void UpdateTrail(TrailRenderer trail)
    {
        trail.time = trailTime;
        trail.minVertexDistance = minVertexDistance;
        trail.startWidth = trailWidth;
        trail.startColor = trailColor;
        // Przezroczysty kolor końcowy.
        Color transparent = trailColor;
        transparent.a = 0f;
        trail.endColor = transparent;

        if (trail.emitting != showTrails)
        {
            trail.emitting = false;
            trail.Clear();
            trail.enabled = showTrails;
            trail.emitting = showTrails;
        }
    }

    /// \brief Ustawia strzałkę siły.
    /// \param arrow Linia strzałki.
    /// \param origin Początek strzałki.
    /// \param force Wektor siły.
    /// \param cam Kamera podglądu.
    void UpdateArrow(LineRenderer arrow, Vector3 origin, Vector3 force, Camera cam)
    {
        // Długość strzałki.
        float length = Mathf.Min(force.magnitude * forceScale, maxArrowLength);
        arrow.enabled = showForces && length > 0.0001f && force.sqrMagnitude > 0.00000001f;
        if (!arrow.enabled) return;

        // Kierunek siły.
        Vector3 direction = force.normalized;
        // Koniec strzałki.
        Vector3 tip = origin + direction * length;
        // Kierunek widoku.
        Vector3 view = cam == null ? Vector3.forward :
            (cam.orthographic ? cam.transform.forward : tip - cam.transform.position);
        // Kierunek boku grotu.
        Vector3 side = Vector3.Cross(direction, view.normalized);

        if (side.sqrMagnitude < 0.0001f)
            side = Vector3.Cross(direction, Vector3.up);
        if (side.sqrMagnitude < 0.0001f)
            side = Vector3.Cross(direction, Vector3.right);
        side.Normalize();

        // Długość grotu.
        float head = Mathf.Min(arrowHeadSize, length * 0.35f);
        // Podstawa grotu.
        Vector3 headBase = tip - direction * head;

        arrow.startWidth = arrowWidth;
        arrow.endWidth = arrowWidth;
        arrow.startColor = forceColor;
        arrow.endColor = forceColor;
        arrow.SetPosition(0, origin);
        arrow.SetPosition(1, tip);
        arrow.SetPosition(2, headBase + side * head * 0.6f);
        arrow.SetPosition(3, tip);
        arrow.SetPosition(4, headBase - side * head * 0.6f);
    }

    /// \brief Przełącza widoczność śladów.
    /// \param value Stan widoczności.
    public void SetShowTrails(bool value)
    {
        showTrails = value;
    }

    /// \brief Przełącza widoczność strzałek.
    /// \param value Stan widoczności.
    public void SetShowForces(bool value)
    {
        showForces = value;
    }

    /// \brief Czyści ślady ruchu.
    public void ClearTrails()
    {
        // Wizualizacja obiektu.
        foreach (Visual visual in visuals.Values)
            visual.trail.Clear();
    }

    /// \brief Usuwa obiekty wizualizacji.
    void OnDisable()
    {
        // Wizualizacja obiektu.
        foreach (Visual visual in visuals.Values)
        {
            if (visual.root != null)
            {
                visual.root.SetActive(false);
                Destroy(visual.root);
            }
        }
        visuals.Clear();
        removeList.Clear();
    }
}
