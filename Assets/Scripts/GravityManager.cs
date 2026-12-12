using UnityEngine;

public class GravityManager : MonoBehaviour
{
    public static GravityManager Instance { get; private set; }
    public Vector3 gravityDirection = Vector3.down;
    [Min(0)] public float gravityStrength = 9.81f;
    public bool globalGravityEnabled = true;

    [Header("Local Newtonian Gravity")]
    [Tooltip("Sandbox G in m^3/(kg s^2). Real SI value: 6.67430e-11.")]
    [Min(0)] public float gravitationalConstant = 50f;

    private GravityVisualization visualization;

    void Awake()
    {
        Instance = this;
        Physics.gravity = Vector3.zero;
        visualization = GetComponent<GravityVisualization>();
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void FixedUpdate()
    {
        PhysicsObject[] objects = FindObjectsByType<PhysicsObject>(FindObjectsSortMode.None);
        GravitySource[] sources = FindObjectsByType<GravitySource>(FindObjectsSortMode.None);
        foreach (PhysicsObject obj in objects)
        {
            if (!obj.isActiveAndEnabled || !obj.isPhysics || obj.Body == null || obj.Body.isKinematic)
                continue;

            Vector3 acceleration = globalGravityEnabled
                ? gravityDirection.normalized * gravityStrength : Vector3.zero;

            foreach (GravitySource source in sources)
            {
                if (source.isActiveAndEnabled && source.gameObject != obj.gameObject)
                    acceleration += source.AccelerationAt(obj.Body.worldCenterOfMass, gravitationalConstant);
            }

            if (!Finite(acceleration)) acceleration = Vector3.zero;
            if (acceleration.sqrMagnitude > 0f)
                obj.Body.AddForce(acceleration, ForceMode.Acceleration);

            if (visualization != null && visualization.isActiveAndEnabled)
            {
                Vector3 force = acceleration * obj.Body.mass;
                visualization.RecordForce(obj, Finite(force) ? force : Vector3.zero);
            }
        }
    }

    public void SetGravitationalConstant(float value)
    {
        if (!float.IsNaN(value) && !float.IsInfinity(value)) gravitationalConstant = Mathf.Max(0f, value);
    }

    static bool Finite(Vector3 v) => Finite(v.x) && Finite(v.y) && Finite(v.z);
    static bool Finite(float v) => !float.IsNaN(v) && !float.IsInfinity(v);
}
