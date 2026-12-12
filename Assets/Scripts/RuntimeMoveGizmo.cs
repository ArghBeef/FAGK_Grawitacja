using UnityEngine;

/// \brief Uchwyty przesuwania obiektu.
public class RuntimeMoveGizmo : MonoBehaviour
{
    /// \brief Materiał linii uchwytów.
    public Material lineMaterial;
    /// \brief Minimalna długość osi.
    [Min(0.1f)] public float minimumAxisLength = 1.5f;
    /// \brief Długość osi ekranowej.
    [Min(20f)] public float axisScreenSize = 100f;
    /// \brief Tolerancja wyboru osi.
    [Min(1f)] public float pickDistance = 12f;
    /// \brief Grubość w pikselach.
    [Min(1f)] public float lineWidthPixels = 3f;

    /// \brief Kierunki osi.
    private readonly Vector3[] axes = { Vector3.right, Vector3.up, Vector3.forward };
    /// \brief Kolory osi.
    private readonly Color[] colors = { new Color(1f, 0.18f, 0.18f), new Color(0.2f, 1f, 0.25f), new Color(0.2f, 0.5f, 1f) };
    /// \brief Linie uchwytów.
    private readonly LineRenderer[] lines = new LineRenderer[3];
    /// \brief Końce osi.
    private readonly Vector3[] tips = new Vector3[3];
    /// \brief Rodzic uchwytów.
    private GameObject root;
    /// \brief Przesuwany obiekt.
    private PhysicsObject target;
    /// \brief Przesuwane ciało sztywne.
    private Rigidbody dragBody;
    /// \brief Przywrócenie dynamiki ciała.
    private bool restoreDynamic;
    /// \brief Zapamiętana prędkość liniowa.
    private Vector3 savedVelocity;
    /// \brief Zapamiętana prędkość kątowa.
    private Vector3 savedAngularVelocity;
    /// \brief Początek osi.
    private Vector3 origin;
    /// \brief Pozycja przed przesunięciem.
    private Vector3 startPosition;
    /// \brief Kierunek wybranej osi.
    private Vector3 dragAxis;
    /// \brief Płaszczyzna przeciągania.
    private Plane dragPlane;
    /// \brief Początkowy rzut kursora.
    private float startAxisValue;
    /// \brief Indeks aktywnej osi.
    private int activeAxis = -1;
    /// \brief Widoczność uchwytów.
    private bool visible;

    /// \brief Stan przeciągania.
    public bool IsDragging => activeAxis >= 0;

    /// \brief Tworzy uchwyty przesuwania.
    void Awake()
    {
        if (lineMaterial == null)
        {
            // Wizualizacja grawitacji.
            GravityVisualization visual = FindFirstObjectByType<GravityVisualization>();
            if (visual != null) lineMaterial = visual.lineMaterial;
        }
        if (lineMaterial == null)
            Debug.LogWarning("RuntimeMoveGizmo: assign GravityLineMaterial in the Inspector.", this);
        root = new GameObject("Runtime Move Handles");
        root.transform.SetParent(transform, false);
        // Indeks osi.
        for (int i = 0; i < 3; i++)
        {
            // Obiekt uchwytu osi.
            GameObject axis = new GameObject("Axis " + "XYZ"[i]);
            axis.transform.SetParent(root.transform, false);
            // Linia uchwytu.
            LineRenderer line = axis.AddComponent<LineRenderer>();
            line.sharedMaterial = lineMaterial;
            line.useWorldSpace = true;
            line.positionCount = 5;
            line.startColor = line.endColor = colors[i];
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.enabled = false;
            lines[i] = line;
        }
        root.SetActive(false);
    }

    /// \brief Ustawia cel uchwytów.
    /// \param obj Wybrany obiekt.
    public void Show(PhysicsObject obj)
    {
        if (target != obj) EndDrag();
        target = obj;
        if (target == null) Hide();
    }

    /// \brief Ukrywa uchwyty przesuwania.
    public void Hide()
    {
        EndDrag();
        target = null;
        visible = false;
        if (root != null) root.SetActive(false);
    }

    /// \brief Odświeża wygląd uchwytów.
    /// \param cam Kamera widoku.
    public void Refresh(Camera cam)
    {
        visible = false;
        if (root == null) return;
        if (target == null || !target.isActiveAndEnabled || cam == null || lineMaterial == null)
        {
            root.SetActive(false);
            return;
        }
        origin = target.transform.position;
        // Głębokość ekranowa obiektu.
        float depth = cam.WorldToScreenPoint(origin).z;
        if (depth <= cam.nearClipPlane)
        {
            root.SetActive(false);
            return;
        }
        // Jednostki na piksel.
        float worldPerPixel = cam.orthographic
            ? 2f * cam.orthographicSize / Mathf.Max(1, cam.pixelHeight)
            : 2f * depth * Mathf.Tan(cam.fieldOfView * Mathf.Deg2Rad * 0.5f) / Mathf.Max(1, cam.pixelHeight);
        // Rozmiar otoczenia obiektu.
        float extent = 0f;
        // Komponent renderowania.
        foreach (Renderer renderer in target.GetComponentsInChildren<Renderer>())
            if (renderer.enabled)
                extent = Mathf.Max(extent, Vector3.Distance(origin, renderer.bounds.center) + renderer.bounds.extents.magnitude);
        // Długość osi.
        float length = Mathf.Max(minimumAxisLength, extent + 0.2f, worldPerPixel * axisScreenSize);
        // Grubość linii.
        float width = Mathf.Max(0.005f, worldPerPixel * lineWidthPixels);
        // Długość grotu.
        float head = Mathf.Min(length * 0.22f, worldPerPixel * 14f);
        root.SetActive(true);
        visible = true;
        // Indeks osi.
        for (int i = 0; i < 3; i++)
        {
            // Kierunek osi.
            Vector3 direction = axes[i];
            // Koniec osi.
            Vector3 tip = origin + direction * length;
            tips[i] = tip;
            // Kierunek widoku.
            Vector3 view = cam.orthographic ? cam.transform.forward : tip - cam.transform.position;
            // Kierunek boku grotu.
            Vector3 side = Vector3.Cross(direction, view.normalized);
            if (side.sqrMagnitude < 0.00001f) side = Vector3.Cross(direction, cam.transform.up);
            if (side.sqrMagnitude < 0.00001f) side = Vector3.Cross(direction, cam.transform.right);
            side.Normalize();
            // Podstawa grotu.
            Vector3 headBase = tip - direction * head;
            // Linia uchwytu.
            LineRenderer line = lines[i];
            line.enabled = true;
            line.startWidth = line.endWidth = width;
            line.startColor = line.endColor = i == activeAxis ? Color.yellow : colors[i];
            line.SetPosition(0, origin);
            line.SetPosition(1, tip);
            line.SetPosition(2, headBase + side * head * 0.55f);
            line.SetPosition(3, tip);
            line.SetPosition(4, headBase - side * head * 0.55f);
        }
    }

