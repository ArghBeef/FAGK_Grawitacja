using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// \brief Wybór obiektów.
[RequireComponent(typeof(RuntimeMoveGizmo))]
public class ObjectSelector : MonoBehaviour
{
    /// \brief Kamera sceny.
    public Camera sceneCamera;
    /// \brief Moduł stawiania obiektów.
    public ObjectSpawner spawner;
    /// \brief Panel właściwości obiektu.
    public ObjectPropertiesUI propertiesUI;
    /// \brief Panel właściwości emitera.
    public ParticleEmitterUI particleEmitterUI;
    /// \brief Warstwy wyboru obiektów.
    public LayerMask selectableMask;

    /// \brief Klawisz kopiowania.
    [Header("Kopiowanie obiektów")]
    public Key copyKey = Key.C;
    /// \brief Klawisz wklejania.
    public Key pasteKey = Key.V;

    /// \brief Uchwyty przesuwania.
    private RuntimeMoveGizmo gizmo;
    /// \brief Wybrany obiekt.
    private PhysicsObject selected;
    /// \brief Rodzic kopii schowka.
    private GameObject clipboardRoot;
    /// \brief Kopia w schowku.
    private GameObject snapshot;
    /// \brief Zapamiętany obiekt nadrzędny.
    private Transform copiedParent;
    /// \brief Zapamiętana pozycja.
    private Vector3 copiedPosition;
    /// \brief Zapamiętana skala.
    private Vector3 copiedScale;
    /// \brief Zapamiętana prędkość liniowa.
    private Vector3 copiedVelocity;
    /// \brief Zapamiętana prędkość kątowa.
    private Vector3 copiedAngularVelocity;
    /// \brief Zapamiętany obrót.
    private Quaternion copiedRotation;

    /// \brief Inicjuje wybór obiektów.
    void Awake()
    {
        gizmo = GetComponent<RuntimeMoveGizmo>();
        clipboardRoot = new GameObject("Object Clipboard (Inactive)");
        clipboardRoot.SetActive(false);
    }

