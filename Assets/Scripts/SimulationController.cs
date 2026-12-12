using UnityEngine;
using UnityEngine.UI;

public class SimulationController : MonoBehaviour
{
    public Toggle simulationToggle;
    public bool startRunning = false;

    private float previousTimeScale;

    public bool IsRunning { get; private set; }

    void OnEnable()
    {
        previousTimeScale = Time.timeScale;

        if (simulationToggle != null)
            simulationToggle.onValueChanged.AddListener(SetSimulationRunning);

        SetSimulationRunning(startRunning);
    }

    public void SetSimulationRunning(bool running)
    {
        if (!isActiveAndEnabled) return;

        IsRunning = running;

        Physics.SyncTransforms();

        Time.timeScale = running
            ? (previousTimeScale > 0f ? previousTimeScale : 1f)
            : 0f;

        if (simulationToggle != null)
            simulationToggle.SetIsOnWithoutNotify(running);
    }

    void LateUpdate()
    {
        if (!IsRunning)
            Physics.SyncTransforms();
    }

    void OnDisable()
    {
        if (simulationToggle != null)
            simulationToggle.onValueChanged.RemoveListener(SetSimulationRunning);

        Time.timeScale = previousTimeScale;
    }
}