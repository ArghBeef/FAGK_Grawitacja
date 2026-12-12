using UnityEngine;

/// \brief Symulacja grawitacji.
public class GravityManager : MonoBehaviour
{
    /// \brief Aktywny menedżer grawitacji.
    public static GravityManager Instance { get; private set; }
    /// \brief Kierunek grawitacji globalnej.
    public Vector3 gravityDirection = Vector3.down;
    /// \brief Przyspieszenie grawitacji globalnej.
    [Min(0)] public float gravityStrength = 9.81f;
    /// \brief Stan grawitacji globalnej.
    public bool globalGravityEnabled = true;

    /// \brief Stała grawitacji.
    [Header("Grawitacja lokalna")]
    [Tooltip("Stała grawitacji G.")]
    [Min(0)] public float gravitationalConstant = 50f;

    /// \brief Podgląd sił grawitacji.
    private GravityVisualization visualization;

    /// \brief Inicjuje menedżer grawitacji.
    void Awake()
    {
        Instance = this;
        Physics.gravity = Vector3.zero;
        visualization = GetComponent<GravityVisualization>();
    }

    /// \brief Czyści odwołanie statyczne.
    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    /// \brief Wykonuje krok grawitacji.
    void FixedUpdate()
    {
        // Obiekty fizyczne.
        PhysicsObject[] objects = FindObjectsByType<PhysicsObject>(FindObjectsSortMode.None);
        // Źródła grawitacji.
        GravitySource[] sources = FindObjectsByType<GravitySource>(FindObjectsSortMode.None);
        // Bieżący obiekt.
        foreach (PhysicsObject obj in objects)
        {
            if (!obj.isActiveAndEnabled || !obj.isPhysics || obj.Body == null || obj.Body.isKinematic)
                continue;

            // Łączne przyspieszenie.
            Vector3 acceleration = CalculateAcceleration(obj.Body.worldCenterOfMass, sources, obj.gameObject);
            if (acceleration.sqrMagnitude > 0f)
                obj.Body.AddForce(acceleration, ForceMode.Acceleration);

            if (visualization != null && visualization.isActiveAndEnabled)
            {
                // Siła grawitacji.
                Vector3 force = acceleration * obj.Body.mass;
                visualization.RecordForce(obj, Finite(force) ? force : Vector3.zero);
            }
        }
        // Emitery cząstek.
        GravityParticleEmitter[] emitters = FindObjectsByType<GravityParticleEmitter>(FindObjectsSortMode.None);
        // Bieżący emiter.
        foreach (GravityParticleEmitter emitter in emitters)
            if (emitter.isActiveAndEnabled)
                emitter.SimulateStep(this, sources, Time.fixedDeltaTime);
    }

    /// \brief Oblicza przyspieszenie grawitacyjne.
    /// \param position Punkt pomiaru.
    /// \param sources Źródła grawitacji.
    /// \param ignoredObject Pomijany obiekt.
    /// \return Łączne przyspieszenie.
    public Vector3 CalculateAcceleration(Vector3 position, GravitySource[] sources, GameObject ignoredObject = null)
    {
        // Łączne przyspieszenie.
        Vector3 acceleration = globalGravityEnabled
            ? gravityDirection.normalized * gravityStrength : Vector3.zero;
        // Bieżące źródło.
        foreach (GravitySource source in sources)
        {
            if (source != null && source.isActiveAndEnabled && source.gameObject != ignoredObject)
                acceleration += source.AccelerationAt(position, gravitationalConstant);
        }
        return Finite(acceleration) ? acceleration : Vector3.zero;
    }

    /// \brief Ustawia stałą grawitacji.
    /// \param value Nowa stała.
    public void SetGravitationalConstant(float value)
    {
        if (!float.IsNaN(value) && !float.IsInfinity(value)) gravitationalConstant = Mathf.Max(0f, value);
    }

    /// \brief Sprawdza składowe wektora.
    /// \param v Sprawdzany wektor.
    /// \return Skończoność wszystkich składowych.
    static bool Finite(Vector3 v) => Finite(v.x) && Finite(v.y) && Finite(v.z);
    /// \brief Sprawdza skończoność liczby.
    /// \param v Sprawdzana liczba.
    /// \return Czy liczba skończona.
    static bool Finite(float v) => !float.IsNaN(v) && !float.IsInfinity(v);
}
