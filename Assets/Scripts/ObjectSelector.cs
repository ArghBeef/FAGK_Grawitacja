using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

[RequireComponent(typeof(RuntimeMoveGizmo))]
public class ObjectSelector : MonoBehaviour
{
    public Camera sceneCamera;
    public ObjectSpawner spawner;
    public ObjectPropertiesUI propertiesUI;
    public LayerMask selectableMask;

    [Header("Copy / paste keys")]
    public Key copyKey = Key.C;
    public Key pasteKey = Key.V;

    private RuntimeMoveGizmo gizmo;
    private PhysicsObject selected;
    private GameObject clipboardRoot, snapshot;
    private Transform copiedParent;
    private Vector3 copiedPosition, copiedScale, copiedVelocity, copiedAngularVelocity;
    private Quaternion copiedRotation;

    void Awake()
    {
        gizmo = GetComponent<RuntimeMoveGizmo>();
        clipboardRoot = new GameObject("Object Clipboard (Inactive)");
        clipboardRoot.SetActive(false);
    }

    void Update()
    {
        Mouse mouse = Mouse.current;
        Camera cam = sceneCamera != null ? sceneCamera : Camera.main;
        if (cam == null || propertiesUI == null) return;
        if (selected == null && gizmo.IsDragging) gizmo.EndDrag();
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
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && !IsEditingText())
        {
            if (keyboard[copyKey].wasPressedThisFrame) CopySelected();
            if (keyboard[pasteKey].wasPressedThisFrame) Paste();
        }
        if (!mouse.leftButton.wasPressedThisFrame) return;
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;
        Vector2 pointer = mouse.position.ReadValue();
        Physics.SyncTransforms();
        gizmo.Refresh(cam);
        if (gizmo.TryBeginDrag(cam, pointer)) return;
        if (Physics.Raycast(cam.ScreenPointToRay(pointer), out RaycastHit hit, 1000f, selectableMask))
        {
            PhysicsObject obj = hit.collider.GetComponentInParent<PhysicsObject>();
            if (obj != null) { Select(obj); return; }
        }
        Select(null);
    }

    void LateUpdate()
    {
        if (gizmo != null)
            gizmo.Refresh(sceneCamera != null ? sceneCamera : Camera.main);
    }

    void Select(PhysicsObject obj)
    {
        selected = obj;
        if (obj == null)
        {
            gizmo.Hide();
            propertiesUI.Hide();
        }
        else
        {
            propertiesUI.Show(obj);
            gizmo.Show(obj);
        }
    }

    public void CopySelected()
    {
        if (selected == null || gizmo.IsDragging) return;
        if (snapshot != null) Destroy(snapshot);
        // The clipboard is inactive: it cannot collide or generate gravity.
        snapshot = Instantiate(selected.gameObject, clipboardRoot.transform, true);
        copiedParent = selected.transform.parent;
        copiedPosition = selected.transform.position;
        copiedRotation = selected.transform.rotation;
        copiedScale = selected.transform.localScale;
        copiedVelocity = copiedAngularVelocity = Vector3.zero;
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

    public void Paste()
    {
        if (snapshot == null || gizmo.IsDragging) return;
        Transform parent = copiedParent != null ? copiedParent : (spawner != null ? spawner.objectsParent : null);
        GameObject clone = Instantiate(snapshot, copiedPosition, copiedRotation, parent);
        clone.name = snapshot.name.Replace("(Clone)", "").Trim() + " (Copy)";
        clone.transform.localScale = copiedScale;
        PhysicsObject obj = clone.GetComponent<PhysicsObject>();
        if (obj == null) { Destroy(clone); return; }
        obj.ApplySettings();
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

    public static bool IsEditingText()
    {
        GameObject focus = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
        if (focus == null) return false;
        TMP_InputField tmp = focus.GetComponentInParent<TMP_InputField>();
        InputField legacy = focus.GetComponentInParent<InputField>();
        return (tmp != null && tmp.isFocused) || (legacy != null && legacy.isFocused);
    }

    void OnDisable()
    {
        if (gizmo != null) gizmo.Hide();
        if (propertiesUI != null) propertiesUI.Hide();
        selected = null;
    }

    void OnDestroy() { if (clipboardRoot != null) Destroy(clipboardRoot); }
}
