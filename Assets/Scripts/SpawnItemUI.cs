using UnityEngine;
using UnityEngine.UI;

/// \brief Przycisk wyboru obiektu.
[RequireComponent(typeof(Button))]
public class SpawnItemUI : MonoBehaviour
{
    /// \brief Moduł stawiania obiektów.
    public ObjectSpawner spawner;
    /// \brief Prefab przycisku.
    public GameObject prefab;
    /// \brief Stan fizyki obiektu.
    public bool physicsEnabled = true;

    /// \brief Podłącza przycisk wyboru.
    void Awake() { GetComponent<Button>().onClick.AddListener(Spawn); }
    /// \brief Wybiera prefab.
    void Spawn() { if (spawner && prefab) spawner.SelectPrefab(prefab, physicsEnabled); }
}