    /// \brief Rozpoczyna przeciąganie osi.
    /// \param cam Kamera widoku.
    /// \param mousePosition Pozycja kursora.
    /// \return Wynik rozpoczęcia przeciągania.
    public bool TryBeginDrag(Camera cam, Vector2 mousePosition)
    {
        if (!visible || target == null || cam == null || IsDragging) return false;
        // Początek osi ekranowej.
        Vector2 start = cam.WorldToScreenPoint(origin);
        // Indeks najbliższej osi.
        int best = -1;
        // Najmniejsza odległość kursora.
        float bestDistance = pickDistance;
        // Indeks osi.
        for (int i = 0; i < 3; i++)
        {
            // Rzut końca osi.
            Vector3 projectedTip = cam.WorldToScreenPoint(tips[i]);
            if (projectedTip.z <= cam.nearClipPlane) continue;
            // Rzut odcinka osi.
            Vector2 segment = (Vector2)projectedTip - start;
            // Długość rzutu osi.
            float length = segment.magnitude;
            if (length < 20f) continue;
            // Położenie wzdłuż odcinka.
            float t = Vector2.Dot(mousePosition - start, segment) / segment.sqrMagnitude;
            // Pomija środek osi, aby umożliwić wybór obiektu.
            if (t < 0.35f || t > 1f + pickDistance / length) continue;
            // Odległość od osi.
            float distance = Vector2.Distance(mousePosition, start + segment * Mathf.Clamp01(t));
            if (distance < bestDistance) { bestDistance = distance; best = i; }
        }
        if (best < 0) return false;
        // Promień kursora.
        Ray ray = cam.ScreenPointToRay(mousePosition);
        // Kierunek wybranej osi.
        Vector3 axis = axes[best];
        // Normalna płaszczyzny ruchu.
        Vector3 normal = Vector3.ProjectOnPlane(ray.direction, axis);
        if (normal.sqrMagnitude < 0.0001f) return false;
        // Płaszczyzna ruchu.
        Plane plane = new Plane(normal.normalized, origin);
        // Odległość do przecięcia.
        if (!plane.Raycast(ray, out float enter)) return false;
        dragAxis = axis;
        dragPlane = plane;
        startPosition = target.transform.position;
        startAxisValue = Vector3.Dot(ray.GetPoint(enter) - startPosition, dragAxis);
        activeAxis = best;
        dragBody = target.Body;
        restoreDynamic = dragBody != null && !dragBody.isKinematic && Time.timeScale > 0f;
        if (restoreDynamic)
        {
#if UNITY_6000_0_OR_NEWER
            savedVelocity = dragBody.linearVelocity;
#else
            savedVelocity = dragBody.velocity;
#endif
            savedAngularVelocity = dragBody.angularVelocity;
            dragBody.isKinematic = true;
        }
        return true;
    }

    /// \brief Przesuwa obiekt.
    /// \param cam Kamera widoku.
    /// \param mousePosition Pozycja kursora.
    public void Drag(Camera cam, Vector2 mousePosition)
    {
        if (!IsDragging || target == null || cam == null) return;
        // Promień kursora.
        Ray ray = cam.ScreenPointToRay(mousePosition);
        // Odległość do przecięcia.
        if (!dragPlane.Raycast(ray, out float enter)) return;
        // Aktualny rzut kursora.
        float value = Vector3.Dot(ray.GetPoint(enter) - startPosition, dragAxis);
        // Wyliczona pozycja obiektu.
        Vector3 position = startPosition + dragAxis * (value - startAxisValue);
        if (dragBody != null) dragBody.position = position;
        target.transform.position = position;
        Physics.SyncTransforms();
    }

    /// \brief Kończy przeciąganie obiektu.
    public void EndDrag()
    {
        if (restoreDynamic && dragBody != null)
        {
            dragBody.isKinematic = false;
#if UNITY_6000_0_OR_NEWER
            dragBody.linearVelocity = savedVelocity;
#else
            dragBody.velocity = savedVelocity;
#endif
            dragBody.angularVelocity = savedAngularVelocity;
            dragBody.WakeUp();
        }
        restoreDynamic = false;
        dragBody = null;
        activeAxis = -1;
    }

    /// \brief Ukrywa uchwyty.
    void OnDisable() { Hide(); }
    /// \brief Usuwa uchwyty.
    void OnDestroy() { if (root != null) Destroy(root); }
}
