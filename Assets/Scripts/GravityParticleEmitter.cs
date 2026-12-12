using System.Collections.Generic;
using UnityEngine;

/// \brief Emiter cząstek fizycznych.
[RequireComponent(typeof(PhysicsObject))]
public class GravityParticleEmitter : MonoBehaviour
{
    /// \brief Minimalna skala cząstki.
    private const float MinParticleSize = 0.1f;
    /// \brief Maksymalna skala cząstki.
    private const float MaxParticleSize = 5f;
    /// \brief Główny kolor materiału.
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    /// \brief Kolor prostego materiału.
    private static readonly int ColorId = Shader.PropertyToID("_Color");

    /// \brief Prefab cząstki.
    public GameObject particlePrefab;
    /// \brief Punkt emisji.
    public Transform spawnPoint;
    /// \brief Stan emisji.
    public bool emitParticles = true;
    /// \brief Masa cząstki.
    [Min(0.01f)] public float particleMass = 0.1f;
    /// \brief Cząstki na sekundę.
    [Min(0)] public float flow = 20f;
    /// \brief Limit aktywnych cząstek.
    [Range(0, 500)] public int maxParticles = 100;
    /// \brief Czas życia cząstki.
    [Min(0.02f)] public float lifetime = 8f;
    /// \brief Prędkość początkowa.
    [Min(0)] public float initialSpeed = 5f;
    /// \brief Połowa kąta rozrzutu.
    [Range(0, 180)] public float spread = 15f;
    /// \brief Odsunięcie punktu emisji.
    [Min(0)] public float spawnOffset = 0.6f;
    /// \brief Skala względem prefabu.
    [SerializeField, Range(MinParticleSize, MaxParticleSize)] private float particleSize = 1f;
    /// \brief Użycie koloru emitera.
    [SerializeField] private bool useParticleColor;
    /// \brief Kolor cząstek emitera.
    [SerializeField] private Color particleColor = Color.white;

    /// \brief Dane cząstki.
    private class Particle
    {
        /// \brief Ciało cząstki.
        public Rigidbody body;
        /// \brief Wiek cząstki.
        public float age;
        /// \brief Pierwotna skala cząstki.
        public Vector3 prefabScale;
        /// \brief Komponenty renderowania cząstki.
        public Renderer[] renderers;
    }

    /// \brief Aktywne cząstki.
    private readonly List<Particle> particles = new List<Particle>();
    /// \brief Rodzic obiektów cząstek.
    private GameObject particleRoot;
    /// \brief Zapas do emisji.
    private float emissionCredit;
    /// \brief Stan ostrzeżenia prefabu.
    private bool warnedInvalidPrefab;
    /// \brief Właściwości koloru instancji.
    private MaterialPropertyBlock colorBlock;
    /// \brief Materiały bieżącego renderera.
    private readonly List<Material> colorMaterials = new List<Material>();
    /// \brief Liczba aktywnych cząstek.
    public int AliveCount => particles.Count;
    /// \brief Bieżąca skala cząstek.
    public float ParticleSize => particleSize;
    /// \brief Bieżący kolor cząstek.
    public Color ParticleColor => useParticleColor ? particleColor : GetPrefabColor();

    /// \brief Symuluje krok cząstek.
    /// \param manager Menedżer grawitacji.
    /// \param sources Źródła grawitacji.
    /// \param dt Czas kroku.
    public void SimulateStep(GravityManager manager, GravitySource[] sources, float dt)
    {
        if (!isActiveAndEnabled) return;
        // Aktualny limit cząstek.
        int limit = Mathf.Clamp(maxParticles, 0, 500);
        // Indeks iteracji.
        for (int i = particles.Count - 1; i >= 0; i--)
        {
            // Bieżąca cząstka.
            Particle p = particles[i];
            p.age += dt;
            if (p.body == null || p.age >= Mathf.Max(0.02f, lifetime))
                RemoveAt(i);
        }
        TrimToLimit();

        if (emitParticles && particles.Count < limit && IsValidPrefab())
        {
            emissionCredit += Mathf.Clamp(flow, 0f, 2000f) * dt;
            // Liczba nowych cząstek.
            int count = Mathf.Min(Mathf.FloorToInt(emissionCredit), limit - particles.Count);
            emissionCredit -= count;
            // Indeks iteracji.
            for (int i = 0; i < count; i++) SpawnParticle();
            if (particles.Count >= limit) emissionCredit = 0f;
        }
        else emissionCredit = 0f;

        // Bieżąca cząstka.
        foreach (Particle p in particles)
        {
            // Ciało cząstki.
            Rigidbody body = p.body;
            if (body == null) continue;
            // Masa cząstki.
            float mass = Mathf.Max(0.01f, particleMass);
            if (body.mass != mass) body.mass = mass;
            // Przyspieszenie cząstki.
            Vector3 acceleration = manager.CalculateAcceleration(body.worldCenterOfMass, sources);
            if (acceleration.sqrMagnitude > 0f)
                body.AddForce(acceleration, ForceMode.Acceleration);
        }
    }

