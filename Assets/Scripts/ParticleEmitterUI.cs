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
        if (clearParticlesButton) clearParticlesButton.onClick.RemoveListener(ClearParticles);
    }
}
