using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(GravityManager))]
public class GravityVisualization : MonoBehaviour
{
    [Header("Visibility")]
    public bool showTrails = true;
    public bool showForces = true;
    public Camera sceneCamera;
    public Material lineMaterial;

    [Header("Motion Trails")]
    public Color trailColor = new Color(0.2f, 0.65f, 1f);
    [Min(0.01f)] public float trailTime = 8f;
    [Min(0.001f)] public float trailWidth = 0.06f;
    [Min(0.001f)] public float minVertexDistance = 0.05f;

    [Header("Gravity Force Arrows")]
    public Color forceColor = new Color(1f, 0.25f, 0.25f);
    [Min(0)] public float forceScale = 0.1f;
    [Min(0.01f)] public float maxArrowLength = 8f;
    [Min(0.001f)] public float arrowWidth = 0.04f;
    [Min(0.001f)] public float arrowHeadSize = 0.25f;

    private class Visual
    {
        public GameObject root;
        public TrailRenderer trail;
        public LineRenderer arrow;
        public Vector3 force;
    }

    private readonly Dictionary<PhysicsObject, Visual> visuals = new Dictionary<PhysicsObject, Visual>();
    private readonly List<PhysicsObject> removeList = new List<PhysicsObject>();
    private GravityManager gravityManager;

    void Awake()
    {
        gravityManager = GetComponent<GravityManager>();
        if (lineMaterial == null)
            Debug.LogWarning("GravityVisualization: assign a vertex-color line material in the Inspector.", this);
    }

    public void RecordForce(PhysicsObject obj, Vector3 force)
    {
        if (lineMaterial == null || !isActiveAndEnabled) return;

        if (!visuals.TryGetValue(obj, out Visual visual))
        {
            if (!showTrails && !showForces) return;
            visual = CreateVisual(obj);
            visuals.Add(obj, visual);
        }

        visual.force = force;
    }

    Visual CreateVisual(PhysicsObject obj)
    {
        GameObject root = new GameObject(obj.name + " - Gravity Visuals");
        root.transform.SetParent(transform, true);
        root.transform.position = obj.Body.worldCenterOfMass;

        GameObject trailObject = new GameObject("Motion Trail");
        trailObject.transform.SetParent(root.transform, false);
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
        Color transparent = trailColor;
        transparent.a = 0f;
        trail.endColor = transparent;
        trail.Clear();

        GameObject arrowObject = new GameObject("Gravity Force Arrow");
        arrowObject.transform.SetParent(root.transform, false);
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

    void LateUpdate()
    {
        Camera cam = sceneCamera != null ? sceneCamera : Camera.main;
        removeList.Clear();

        foreach (KeyValuePair<PhysicsObject, Visual> pair in visuals)
        {
            PhysicsObject obj = pair.Key;
            Visual visual = pair.Value;

            if (obj == null || !obj.isActiveAndEnabled || !obj.isPhysics ||
                obj.Body == null || obj.Body.isKinematic)
            {
                visual.root.SetActive(false);
                Destroy(visual.root);
                removeList.Add(obj);
                continue;
            }

            Vector3 origin = obj.Body.worldCenterOfMass;
            visual.root.transform.position = origin;
            UpdateTrail(visual.trail);

            Vector3 force = gravityManager.isActiveAndEnabled && Time.timeScale > 0f
                ? visual.force : Vector3.zero;
            UpdateArrow(visual.arrow, origin, force, cam);
        }

        foreach (PhysicsObject obj in removeList)
            visuals.Remove(obj);
    }

    void UpdateTrail(TrailRenderer trail)
    {
        trail.time = trailTime;
        trail.minVertexDistance = minVertexDistance;
        trail.startWidth = trailWidth;
        trail.startColor = trailColor;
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

    void UpdateArrow(LineRenderer arrow, Vector3 origin, Vector3 force, Camera cam)
    {
        float length = Mathf.Min(force.magnitude * forceScale, maxArrowLength);
        arrow.enabled = showForces && length > 0.0001f && force.sqrMagnitude > 0.00000001f;
        if (!arrow.enabled) return;

        Vector3 direction = force.normalized;
        Vector3 tip = origin + direction * length;
        Vector3 view = cam == null ? Vector3.forward :
            (cam.orthographic ? cam.transform.forward : tip - cam.transform.position);
        Vector3 side = Vector3.Cross(direction, view.normalized);

        if (side.sqrMagnitude < 0.0001f)
            side = Vector3.Cross(direction, Vector3.up);
        if (side.sqrMagnitude < 0.0001f)
            side = Vector3.Cross(direction, Vector3.right);
        side.Normalize();

        float head = Mathf.Min(arrowHeadSize, length * 0.35f);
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

    public void SetShowTrails(bool value)
    {
        showTrails = value;
    }

    public void SetShowForces(bool value)
    {
        showForces = value;
    }

    public void ClearTrails()
    {
        foreach (Visual visual in visuals.Values)
            visual.trail.Clear();
    }

    void OnDisable()
    {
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