    /// \brief Obsługuje wybór obiektów.
    void Update()
    {
        // Aktywna mysz.
        Mouse mouse = Mouse.current;
        // Kamera wyboru.
        Camera cam = sceneCamera != null ? sceneCamera : Camera.main;
        if (cam == null || propertiesUI == null) return;
        if (selected == null)
        {
            if (gizmo.IsDragging) gizmo.EndDrag();
            if (particleEmitterUI != null) particleEmitterUI.Hide();
        }
        if (spawner != null && spawner.IsPlacing)
        {
            if (selected != null) Select(null);
            return;
        }
        if (mouse == null || mouse.rightButton.isPressed || !Application.isFocused)
        {
            gizmo.EndDrag();
            return;
        }
        if (gizmo.IsDragging)
        {
            if (mouse.leftButton.isPressed) gizmo.Drag(cam, mouse.position.ReadValue());
            else gizmo.EndDrag();
            return;
        }
        // Aktywna klawiatura.
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && !IsEditingText())
        {
            if (keyboard[copyKey].wasPressedThisFrame) CopySelected();
            if (keyboard[pasteKey].wasPressedThisFrame) Paste();
        }
        if (!mouse.leftButton.wasPressedThisFrame) return;
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;
        // Pozycja kursora.
        Vector2 pointer = mouse.position.ReadValue();
        Physics.SyncTransforms();
        gizmo.Refresh(cam);
        if (gizmo.TryBeginDrag(cam, pointer)) return;
        // Trafienie promienia.
        if (Physics.Raycast(cam.ScreenPointToRay(pointer), out RaycastHit hit, 1000f, selectableMask))
        {
            // Obiekt fizyczny.
            PhysicsObject obj = hit.collider.GetComponentInParent<PhysicsObject>();
            if (obj != null) { Select(obj); return; }
        }
        Select(null);
    }

    /// \brief Odświeża uchwyty przesuwania.
    void LateUpdate()
    {
        if (gizmo != null)
            gizmo.Refresh(sceneCamera != null ? sceneCamera : Camera.main);
    }

    /// \brief Ustawia wybrany obiekt.
    /// \param obj Wybierany obiekt.
    void Select(PhysicsObject obj)
    {
        selected = obj;
        if (particleEmitterUI != null) particleEmitterUI.Hide();
        if (obj == null)
        {
            gizmo.Hide();
            propertiesUI.Hide();
        }
        else
        {
            // Emiter wybranego obiektu.
            GravityParticleEmitter emitter = obj.GetComponent<GravityParticleEmitter>();
            if (emitter != null)
            {
                propertiesUI.Hide();
                if (particleEmitterUI != null) particleEmitterUI.Show(emitter);
                else Debug.LogWarning("Assign Particle Emitter UI on ObjectSelector.", this);
            }
            else propertiesUI.Show(obj);
            gizmo.Show(obj);
        }
    }

    /// \brief Kopiuje wybrany obiekt.
    public void CopySelected()
    {
        if (selected == null || gizmo.IsDragging) return;
        if (snapshot != null) Destroy(snapshot);
        // Nieaktywny schowek wyłącza kolizje i grawitację.
        snapshot = Instantiate(selected.gameObject, clipboardRoot.transform, true);
        copiedParent = selected.transform.parent;
        copiedPosition = selected.transform.position;
        copiedRotation = selected.transform.rotation;
        copiedScale = selected.transform.localScale;
        copiedVelocity = copiedAngularVelocity = Vector3.zero;
        // Ciało obiektu.
        Rigidbody body = selected.Body;
        if (body != null && !body.isKinematic)
        {
#if UNITY_6000_0_OR_NEWER
            copiedVelocity = body.linearVelocity;
#else
            copiedVelocity = body.velocity;
#endif
            copiedAngularVelocity = body.angularVelocity;
        }
    }

    /// \brief Wkleja obiekt schowka.
    public void Paste()
    {
        if (snapshot == null || gizmo.IsDragging) return;
        // Rodzic wklejanego obiektu.
        Transform parent = copiedParent != null ? copiedParent : (spawner != null ? spawner.objectsParent : null);
        // Wklejony obiekt.
        GameObject clone = Instantiate(snapshot, copiedPosition, copiedRotation, parent);
        clone.name = snapshot.name.Replace("(Clone)", "").Trim() + " (Copy)";
        clone.transform.localScale = copiedScale;
        // Obiekt fizyczny.
        PhysicsObject obj = clone.GetComponent<PhysicsObject>();
        if (obj == null) { Destroy(clone); return; }
        obj.ApplySettings();
        // Ciało obiektu.
        Rigidbody body = obj.Body;
        if (body != null && !body.isKinematic)
        {
#if UNITY_6000_0_OR_NEWER
            body.linearVelocity = copiedVelocity;
#else
            body.velocity = copiedVelocity;
#endif
            body.angularVelocity = copiedAngularVelocity;
            body.WakeUp();
        }
        Physics.SyncTransforms();
        Select(obj);
    }

    /// \brief Sprawdza edycję tekstu.
    /// \return Stan edycji tekstu.
    public static bool IsEditingText()
    {
        // Aktywny element UI.
        GameObject focus = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
        if (focus == null) return false;
        // Pole TextMesh Pro.
        TMP_InputField tmp = focus.GetComponentInParent<TMP_InputField>();
        // Klasyczne pole tekstowe.
        InputField legacy = focus.GetComponentInParent<InputField>();
        return (tmp != null && tmp.isFocused) || (legacy != null && legacy.isFocused);
    }

    /// \brief Czyści wybór obiektu.
    void OnDisable()
    {
        if (gizmo != null) gizmo.Hide();
        if (propertiesUI != null) propertiesUI.Hide();
        if (particleEmitterUI != null) particleEmitterUI.Hide();
        selected = null;
    }

    /// \brief Usuwa obiekt schowka.
    void OnDestroy() { if (clipboardRoot != null) Destroy(clipboardRoot); }
}
