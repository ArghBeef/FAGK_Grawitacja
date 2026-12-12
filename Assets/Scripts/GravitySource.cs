using UnityEngine;

/// \brief Źródło grawitacji lokalnej.
public class GravitySource : MonoBehaviour
{
    /// \brief Stan źródła grawitacji.
    public bool enabledGravity = false;
    /// \brief Tryb masy źródła.
    [Tooltip("Oblicz siłę z masy.")]
    public bool useSourceMass = true;
    /// \brief Ręczna siła źródła.
    [Min(0)] public float strength = 50f;
    /// \brief Odległość zmiękczania grawitacji.
    [Tooltip("Odległość zmiękczania (m).")]
    [Min(0.01f)] public float minimumDistance = 1f;
    /// \brief Zasięg wpływu.
    [Tooltip("Zasięg (m). 0 oznacza brak limitu.")]
    [Min(0)] public float range = 30f;

    /// \brief Środek źródła.
    public Vector3 Center
    {
        get
        {
            // Ciało źródła.
            Rigidbody body = GetComponent<Rigidbody>();
            return body != null ? body.worldCenterOfMass : transform.position;
        }
    }

    /// \brief Masa źródła.
    public float SourceMass
    {
        get
        {
            // Obiekt fizyczny źródła.
            PhysicsObject obj = GetComponent<PhysicsObject>();
            if (obj != null) return Mathf.Max(0.01f, obj.mass);
            // Ciało źródła.
            Rigidbody body = GetComponent<Rigidbody>();
            return body != null ? body.mass : 1f;
        }
    }

    /// \brief Oblicza przyspieszenie lokalne.
    /// \param position Punkt pomiaru.
    /// \return Przyspieszenie od źródła.
    public Vector3 AccelerationAt(Vector3 position)
    {
        // Stała grawitacji.
        float g = GravityManager.Instance != null
            ? GravityManager.Instance.gravitationalConstant : 50f;
        return AccelerationAt(position, g);
    }

    /// \brief Oblicza przyspieszenie lokalne.
    /// \param position Punkt pomiaru.
    /// \param gravitationalConstant Stała grawitacji.
    /// \return Przyspieszenie od źródła.
    public Vector3 AccelerationAt(Vector3 position, float gravitationalConstant)
    {
        if (!isActiveAndEnabled || !enabledGravity) return Vector3.zero;
        // Wektor do źródła.
        Vector3 offset = Center - position;
        // Kwadrat odległości.
        double r2 = (double)offset.x * offset.x + (double)offset.y * offset.y + (double)offset.z * offset.z;
        if (range > 0f && r2 > (double)range * range) return Vector3.zero;
        // Odległość zmiękczania.
        double epsilon = Mathf.Max(0.01f, minimumDistance);
        // Parametr grawitacyjny źródła.
        double mu = useSourceMass ? (double)Mathf.Max(0f, gravitationalConstant) * SourceMass : Mathf.Max(0f, strength);
        // Współczynnik przyspieszenia.
        double factor = mu / System.Math.Pow(r2 + epsilon * epsilon, 1.5);
        // Wektor przyspieszenia.
        Vector3 acceleration = new Vector3((float)(offset.x * factor), (float)(offset.y * factor), (float)(offset.z * factor));
        if (!Finite(acceleration.x) || !Finite(acceleration.y) || !Finite(acceleration.z)) return Vector3.zero;
        return acceleration;
    }

    /// \brief Sprawdza skończoność liczby.
    /// \param value Sprawdzana liczba.
    /// \return Czy liczba skończona.
    static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
}
