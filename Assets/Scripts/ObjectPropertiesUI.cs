using TMPro;
using UnityEngine;
using UnityEngine.UI;
using System.Globalization;

/// \brief Panel właściwości obiektu.
public class ObjectPropertiesUI : MonoBehaviour
{
    /// \brief Panel właściwości.
    public GameObject panel;
    /// \brief Przełącznik fizyki obiektu.
    public Toggle physicsToggle;
    /// \brief Pole masy.
    public TMP_InputField massInput;
    /// \brief Przełącznik źródła grawitacji.
    public Toggle gravityToggle;
    /// \brief Sekcja grawitacji.
    public GameObject gravityFields;
    /// \brief Pole siły źródła.
    public TMP_InputField strengthInput;
    /// \brief Pole zasięgu.
    public TMP_InputField rangeInput;
    /// \brief Pole odległości zmiękczania.
    public TMP_InputField minimumDistanceInput;

    /// \brief Przełącznik masy źródła.
    [Header("Grawitacja źródła")]
    public Toggle useSourceMassToggle;
    /// \brief Sekcja prędkości.
    [Header("Prędkość obiektu")]
    public GameObject velocityFields;
    /// \brief Pole prędkości X.
    public TMP_InputField velocityX;
    /// \brief Pole prędkości Y.
    public TMP_InputField velocityY;
    /// \brief Pole prędkości Z.
    public TMP_InputField velocityZ;
    /// \brief Przycisk ustawiania prędkości.
    public Button applyVelocityButton;

    /// \brief Wybrany obiekt.
    private PhysicsObject selected;
    /// \brief Źródło wybranego obiektu.
    private GravitySource source;
    /// \brief Trwa wczytywanie ustawień.
    private bool loading;

    /// \brief Podłącza zdarzenia panelu.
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

    /// \brief Pokazuje właściwości obiektu.
    /// \param obj Wybrany obiekt.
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

    /// \brief Ukrywa panel właściwości.
    public void Hide()
    {
        selected = null;
        source = null;

        if (velocityFields != null) velocityFields.SetActive(false);
        if (gravityFields != null) gravityFields.SetActive(false);
        if (panel != null) panel.SetActive(false);
    }

    /// \brief Odświeża dostępność kontrolek.
    void UpdateControls()
    {
        gravityFields.SetActive(source.enabledGravity);
        massInput.interactable = selected.isPhysics || (source.enabledGravity && source.useSourceMass);
        strengthInput.interactable = !source.useSourceMass;
        // Widoczność pól prędkości.
        bool showVelocity = useSourceMassToggle != null && useSourceMassToggle.isOn;
        if (velocityFields != null) velocityFields.SetActive(showVelocity);
        if (applyVelocityButton != null)
            applyVelocityButton.interactable = showVelocity && selected.isPhysics &&
                selected.Body != null && !selected.Body.isKinematic;
    }

    /// \brief Przełącza fizykę obiektu.
    /// \param value Stan przełącznika.
    void ChangePhysics(bool value)
    {
        if (loading || !selected) return;
        selected.isPhysics = value;
        selected.ApplySettings();
        UpdateControls();
        RefreshVelocity();
    }
    /// \brief Ustawia masę obiektu.
    /// \param text Wpisana masa.
    void ChangeMass(string text)
    {
        if (loading || !selected) return;
        // Odczytana masa.
        if (TryNumber(text, out float value)) selected.mass = Mathf.Max(0.01f, value);
        selected.ApplySettings();
        massInput.SetTextWithoutNotify(Format(selected.mass));
    }
    /// \brief Przełącza źródło grawitacji.
    /// \param value Stan przełącznika.
    void ChangeGravity(bool value)
    {
        if (loading || !source) return;
        source.enabledGravity = value;
        UpdateControls();
        if (value) RefreshVelocity();
    }
    /// \brief Przełącza tryb grawitacji.
    /// \param value Użycie masy źródła.
    public void ChangeSourceMassMode(bool value)
    {
        if (loading || !source) return;
        source.useSourceMass = value;
        UpdateControls();
        if (value) RefreshVelocity();
    }
    /// \brief Ustawia siłę źródła.
    /// \param text Wpisana siła.
    void ChangeStrength(string text)
    {
        if (loading || !source) return;
        // Odczytana siła.
        if (TryNumber(text, out float value)) source.strength = Mathf.Max(0, value);
        strengthInput.SetTextWithoutNotify(Format(source.strength));
    }
    /// \brief Ustawia zasięg źródła.
    /// \param text Wpisany zasięg.
    void ChangeRange(string text)
    {
        if (loading || !source) return;
        // Odczytany zasięg.
        if (TryNumber(text, out float value)) source.range = Mathf.Max(0, value);
        rangeInput.SetTextWithoutNotify(Format(source.range));
    }
    /// \brief Ustawia odległość zmiękczania.
    /// \param text Wpisana odległość.
    void ChangeMinimumDistance(string text)
    {
        if (loading || !source) return;
        // Odczytana odległość.
        if (TryNumber(text, out float value)) source.minimumDistance = Mathf.Max(0.01f, value);
        minimumDistanceInput.SetTextWithoutNotify(Format(source.minimumDistance));
    }

    /// \brief Ustawia prędkość obiektu.
    public void ApplyVelocity()
    {
        if (loading || !selected || useSourceMassToggle == null || !useSourceMassToggle.isOn ||
            !selected.isPhysics || selected.Body == null || selected.Body.isKinematic ||
            velocityX == null || velocityY == null || velocityZ == null) return;
        // x — Składowa prędkości X.
        // y — Składowa prędkości Y.
        if (!TryNumber(velocityX.text, out float x) || !TryNumber(velocityY.text, out float y) ||
            // Składowa prędkości Z.
            !TryNumber(velocityZ.text, out float z)) { RefreshVelocity(); return; }
        // Wektor prędkości.
        Vector3 v = new Vector3(x, y, z);
#if UNITY_6000_0_OR_NEWER
        selected.Body.linearVelocity = v;
#else
        selected.Body.velocity = v;
#endif
        selected.Body.WakeUp();
        RefreshVelocity();
    }

    /// \brief Wyświetla aktualną prędkość.
    void RefreshVelocity()
    {
        // Wektor prędkości.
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

    /// \brief Formatuje liczbę.
    /// \param value Wartość liczbowa.
    /// \return Tekst liczby.
    static string Format(float value) => value.ToString("G7", CultureInfo.InvariantCulture);
    /// \brief Odczytuje liczbę.
    /// \param text Tekst wejściowy.
    /// \param[out] value Odczytana liczba.
    /// \return Wynik odczytu.
    static bool TryNumber(string text, out float value)
    {
        return float.TryParse(text.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out value)
            && !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
