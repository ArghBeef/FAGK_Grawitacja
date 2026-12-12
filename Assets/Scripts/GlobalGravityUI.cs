using TMPro;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;

public class GlobalGravityUI : MonoBehaviour
{
    public GravityManager manager;
    public Toggle enabledToggle;
    public TMP_InputField directionX, directionY, directionZ, strengthInput;
    public TMP_InputField gravitationalConstantInput;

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

    void SetupDirection(TMP_InputField field, float value)
    {
        if (field == null) return;
        field.SetTextWithoutNotify(value.ToString("F2", CultureInfo.InvariantCulture));
        field.onEndEdit.AddListener(UpdateDirection);
    }

    void SetGravityEnabled(bool value)
    {
        if (manager != null) manager.globalGravityEnabled = value;
    }

    void UpdateDirection(string text)
    {
        if (manager == null) return;
        Vector3 direction = manager.gravityDirection;
        if (directionX != null && TryNumber(directionX.text, out float x)) direction.x = x;
        if (directionY != null && TryNumber(directionY.text, out float y)) direction.y = y;
        if (directionZ != null && TryNumber(directionZ.text, out float z)) direction.z = z;
        manager.gravityDirection = direction;
    }

    void UpdateStrength(string text)
    {
        if (manager == null) return;
        if (TryNumber(text, out float value)) manager.gravityStrength = Mathf.Max(0f, value);
        if (strengthInput != null)
            strengthInput.SetTextWithoutNotify(manager.gravityStrength.ToString("F2", CultureInfo.InvariantCulture));
    }

    void UpdateConstant(string text)
    {
        if (manager == null) return;
        if (TryNumber(text, out float value)) manager.SetGravitationalConstant(value);
        if (gravitationalConstantInput != null)
            gravitationalConstantInput.SetTextWithoutNotify(manager.gravitationalConstant.ToString("G7", CultureInfo.InvariantCulture));
    }

    static bool TryNumber(string text, out float value)
    {
        return float.TryParse(text.Replace(',', '.'), NumberStyles.Float,
            CultureInfo.InvariantCulture, out value) &&
            !float.IsNaN(value) && !float.IsInfinity(value);
    }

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
