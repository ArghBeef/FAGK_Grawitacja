using UnityEngine;
using UnityEngine.UI;

/// \brief Sterowanie czasem symulacji.
public class SimulationController : MonoBehaviour
{
    /// \brief Przełącznik symulacji.
    public Toggle simulationToggle;
    /// \brief Stan początkowy symulacji.
    public bool startRunning = false;

    /// \brief Poprzednia skala czasu.
    private float previousTimeScale;

    /// \brief Stan symulacji.
    public bool IsRunning { get; private set; }

    /// \brief Inicjuje stan symulacji.
    void OnEnable()
    {
        previousTimeScale = Time.timeScale;

        if (simulationToggle != null)
            simulationToggle.onValueChanged.AddListener(SetSimulationRunning);

        SetSimulationRunning(startRunning);
    }

    /// \brief Przełącza działanie symulacji.
    /// \param running Stan działania.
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

    /// \brief Synchronizuje pozycje obiektów.
    void LateUpdate()
    {
        if (!IsRunning)
            Physics.SyncTransforms();
    }

    /// \brief Przywraca skalę czasu.
    void OnDisable()
    {
        if (simulationToggle != null)
            simulationToggle.onValueChanged.RemoveListener(SetSimulationRunning);

        Time.timeScale = previousTimeScale;
    }
}