    /// \brief Sprawdza prefab cząstki.
    /// \return Zgodność prefabu.
    bool IsValidPrefab()
    {
        if (particlePrefab != null && particlePrefab.GetComponent<Rigidbody>() != null &&
            particlePrefab.GetComponentInChildren<Collider>(true) != null &&
            particlePrefab.GetComponentInChildren<PhysicsObject>(true) == null &&
            particlePrefab.GetComponentInChildren<GravitySource>(true) == null &&
            particlePrefab.GetComponentInChildren<GravityParticleEmitter>(true) == null)
            return true;
        if (!warnedInvalidPrefab)
        {
            Debug.LogWarning("Particle emitter needs a particle prefab with Rigidbody and Collider, but no PhysicsObject, GravitySource or emitter.", this);
            warnedInvalidPrefab = true;
        }
        return false;
    }

    /// \brief Tworzy cząstkę.
    void SpawnParticle()
    {
        if (particleRoot == null)
        {
            particleRoot = new GameObject(name + " - Emitted Particles");
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(particleRoot, gameObject.scene);
        }
        // Transformacja punktu emisji.
        Transform point = spawnPoint != null ? spawnPoint : transform;
        // Pozycja emisji.
        Vector3 position = point.position + (spawnPoint == null ? point.up * spawnOffset : Vector3.zero);
        // Nowa cząstka.
        GameObject instance = Instantiate(particlePrefab, position, point.rotation, particleRoot.transform);
        // Ciało cząstki.
        Rigidbody body = instance.GetComponent<Rigidbody>();
        body.isKinematic = false;
        body.useGravity = false;
        body.mass = Mathf.Max(0.01f, particleMass);

        // Dane nowej cząstki.
        Particle particle = new Particle
        {
            body = body,
            prefabScale = instance.transform.localScale,
            renderers = instance.GetComponentsInChildren<Renderer>(true)
        };
        if (particleSize != 1f)
            instance.transform.localScale = particle.prefabScale * particleSize;
        if (useParticleColor)
            ApplyParticleColor(particle);

        // Kierunki są równomiernie losowane w stożku wokół osi +Y.
        // Cosinus kąta odchylenia.
        float cos = Mathf.Lerp(Mathf.Cos(Mathf.Clamp(spread, 0f, 180f) * Mathf.Deg2Rad), 1f, Random.value);
        // Sinus kąta odchylenia.
        float sin = Mathf.Sqrt(Mathf.Max(0f, 1f - cos * cos));
        // Kąt wokół osi.
        float phi = Random.value * 2f * Mathf.PI;
        // Kierunek emisji.
        Vector3 direction = point.TransformDirection(new Vector3(sin * Mathf.Cos(phi), cos, sin * Mathf.Sin(phi)));
#if UNITY_6000_0_OR_NEWER
        body.linearVelocity = direction * Mathf.Max(0f, initialSpeed);
#else
        body.velocity = direction * Mathf.Max(0f, initialSpeed);
#endif
        // Kolider emitera.
        foreach (Collider own in GetComponentsInChildren<Collider>())
            // Kolider cząstki.
            foreach (Collider particleCollider in instance.GetComponentsInChildren<Collider>())
                Physics.IgnoreCollision(own, particleCollider);
        particles.Add(particle);
    }

