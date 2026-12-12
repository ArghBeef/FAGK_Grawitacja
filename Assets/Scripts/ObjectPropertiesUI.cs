using TMPro;
using UnityEngine;
using UnityEngine.UI;
using System.Globalization;

public class ObjectPropertiesUI : MonoBehaviour
{
    public GameObject panel;
    public Toggle physicsToggle;
    public TMP_InputField massInput;
    public Toggle gravityToggle;
    public GameObject gravityFields;
    public TMP_InputField strengthInput;
    public TMP_InputField rangeInput;
    public TMP_InputField minimumDistanceInput;

    [Header("Newtonian controls")]
    public Toggle useSourceMassToggle;
    [Header("Optional velocity controls")]
    public GameObject velocityFields;
    public TMP_InputField velocityX, velocityY, velocityZ;
    public Button applyVelocityButton;

    private PhysicsObject selected;
    private GravitySource source;
    private bool loading;

    void Start()
    {
        physicsToggle.onValueChanged.AddListener(ChangePhysics);
        massInput.onEndEdit.AddListener(ChangeMass);
        gravityToggle.onValueChanged.AddListener(ChangeGravity);
        strengthInput.onEndEdit.AddListener(ChangeStrength);
        rangeInput.onEndEdit.AddListener(ChangeRange);
        minimumDistanceInput.onEndEdit.AddListener(ChangeMinimumDistance);
        if (useSourceMassToggle != null) useSourceMassToggle.onValueChanged.AddListener(ChangeSourceMassMode);
        if (applyVelocityButton != null) applyVelocityButton.onClick.AddListener(ApplyVelocity);
        Hide();
    }

    public void Show(PhysicsObject obj)
    {
        selected = obj;
        source = obj.GetComponent<GravitySource>();
        if (!source) source = obj.gameObject.AddComponent<GravitySource>();
        loading = true;
        panel.SetActive(true);
        physicsToggle.SetIsOnWithoutNotify(selected.isPhysics);
        massInput.SetTextWithoutNotify(Format(selected.mass));
        gravityToggle.SetIsOnWithoutNotify(source.enabledGravity);
        strengthInput.SetTextWithoutNotify(Format(source.strength));
        rangeInput.SetTextWithoutNotify(Format(source.range));
        minimumDistanceInput.SetTextWithoutNotify(Format(source.minimumDistance));
        if (useSourceMassToggle != null) useSourceMassToggle.SetIsOnWithoutNotify(source.useSourceMass);
        UpdateControls();
        RefreshVelocity();
        loading = false;
    }

    public void Hide()
    {
        selected = null;
        source = null;

        if (velocityFields != null) velocityFields.SetActive(false);
        if (gravityFields != null) gravityFields.SetActive(false);
        if (panel != null) panel.SetActive(false);
    }

    void UpdateControls()
    {
        gravityFields.SetActive(source.enabledGravity);
        massInput.interactable = selected.isPhysics || (source.enabledGravity && source.useSourceMass);
        strengthInput.interactable = !source.useSourceMass;
        bool showVelocity = useSourceMassToggle != null && useSourceMassToggle.isOn;
        if (velocityFields != null) velocityFields.SetActive(showVelocity);
        if (applyVelocityButton != null)
            applyVelocityButton.interactable = showVelocity && selected.isPhysics &&
                selected.Body != null && !selected.Body.isKinematic;
    }

    void ChangePhysics(bool value)
    {
        if (loading || !selected) return;
        selected.isPhysics = value;
        selected.ApplySettings();
        UpdateControls();
        RefreshVelocity();
    }
    void ChangeMass(string text)
    {
        if (loading || !selected) return;
        if (TryNumber(text, out float value)) selected.mass = Mathf.Max(0.01f, value);
        selected.ApplySettings();
        massInput.SetTextWithoutNotify(Format(selected.mass));
    }
    void ChangeGravity(bool value)
    {
        if (loading || !source) return;
        source.enabledGravity = value;
        UpdateControls();
        if (value) RefreshVelocity();
    }
    public void ChangeSourceMassMode(bool value)
    {
        if (loading || !source) return;
        source.useSourceMass = value;
        UpdateControls();
        if (value) RefreshVelocity();
    }
    void ChangeStrength(string text)
    {
        if (loading || !source) return;
        if (TryNumber(text, out float value)) source.strength = Mathf.Max(0, value);
        strengthInput.SetTextWithoutNotify(Format(source.strength));
    }
    void ChangeRange(string text)
    {
        if (loading || !source) return;
        if (TryNumber(text, out float value)) source.range = Mathf.Max(0, value);
        rangeInput.SetTextWithoutNotify(Format(source.range));
    }
    void ChangeMinimumDistance(string text)
    {
        if (loading || !source) return;
        if (TryNumber(text, out float value)) source.minimumDistance = Mathf.Max(0.01f, value);
        minimumDistanceInput.SetTextWithoutNotify(Format(source.minimumDistance));
    }

    public void ApplyVelocity()
    {
        if (loading || !selected || useSourceMassToggle == null || !useSourceMassToggle.isOn ||
            !selected.isPhysics || selected.Body == null || selected.Body.isKinematic ||
            velocityX == null || velocityY == null || velocityZ == null) return;
        if (!TryNumber(velocityX.text, out float x) || !TryNumber(velocityY.text, out float y) ||
            !TryNumber(velocityZ.text, out float z)) { RefreshVelocity(); return; }
        Vector3 v = new Vector3(x, y, z);
#if UNITY_6000_0_OR_NEWER
        selected.Body.linearVelocity = v;
#else
        selected.Body.velocity = v;
#endif
        selected.Body.WakeUp();
        RefreshVelocity();
    }

    void RefreshVelocity()
    {
        Vector3 v = Vector3.zero;
        if (selected != null && selected.isPhysics && selected.Body != null && !selected.Body.isKinematic)
        {
#if UNITY_6000_0_OR_NEWER
            v = selected.Body.linearVelocity;
#else
            v = selected.Body.velocity;
#endif
        }
        if (velocityX != null) velocityX.SetTextWithoutNotify(Format(v.x));
        if (velocityY != null) velocityY.SetTextWithoutNotify(Format(v.y));
        if (velocityZ != null) velocityZ.SetTextWithoutNotify(Format(v.z));
    }

    static string Format(float value) => value.ToString("G7", CultureInfo.InvariantCulture);
    static bool TryNumber(string text, out float value)
    {
        return float.TryParse(text.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out value)
            && !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
