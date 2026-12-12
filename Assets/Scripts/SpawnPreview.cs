
using UnityEngine;
using UnityEngine.UI;

/// \brief Podgląd prefabu.
public class SpawnPreview : MonoBehaviour
{
    /// \brief Wyświetlany prefab.
    [Header("Podgląd")]
    public GameObject prefab;
    /// \brief Obraz podglądu.
    public RawImage rawImage;

    /// \brief Rozdzielczość tekstury podglądu.
    [Header("Ustawienia")]
    public int textureSize = 256;
    /// \brief Prędkość obracania podglądu.
    public float rotationSpeed = 20f;
    /// \brief Odległość kamery podglądu.
    public float cameraDistance = 3f;

    /// \brief Instancja podglądu.
    private GameObject previewObject;
    /// \brief Rodzic podglądu.
    private GameObject previewRoot;
    /// \brief Kamera podglądu.
    private Camera previewCamera;
    /// \brief Tekstura renderowana podglądu.
    private RenderTexture renderTexture;

    /// \brief Tworzy podgląd prefabu.
    void Start()
    {
        if (prefab == null || rawImage == null)
            return;

        previewRoot = new GameObject("Preview_" + prefab.name);

        // Rozdziela podglądy w scenie.
        // Identyfikator podglądu.
        int id = GetInstanceID() & 0xFFFF;
        previewRoot.transform.position =
            new Vector3(id * 10f, -10000f, 0f);

        previewObject = Instantiate(
            prefab,
            previewRoot.transform
        );

        previewObject.transform.localPosition = Vector3.zero;
        previewObject.transform.localRotation = Quaternion.identity;

        // Wyłącza fizykę podglądu.
        // Ciało podglądu.
        foreach (Rigidbody rb in
            previewObject.GetComponentsInChildren<Rigidbody>())
        {
            rb.isKinematic = true;
            rb.useGravity = false;
        }

        // Skrypt podglądu.
        foreach (MonoBehaviour script in
            previewObject.GetComponentsInChildren<MonoBehaviour>())
        {
            script.enabled = false;
        }

        // Warstwa podglądu.
        int layer = LayerMask.NameToLayer("Preview3D");

        if (layer < 0)
        {
            Debug.LogError("Create Preview3D layer first!");
            return;
        }

        SetLayer(previewObject, layer);

        // Obiekt kamery podglądu.
        GameObject cameraObject = new GameObject("PreviewCamera");
        cameraObject.transform.SetParent(previewRoot.transform);

        previewCamera = cameraObject.AddComponent<Camera>();

        previewCamera.cullingMask = 1 << layer;
        previewCamera.clearFlags = CameraClearFlags.SolidColor;
        previewCamera.backgroundColor = new Color(0, 0, 0, 0);
        previewCamera.orthographic = true;
        previewCamera.orthographicSize = 1.5f;
        previewCamera.enabled = true;

        cameraObject.transform.localPosition =
            new Vector3(0, 1, -cameraDistance);

        cameraObject.transform.LookAt(previewObject.transform.position);

        renderTexture = new RenderTexture(
            textureSize,
            textureSize,
            16
        );

        renderTexture.Create();

        previewCamera.targetTexture = renderTexture;
        rawImage.texture = renderTexture;
    }

    /// \brief Obraca obiekt podglądu.
    void Update()
    {
        if (previewObject != null)
        {
            previewObject.transform.Rotate(
                Vector3.up,
                rotationSpeed * Time.deltaTime,
                Space.World
            );
        }
    }

    /// \brief Ustawia warstwę hierarchii.
    /// \param obj Obiekt nadrzędny.
    /// \param layer Numer warstwy.
    void SetLayer(GameObject obj, int layer)
    {
        obj.layer = layer;

        // Obiekt potomny.
        foreach (Transform child in obj.transform)
            SetLayer(child.gameObject, layer);
    }

    /// \brief Usuwa zasoby podglądu.
    void OnDestroy()
    {
        if (previewCamera != null)
            previewCamera.targetTexture = null;

        if (renderTexture != null)
        {
            renderTexture.Release();
            Destroy(renderTexture);
        }

        if (previewRoot != null)
            Destroy(previewRoot);
    }
}
