using UnityEngine;

public class RuntimeMoveGizmo : MonoBehaviour
{
    public Material lineMaterial;
    [Min(0.1f)] public float minimumAxisLength = 1.5f;
    [Min(20f)] public float axisScreenSize = 100f;
    [Min(1f)] public float pickDistance = 12f;
    [Min(1f)] public float lineWidthPixels = 3f;

    private readonly Vector3[] axes = { Vector3.right, Vector3.up, Vector3.forward };
    private readonly Color[] colors = { new Color(1f, 0.18f, 0.18f), new Color(0.2f, 1f, 0.25f), new Color(0.2f, 0.5f, 1f) };
    private readonly LineRenderer[] lines = new LineRenderer[3];
    private readonly Vector3[] tips = new Vector3[3];
    private GameObject root;
    private PhysicsObject target;
    private Rigidbody dragBody;
    private bool restoreDynamic;
    private Vector3 savedVelocity, savedAngularVelocity;
    private Vector3 origin, startPosition, dragAxis;
    private Plane dragPlane;
    private float startAxisValue;
    private int activeAxis = -1;
    private bool visible;

    public bool IsDragging => activeAxis >= 0;

    void Awake()
    {
        if (lineMaterial == null)
        {
            GravityVisualization visual = FindFirstObjectByType<GravityVisualization>();
            if (visual != null) lineMaterial = visual.lineMaterial;
        }
        if (lineMaterial == null)
            Debug.LogWarning("RuntimeMoveGizmo: assign GravityLineMaterial in the Inspector.", this);
        root = new GameObject("Runtime Move Handles");
        root.transform.SetParent(transform, false);
        for (int i = 0; i < 3; i++)
        {
            GameObject axis = new GameObject("Axis " + "XYZ"[i]);
            axis.transform.SetParent(root.transform, false);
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

    public void Show(PhysicsObject obj)
    {
        if (target != obj) EndDrag();
        target = obj;
        if (target == null) Hide();
    }

    public void Hide()
    {
        EndDrag();
        target = null;
        visible = false;
        if (root != null) root.SetActive(false);
    }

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
        float depth = cam.WorldToScreenPoint(origin).z;
        if (depth <= cam.nearClipPlane)
        {
            root.SetActive(false);
            return;
        }
        float worldPerPixel = cam.orthographic
            ? 2f * cam.orthographicSize / Mathf.Max(1, cam.pixelHeight)
            : 2f * depth * Mathf.Tan(cam.fieldOfView * Mathf.Deg2Rad * 0.5f) / Mathf.Max(1, cam.pixelHeight);
        float extent = 0f;
        foreach (Renderer renderer in target.GetComponentsInChildren<Renderer>())
            if (renderer.enabled)
                extent = Mathf.Max(extent, Vector3.Distance(origin, renderer.bounds.center) + renderer.bounds.extents.magnitude);
        float length = Mathf.Max(minimumAxisLength, extent + 0.2f, worldPerPixel * axisScreenSize);
        float width = Mathf.Max(0.005f, worldPerPixel * lineWidthPixels);
        float head = Mathf.Min(length * 0.22f, worldPerPixel * 14f);
        root.SetActive(true);
        visible = true;
        for (int i = 0; i < 3; i++)
        {
            Vector3 direction = axes[i];
            Vector3 tip = origin + direction * length;
            tips[i] = tip;
            Vector3 view = cam.orthographic ? cam.transform.forward : tip - cam.transform.position;
            Vector3 side = Vector3.Cross(direction, view.normalized);
            if (side.sqrMagnitude < 0.00001f) side = Vector3.Cross(direction, cam.transform.up);
            if (side.sqrMagnitude < 0.00001f) side = Vector3.Cross(direction, cam.transform.right);
            side.Normalize();
            Vector3 headBase = tip - direction * head;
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

    public bool TryBeginDrag(Camera cam, Vector2 mousePosition)
    {
        if (!visible || target == null || cam == null || IsDragging) return false;
        Vector2 start = cam.WorldToScreenPoint(origin);
        int best = -1;
        float bestDistance = pickDistance;
        for (int i = 0; i < 3; i++)
        {
            Vector3 projectedTip = cam.WorldToScreenPoint(tips[i]);
            if (projectedTip.z <= cam.nearClipPlane) continue;
            Vector2 segment = (Vector2)projectedTip - start;
            float length = segment.magnitude;
            if (length < 20f) continue;
            float t = Vector2.Dot(mousePosition - start, segment) / segment.sqrMagnitude;
            // Ignore the shared center so a normal click can select the object.
            if (t < 0.35f || t > 1f + pickDistance / length) continue;
            float distance = Vector2.Distance(mousePosition, start + segment * Mathf.Clamp01(t));
            if (distance < bestDistance) { bestDistance = distance; best = i; }
        }
        if (best < 0) return false;
        Ray ray = cam.ScreenPointToRay(mousePosition);
        Vector3 axis = axes[best];
        Vector3 normal = Vector3.ProjectOnPlane(ray.direction, axis);
        if (normal.sqrMagnitude < 0.0001f) return false;
        Plane plane = new Plane(normal.normalized, origin);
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

    public void Drag(Camera cam, Vector2 mousePosition)
    {
        if (!IsDragging || target == null || cam == null) return;
        Ray ray = cam.ScreenPointToRay(mousePosition);
        if (!dragPlane.Raycast(ray, out float enter)) return;
        float value = Vector3.Dot(ray.GetPoint(enter) - startPosition, dragAxis);
        Vector3 position = startPosition + dragAxis * (value - startAxisValue);
        if (dragBody != null) dragBody.position = position;
        target.transform.position = position;
        Physics.SyncTransforms();
    }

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

    void OnDisable() { Hide(); }
    void OnDestroy() { if (root != null) Destroy(root); }
}
