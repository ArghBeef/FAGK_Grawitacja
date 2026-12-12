using UnityEngine;

/// \brief Ustawienia fizyki obiektu.
[RequireComponent(typeof(Collider))]
public class PhysicsObject : MonoBehaviour
{
    /// \brief Stan symulacji obiektu.
    public bool isPhysics = true;
    /// \brief Masa obiektu.
    [Min(0.01f)] public float mass = 1f;
    /// \brief Komponent ciała sztywnego.
    private Rigidbody body;
    /// \brief Ciało sztywne obiektu.
    public Rigidbody Body => body;

    /// \brief Inicjuje fizykę obiektu.
    void Awake() { ApplySettings(); }

    /// \brief Stosuje ustawienia fizyki.
    public void ApplySettings()
    {
        if (isPhysics)
        {
            if (!TryGetComponent(out body)) body = gameObject.AddComponent<Rigidbody>();
            body.mass = Mathf.Max(0.01f, mass);
            body.isKinematic = false;
            body.useGravity = false; // Grawitację oblicza GravityManager.
        }
        else
        {
            if (TryGetComponent(out body))
            {
                body.isKinematic = true;
                body.useGravity = false;
            }
        }
    }
}
