using UnityEngine;

public class GravitySource : MonoBehaviour
{
    public bool enabledGravity = false;
    [Tooltip("Use G times the object's mass instead of manual strength.")]
    public bool useSourceMass = true;
    [Min(0)] public float strength = 50f;
    [Tooltip("Softening distance in metres. Smaller values approach Newtonian gravity.")]
    [Min(0.01f)] public float minimumDistance = 1f;
    [Tooltip("Maximum range in metres. Zero means unlimited.")]
    [Min(0)] public float range = 30f;

    public Vector3 Center
    {
        get
        {
            Rigidbody body = GetComponent<Rigidbody>();
            return body != null ? body.worldCenterOfMass : transform.position;
        }
    }

    public float SourceMass
    {
        get
        {
            PhysicsObject obj = GetComponent<PhysicsObject>();
            if (obj != null) return Mathf.Max(0.01f, obj.mass);
            Rigidbody body = GetComponent<Rigidbody>();
            return body != null ? body.mass : 1f;
        }
    }

    public Vector3 AccelerationAt(Vector3 position)
    {
        float g = GravityManager.Instance != null
            ? GravityManager.Instance.gravitationalConstant : 50f;
        return AccelerationAt(position, g);
    }

    public Vector3 AccelerationAt(Vector3 position, float gravitationalConstant)
    {
        if (!isActiveAndEnabled || !enabledGravity) return Vector3.zero;
        Vector3 offset = Center - position;
        double r2 = (double)offset.x * offset.x + (double)offset.y * offset.y + (double)offset.z * offset.z;
        if (range > 0f && r2 > (double)range * range) return Vector3.zero;
        double epsilon = Mathf.Max(0.01f, minimumDistance);
        double mu = useSourceMass ? (double)Mathf.Max(0f, gravitationalConstant) * SourceMass : Mathf.Max(0f, strength);
        double factor = mu / System.Math.Pow(r2 + epsilon * epsilon, 1.5);
        Vector3 acceleration = new Vector3((float)(offset.x * factor), (float)(offset.y * factor), (float)(offset.z * factor));
        if (!Finite(acceleration.x) || !Finite(acceleration.y) || !Finite(acceleration.z)) return Vector3.zero;
        return acceleration;
    }

    static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
}
