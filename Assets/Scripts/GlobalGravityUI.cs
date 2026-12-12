using TMPro;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;

/// \brief Panel grawitacji globalnej.
public class GlobalGravityUI : MonoBehaviour
{
    /// \brief Menedżer grawitacji.
    public GravityManager manager;
    /// \brief Przełącznik grawitacji globalnej.
    public Toggle enabledToggle;
    /// \brief Pole kierunku X.
    public TMP_InputField directionX;
    /// \brief Pole kierunku Y.
    public TMP_InputField directionY;
    /// \brief Pole kierunku Z.
    public TMP_InputField directionZ;
    /// \brief Pole siły grawitacji.
    public TMP_InputField strengthInput;
    /// \brief Pole stałej grawitacji.
    public TMP_InputField gravitationalConstantInput;

    /// \brief Podłącza pola panelu.
    void Start()
    {
        if (manager == null)
            manager = GravityManager.Instance;

        if (manager == null)
        {
            Debug.LogError("GlobalGravityUI: Assign a GravityManager in the Inspector.", this);
            return;
        }

        if (enabledToggle != null)
        {
            enabledToggle.SetIsOnWithoutNotify(manager.globalGravityEnabled);
            enabledToggle.onValueChanged.AddListener(SetGravityEnabled);
        }

        SetupDirection(directionX, manager.gravityDirection.x);
        SetupDirection(directionY, manager.gravityDirection.y);
        SetupDirection(directionZ, manager.gravityDirection.z);

        if (strengthInput != null)
        {
            strengthInput.SetTextWithoutNotify(manager.gravityStrength.ToString("F2", CultureInfo.InvariantCulture));
            strengthInput.onEndEdit.AddListener(UpdateStrength);
        }

        if (gravitationalConstantInput != null)
        {
            gravitationalConstantInput.SetTextWithoutNotify(manager.gravitationalConstant.ToString("G7", CultureInfo.InvariantCulture));
            gravitationalConstantInput.onEndEdit.AddListener(UpdateConstant);
        }
    }

    /// \brief Ustawia pole kierunku.
    /// \param field Pole kierunku.
    /// \param value Wartość początkowa.
    void SetupDirection(TMP_InputField field, float value)
    {
        if (field == null) return;
        field.SetTextWithoutNotify(value.ToString("F2", CultureInfo.InvariantCulture));
        field.onEndEdit.AddListener(UpdateDirection);
    }

    /// \brief Przełącza grawitację globalną.
    /// \param value Stan przełącznika.
    void SetGravityEnabled(bool value)
    {
        if (manager != null) manager.globalGravityEnabled = value;
    }

    /// \brief Aktualizuje kierunek grawitacji.
    /// \param text Edytowany tekst.
    void UpdateDirection(string text)
    {
        if (manager == null) return;
        // Nowy kierunek grawitacji.
        Vector3 direction = manager.gravityDirection;
        // Składowa kierunku X.
        if (directionX != null && TryNumber(directionX.text, out float x)) direction.x = x;
        // Składowa kierunku Y.
        if (directionY != null && TryNumber(directionY.text, out float y)) direction.y = y;
        // Składowa kierunku Z.
        if (directionZ != null && TryNumber(directionZ.text, out float z)) direction.z = z;
        manager.gravityDirection = direction;
    }

    /// \brief Aktualizuje siłę grawitacji.
    /// \param text Wpisana siła.
    void UpdateStrength(string text)
    {
        if (manager == null) return;
        // Odczytana siła.
        if (TryNumber(text, out float value)) manager.gravityStrength = Mathf.Max(0f, value);
        if (strengthInput != null)
            strengthInput.SetTextWithoutNotify(manager.gravityStrength.ToString("F2", CultureInfo.InvariantCulture));
    }

    /// \brief Aktualizuje stałą grawitacji.
    /// \param text Wpisana stała.
    void UpdateConstant(string text)
    {
        if (manager == null) return;
        // Odczytana stała.
        if (TryNumber(text, out float value)) manager.SetGravitationalConstant(value);
        if (gravitationalConstantInput != null)
            gravitationalConstantInput.SetTextWithoutNotify(manager.gravitationalConstant.ToString("G7", CultureInfo.InvariantCulture));
    }

    /// \brief Odczytuje liczbę.
    /// \param text Tekst wejściowy.
    /// \param[out] value Odczytana liczba.
    /// \return Wynik odczytu.
    static bool TryNumber(string text, out float value)
    {
        return float.TryParse(text.Replace(',', '.'), NumberStyles.Float,
            CultureInfo.InvariantCulture, out value) &&
            !float.IsNaN(value) && !float.IsInfinity(value);
    }

    /// \brief Odłącza zdarzenia panelu.
    void OnDestroy()
    {
        if (enabledToggle != null) enabledToggle.onValueChanged.RemoveListener(SetGravityEnabled);
        if (directionX != null) directionX.onEndEdit.RemoveListener(UpdateDirection);
        if (directionY != null) directionY.onEndEdit.RemoveListener(UpdateDirection);
        if (directionZ != null) directionZ.onEndEdit.RemoveListener(UpdateDirection);
        if (strengthInput != null) strengthInput.onEndEdit.RemoveListener(UpdateStrength);
        if (gravitationalConstantInput != null) gravitationalConstantInput.onEndEdit.RemoveListener(UpdateConstant);
    }
}
