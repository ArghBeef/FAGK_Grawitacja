using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// \brief Panel ustawień emitera.
public class ParticleEmitterUI : MonoBehaviour
{
    /// \brief Panel właściwości emitera.
    public GameObject panel;
    /// \brief Przełącznik emisji.
    public Toggle emitToggle;
    /// \brief Pole masy.
    public TMP_InputField massInput;
    /// \brief Pole tempa emisji.
    public TMP_InputField flowInput;
    /// \brief Pole limitu cząstek.
    public TMP_InputField maxParticlesInput;
    /// \brief Pole czasu życia.
    public TMP_InputField lifetimeInput;
    /// \brief Pole prędkości początkowej.
    public TMP_InputField speedInput;
    /// \brief Pole kąta rozrzutu.
    public TMP_InputField spreadInput;
    /// \brief Pole skali cząstek.
    public TMP_InputField sizeInput;
    /// \brief Suwak czerwieni cząstek.
    public Slider redSlider;
    /// \brief Suwak zieleni cząstek.
    public Slider greenSlider;
    /// \brief Suwak niebieskiego cząstek.
    public Slider blueSlider;
    /// \brief Podgląd koloru cząstek.
    public Image colorPreview;
    /// \brief Sekcja ustawień emisji.
    public GameObject emissionSettings;
    /// \brief Sekcja wyglądu cząstek.
    public GameObject appearanceSettings;
    /// \brief Przycisk zmiany sekcji.
    public Button appearanceButton;
    /// \brief Licznik aktywnych cząstek.
    public TMP_Text aliveCountText;
    /// \brief Przycisk usuwania cząstek.
    public Button clearParticlesButton;

    /// \brief Wybrany emiter.
    private GravityParticleEmitter selected;

    /// \brief Podłącza zdarzenia panelu.
    void Awake()
    {
        if (emitToggle) emitToggle.onValueChanged.AddListener(ChangeEmission);
        if (massInput) massInput.onEndEdit.AddListener(ChangeMass);
        if (flowInput) flowInput.onEndEdit.AddListener(ChangeFlow);
        if (maxParticlesInput) maxParticlesInput.onEndEdit.AddListener(ChangeCount);
        if (lifetimeInput) lifetimeInput.onEndEdit.AddListener(ChangeLifetime);
        if (speedInput) speedInput.onEndEdit.AddListener(ChangeSpeed);
        if (spreadInput) spreadInput.onEndEdit.AddListener(ChangeSpread);
        if (sizeInput) sizeInput.onEndEdit.AddListener(ChangeSize);
        if (redSlider) redSlider.onValueChanged.AddListener(ChangeColor);
        if (greenSlider) greenSlider.onValueChanged.AddListener(ChangeColor);
        if (blueSlider) blueSlider.onValueChanged.AddListener(ChangeColor);
        if (appearanceButton) appearanceButton.onClick.AddListener(SwitchSettings);
        if (clearParticlesButton) clearParticlesButton.onClick.AddListener(ClearParticles);
        Hide();
    }

    /// \brief Pokazuje ustawienia emitera.
    /// \param emitter Wybrany emiter.
    public void Show(GravityParticleEmitter emitter)
    {
        selected = emitter;
        if (!selected) { Hide(); return; }
        if (panel) panel.SetActive(true);
        if (emitToggle) emitToggle.SetIsOnWithoutNotify(selected.emitParticles);
        SetText(massInput, selected.particleMass);
        SetText(flowInput, selected.flow);
        SetText(maxParticlesInput, selected.maxParticles);
        SetText(lifetimeInput, selected.lifetime);
        SetText(speedInput, selected.initialSpeed);
        SetText(spreadInput, selected.spread);
        SetText(sizeInput, selected.ParticleSize);
        // Kolor wybranego emitera.
        Color color = selected.ParticleColor;
        if (redSlider) redSlider.SetValueWithoutNotify(color.r);
        if (greenSlider) greenSlider.SetValueWithoutNotify(color.g);
        if (blueSlider) blueSlider.SetValueWithoutNotify(color.b);
        if (colorPreview) colorPreview.color = color;
        Update();
    }

    /// \brief Ukrywa panel emitera.
    public void Hide()
    {
        selected = null;
        if (panel) panel.SetActive(false);
    }

    /// \brief Odświeża licznik cząstek.
    void Update()
    {
        if (!selected) { if (panel && panel.activeSelf) Hide(); return; }
        if (aliveCountText) aliveCountText.text = "Particles: " + selected.AliveCount + " / " + selected.maxParticles;
    }