    /// \brief Zmienia skalę cząstek.
    /// \param size Nowa skala.
    public void SetParticleSize(float size)
    {
        if (float.IsNaN(size) || float.IsInfinity(size)) return;
        size = Mathf.Clamp(size, MinParticleSize, MaxParticleSize);
        if (particleSize == size) return;
        particleSize = size;
        // Bieżąca cząstka.
        foreach (Particle particle in particles)
        {
            if (particle.body == null) continue;
            particle.body.transform.localScale = particle.prefabScale * particleSize;
            particle.body.WakeUp();
        }
        if (particles.Count > 0) Physics.SyncTransforms();
    }

    /// \brief Zmienia kolor cząstek.
    /// \param color Nowy kolor.
    public void SetParticleColor(Color color)
    {
        particleColor = color;
        useParticleColor = true;
        // Bieżąca cząstka.
        foreach (Particle particle in particles)
            ApplyParticleColor(particle);
    }

    /// \brief Pobiera kolor prefabu.
    /// \return Kolor materiału.
    private Color GetPrefabColor()
    {
        if (particlePrefab == null) return Color.white;
        // Renderer prefabu.
        foreach (Renderer renderer in particlePrefab.GetComponentsInChildren<Renderer>(true))
        {
            renderer.GetSharedMaterials(colorMaterials);
            // Materiał prefabu.
            foreach (Material material in colorMaterials)
            {
                // Identyfikator właściwości koloru.
                int property = GetColorProperty(material);
                if (property >= 0) return material.GetColor(property);
            }
        }
        return Color.white;
    }

    /// \brief Barwi instancję cząstki.
    /// \param particle Barwiona cząstka.
    private void ApplyParticleColor(Particle particle)
    {
        colorBlock ??= new MaterialPropertyBlock();
        // Renderer cząstki.
        foreach (Renderer renderer in particle.renderers)
        {
            if (renderer == null) continue;
            renderer.GetSharedMaterials(colorMaterials);
            // Indeks materiału.
            for (int i = 0; i < colorMaterials.Count; i++)
            {
                // Materiał cząstki.
                Material material = colorMaterials[i];
                // Identyfikator właściwości koloru.
                int property = GetColorProperty(material);
                if (property < 0) continue;
                renderer.GetPropertyBlock(colorBlock, i);
                if (colorBlock.isEmpty) renderer.GetPropertyBlock(colorBlock);
                // Kolor zachowujący krycie.
                Color color = particleColor;
                color.a = material.GetColor(property).a;
                colorBlock.SetColor(property, color);
                renderer.SetPropertyBlock(colorBlock, i);
            }
        }
    }

    /// \brief Wybiera właściwość koloru.
    /// \param material Materiał renderera.
    /// \return Identyfikator lub minus jeden.
    private static int GetColorProperty(Material material)
    {
        if (material == null) return -1;
        if (material.HasProperty(BaseColorId)) return BaseColorId;
        return material.HasProperty(ColorId) ? ColorId : -1;
    }

    /// \brief Aktualizuje ustawienia cząstek.
    public void ApplyParticleSettings()
    {
        TrimToLimit();
        // Bieżąca cząstka.
        foreach (Particle p in particles)
            if (p.body != null) p.body.mass = Mathf.Max(0.01f, particleMass);
    }

    /// \brief Ogranicza liczbę cząstek.
    void TrimToLimit()
    {
        // Aktualny limit cząstek.
        int limit = Mathf.Clamp(maxParticles, 0, 500);
        while (particles.Count > limit) RemoveAt(0);
    }

    /// \brief Usuwa wybraną cząstkę.
    /// \param index Indeks cząstki.
    void RemoveAt(int index)
    {
        // Ciało cząstki.
        Rigidbody body = particles[index].body;
        if (body != null)
        {
            body.gameObject.SetActive(false);
            Destroy(body.gameObject);
        }
        particles.RemoveAt(index);
    }

    /// \brief Usuwa wszystkie cząstki.
    public void ClearParticles()
    {
        particles.Clear();
        emissionCredit = 0f;
        if (particleRoot != null)
        {
            particleRoot.SetActive(false);
            Destroy(particleRoot);
            particleRoot = null;
        }
    }

    /// \brief Czyści cząstki emitera.
    void OnDisable() { ClearParticles(); }
}
