using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// \brief Stawianie obiektów.
public class ObjectSpawner : MonoBehaviour
{
    /// \brief Kamera sceny.
    public Camera sceneCamera;
    /// \brief Panel wyboru obiektów.
    public GameObject spawnPanel;
    /// \brief Rodzic nowych obiektów.
    public Transform objectsParent;
    /// \brief Warstwy stawiania obiektów.
    public LayerMask placementMask;
    /// \brief Materiał podglądu obiektu.
    public Material previewMaterial;
    /// \brief Odsunięcie od powierzchni.
    public float placementOffset = 0.02f;

    /// \brief Panel wyboru koloru.
    [Header("Kolor obiektu")]
    public GameObject colorPanel;
    /// \brief Suwak czerwieni.
    public Slider redSlider;
    /// \brief Suwak zieleni.
    public Slider greenSlider;
    /// \brief Suwak niebieskiego.
    public Slider blueSlider;
    /// \brief Wybrany kolor.
    public Color selectedColor = Color.white;


    /// \brief Klawisz menu obiektów.
    [Header("Klawisze")]
    public Key spawnMenuKey = Key.Tab;
    /// \brief Klawisz anulowania.
    public Key cancelKey = Key.Escape;

    /// \brief Wybrany prefab.
    private GameObject selectedPrefab;
    /// \brief Podgląd ustawienia obiektu.
    private GameObject preview;
    /// \brief Stan fizyki obiektu.
    private bool selectedPhysics;

    /// \brief Inicjuje panele.
    void Start()
    {
        if (spawnPanel != null) spawnPanel.SetActive(false);
        if (colorPanel != null) colorPanel.SetActive(false);
        SetupColorSlider(redSlider, selectedColor.r);
        SetupColorSlider(greenSlider, selectedColor.g);
        SetupColorSlider(blueSlider, selectedColor.b);
    }

    /// \brief Inicjuje suwak koloru.
    /// \param slider Suwak kanału.
    /// \param value Wartość początkowa.
    void SetupColorSlider(Slider slider, float value)
    {
        if (slider == null) return;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.SetValueWithoutNotify(value);
        slider.onValueChanged.AddListener(_ => UpdateSelectedColor());
    }

    /// \brief Odświeża wybrany kolor.
    public void UpdateSelectedColor()
    {
        selectedColor = new Color(
            redSlider != null ? redSlider.value : selectedColor.r,
            greenSlider != null ? greenSlider.value : selectedColor.g,
            blueSlider != null ? blueSlider.value : selectedColor.b,
            1f);
        ApplyColor(preview, selectedColor, true);
    }

    /// \brief Nadaje kolor obiektowi.
    /// \param target Kolorowany obiekt.
    /// \param color Nowy kolor.
    /// \param keepPreviewAlpha Zachowanie krycia podglądu.
    void ApplyColor(GameObject target, Color color, bool keepPreviewAlpha)
    {
        if (target == null) return;
        // Komponent renderowania.
        foreach (Renderer renderer in target.GetComponentsInChildren<Renderer>())
        {
            // Każdy obiekt otrzymuje własne materiały.
            // Materiały instancji.
            Material[] materials = renderer.materials;
            // Bieżący materiał.
            foreach (Material material in materials)
            {
                // Właściwość koloru materiału.
                string property = material.HasProperty("_BaseColor") ? "_BaseColor" :
                                  material.HasProperty("_Color") ? "_Color" : null;
                if (property == null) continue;
                // Kolor wynikowy.
                Color result = color;
                if (keepPreviewAlpha) result.a = material.GetColor(property).a;
                material.SetColor(property, result);
            }
        }
    }

    /// \brief Obsługuje stawianie obiektów.
    void Update()
    {
        // Aktywna klawiatura.
        Keyboard keyboard = Keyboard.current;
        // Aktywna mysz.
        Mouse mouse = Mouse.current;
        if (keyboard != null)
        {
            if (keyboard[spawnMenuKey].wasPressedThisFrame && spawnPanel != null)
                spawnPanel.SetActive(!spawnPanel.activeSelf);
            if (keyboard[cancelKey].wasPressedThisFrame) CancelPlacement();
        }
        if (selectedPrefab == null || mouse == null) return;

        // Kamera stawiania.
        Camera cam = sceneCamera != null ? sceneCamera : Camera.main;
        if (cam == null) return;
        // valid — Trafienie dozwolonej powierzchni.
        // hit — Dane trafienia.
        bool valid = Physics.Raycast(cam.ScreenPointToRay(mouse.position.ReadValue()), out RaycastHit hit, 1000f, placementMask);
        if (preview != null) preview.SetActive(valid);
        if (!valid) return;

        // Pozycja nowego obiektu.
        Vector3 position = hit.point + hit.normal * placementOffset;
        if (preview != null) preview.transform.position = position;
        if (mouse.leftButton.wasPressedThisFrame && !mouse.rightButton.isPressed &&
            !(EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()))
        {
            // Utworzony obiekt.
            GameObject obj = Instantiate(selectedPrefab, position, Quaternion.identity, objectsParent);
            // Ustawienia fizyki obiektu.
            PhysicsObject properties = obj.GetComponent<PhysicsObject>();
            if (properties == null) properties = obj.AddComponent<PhysicsObject>();
            // Rozpoznanie emitera.
            bool isEmitter = obj.GetComponent<GravityParticleEmitter>() != null;
            properties.isPhysics = !isEmitter && selectedPhysics;
            properties.ApplySettings();
            ApplyColor(obj, selectedColor, false);
            if (!isEmitter && !obj.TryGetComponent<GravitySource>(out _)) obj.AddComponent<GravitySource>();
            Physics.SyncTransforms();
        }
    }

    /// \brief Wybiera prefab obiektu.
    /// \param prefab Wybrany prefab.
    /// \param physicsEnabled Stan fizyki.
    public void SelectPrefab(GameObject prefab, bool physicsEnabled)
    {
        CancelPlacement();
        if (prefab == null) return;
        selectedPrefab = prefab;
        selectedPhysics = physicsEnabled;
        preview = Instantiate(prefab);
        // Emiter podglądu.
        foreach (GravityParticleEmitter emitter in preview.GetComponentsInChildren<GravityParticleEmitter>(true)) emitter.enabled = false;
        // Ciało podglądu.
        foreach (Rigidbody rb in preview.GetComponentsInChildren<Rigidbody>()) { rb.isKinematic = true; rb.useGravity = false; }
        // Kolider podglądu.
        foreach (Collider collider in preview.GetComponentsInChildren<Collider>()) collider.enabled = false;
        // Komponent fizyki podglądu.
        foreach (PhysicsObject obj in preview.GetComponentsInChildren<PhysicsObject>()) obj.enabled = false;
        // Źródło grawitacji podglądu.
        foreach (GravitySource source in preview.GetComponentsInChildren<GravitySource>()) source.enabled = false;
        // Komponent renderowania.
        foreach (Renderer renderer in preview.GetComponentsInChildren<Renderer>())
            if (previewMaterial != null) renderer.material = previewMaterial;
        ApplyColor(preview, selectedColor, true);
        if (spawnPanel != null) spawnPanel.SetActive(false);
        if (colorPanel != null) colorPanel.SetActive(true);
    }

    /// \brief Anuluje stawianie obiektu.
    public void CancelPlacement()
    {
        selectedPrefab = null;
        if (preview != null) { preview.SetActive(false); Destroy(preview); }
        preview = null;
        if (colorPanel != null) colorPanel.SetActive(false);
    }

    /// \brief Stan stawiania obiektu.
    public bool IsPlacing => selectedPrefab != null;
}