    /// \brief Przełącza emisję cząstek.
    /// \param value Stan przełącznika.
    void ChangeEmission(bool value) { if (selected) selected.emitParticles = value; }
    /// \brief Ustawia masę cząstki.
    /// \param text Wpisana masa.
    void ChangeMass(string text)
    {
        if (!selected) return;
        // Odczytana masa.
        if (TryNumber(text, out float value)) selected.particleMass = Mathf.Clamp(value, 0.01f, 100000f);
        selected.ApplyParticleSettings();
        SetText(massInput, selected.particleMass);
    }
    /// \brief Ustawia tempo emisji.
    /// \param text Wpisane tempo.
    void ChangeFlow(string text)
    {
        if (!selected) return;
        // Odczytane tempo.
        if (TryNumber(text, out float value)) selected.flow = Mathf.Clamp(value, 0f, 2000f);
        SetText(flowInput, selected.flow);
    }
    /// \brief Ustawia limit cząstek.
    /// \param text Wpisany limit.
    void ChangeCount(string text)
    {
        if (!selected) return;
        // Odczytany limit.
        if (TryNumber(text, out float value)) selected.maxParticles = Mathf.RoundToInt(Mathf.Clamp(value, 0f, 500f));
        selected.ApplyParticleSettings();
        SetText(maxParticlesInput, selected.maxParticles);
    }
    /// \brief Ustawia czas życia.
    /// \param text Wpisany czas.
    void ChangeLifetime(string text)
    {
        if (!selected) return;
        // Odczytany czas.
        if (TryNumber(text, out float value)) selected.lifetime = Mathf.Clamp(value, 0.02f, 3600f);
        SetText(lifetimeInput, selected.lifetime);
    }
    /// \brief Ustawia prędkość początkową.
    /// \param text Wpisana prędkość.
    void ChangeSpeed(string text)
    {
        if (!selected) return;
        // Odczytana prędkość.
        if (TryNumber(text, out float value)) selected.initialSpeed = Mathf.Clamp(value, 0f, 1000f);
        SetText(speedInput, selected.initialSpeed);
    }
    /// \brief Ustawia kąt rozrzutu.
    /// \param text Wpisany kąt.
    void ChangeSpread(string text)
    {
        if (!selected) return;
        // Odczytany kąt.
        if (TryNumber(text, out float value)) selected.spread = Mathf.Clamp(value, 0f, 180f);
        SetText(spreadInput, selected.spread);
    }

    /// \brief Zmienia skalę cząstek.
    /// \param text Wpisana skala.
    void ChangeSize(string text)
    {
        if (!selected) return;
        // Odczytana skala.
        if (TryNumber(text, out float value)) selected.SetParticleSize(value);
        SetText(sizeInput, selected.ParticleSize);
    }

    /// \brief Zmienia kolor cząstek.
    /// \param _ Wartość zmienionego suwaka.
    void ChangeColor(float _)
    {
        if (!selected || !redSlider || !greenSlider || !blueSlider) return;
        // Wybrany kolor RGB.
        Color color = new Color(redSlider.value, greenSlider.value, blueSlider.value);
        selected.SetParticleColor(color);
        if (colorPreview) colorPreview.color = color;
    }

    /// \brief Przełącza sekcję ustawień.
    void SwitchSettings()
    {
        if (!appearanceSettings || !emissionSettings) return;
        // Widoczność sekcji wyglądu.
        bool showAppearance = !appearanceSettings.activeSelf;
        emissionSettings.SetActive(!showAppearance);
        appearanceSettings.SetActive(showAppearance);
        // Etykieta zmiany sekcji.
        TMP_Text label = appearanceButton.GetComponentInChildren<TMP_Text>();
        if (label) label.text = showAppearance ? "Emission settings" : "Appearance";
    }

    /// \brief Usuwa cząstki emitera.
    void ClearParticles() { if (selected) selected.ClearParticles(); }

    /// \brief Wyświetla wartość pola.
    /// \param field Pole wejściowe.
    /// \param value Wyświetlana liczba.
    static void SetText(TMP_InputField field, float value)
    {
        if (field) field.SetTextWithoutNotify(value.ToString("G7", CultureInfo.InvariantCulture));
    }
    /// \brief Odczytuje liczbę.
    /// \param text Tekst wejściowy.
    /// \param[out] value Odczytana liczba.
    /// \return Wynik odczytu.
    static bool TryNumber(string text, out float value)
    {
        return float.TryParse(text.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out value)
            && !float.IsNaN(value) && !float.IsInfinity(value);
    }

    /// \brief Odłącza zdarzenia panelu.
    void OnDestroy()
    {
        if (emitToggle) emitToggle.onValueChanged.RemoveListener(ChangeEmission);
        if (massInput) massInput.onEndEdit.RemoveListener(ChangeMass);
        if (flowInput) flowInput.onEndEdit.RemoveListener(ChangeFlow);
        if (maxParticlesInput) maxParticlesInput.onEndEdit.RemoveListener(ChangeCount);
        if (lifetimeInput) lifetimeInput.onEndEdit.RemoveListener(ChangeLifetime);
        if (speedInput) speedInput.onEndEdit.RemoveListener(ChangeSpeed);
        if (spreadInput) spreadInput.onEndEdit.RemoveListener(ChangeSpread);
        if (sizeInput) sizeInput.onEndEdit.RemoveListener(ChangeSize);
        if (redSlider) redSlider.onValueChanged.RemoveListener(ChangeColor);
        if (greenSlider) greenSlider.onValueChanged.RemoveListener(ChangeColor);
        if (blueSlider) blueSlider.onValueChanged.RemoveListener(ChangeColor);
        if (appearanceButton) appearanceButton.onClick.RemoveListener(SwitchSettings);
        if (clearParticlesButton) clearParticlesButton.onClick.RemoveListener(ClearParticles);
    }
}
