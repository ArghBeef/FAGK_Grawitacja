using UnityEngine;
using UnityEngine.InputSystem;

/// \brief Sterowanie kamerą.
public class FlyCamera : MonoBehaviour
{
    /// \brief Prędkość kamery.
    public float moveSpeed = 8f;
    /// \brief Mnożnik szybkiego ruchu.
    public float sprintMultiplier = 3f;
    /// \brief Czułość myszy.
    public float mouseSensitivity = 0.12f;

    /// \brief Klawisz ruchu naprzód.
    [Header("Klawisze ruchu")]
    public Key forwardKey = Key.W;
    /// \brief Klawisz ruchu wstecz.
    public Key backwardKey = Key.S;
    /// \brief Ruch w lewo.
    public Key leftKey = Key.A;
    /// \brief Ruch w prawo.
    public Key rightKey = Key.D;
    /// \brief Klawisz wznoszenia kamery.
    public Key upKey = Key.Space;
    /// \brief Klawisz opuszczania kamery.
    public Key downKey = Key.LeftCtrl;
    /// \brief Klawisz szybkiego ruchu.
    public Key sprintKey = Key.LeftShift;

    /// \brief Kąt pochylenia kamery.
    private float pitch;

    /// \brief Ustawia kąt początkowy.
    void Start()
    {
        pitch = transform.eulerAngles.x;
        if (pitch > 180f) pitch -= 360f;
    }

    /// \brief Obsługuje ruch kamery.
    void Update()
    {
        // Aktywna klawiatura.
        Keyboard keyboard = Keyboard.current;
        // Aktywna mysz.
        Mouse mouse = Mouse.current;
        // Tryb obracania kamery.
        bool looking = mouse != null && mouse.rightButton.isPressed;
        Cursor.lockState = looking ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !looking;

        if (looking)
        {
            // Przesunięcie myszy.
            Vector2 delta = mouse.delta.ReadValue();
            transform.Rotate(Vector3.up, delta.x * mouseSensitivity, Space.World);
            pitch = Mathf.Clamp(pitch - delta.y * mouseSensitivity, -89f, 89f);
            transform.rotation = Quaternion.Euler(pitch, transform.eulerAngles.y, 0f);
        }

        if (keyboard == null || ObjectSelector.IsEditingText()) return;
        // Ruch wzdłużny.
        float forward = (keyboard[forwardKey].isPressed ? 1f : 0f) - (keyboard[backwardKey].isPressed ? 1f : 0f);
        // Ruch poprzeczny.
        float sideways = (keyboard[rightKey].isPressed ? 1f : 0f) - (keyboard[leftKey].isPressed ? 1f : 0f);
        // Ruch pionowy.
        float vertical = (keyboard[upKey].isPressed ? 1f : 0f) - (keyboard[downKey].isPressed ? 1f : 0f);
        // Kierunek ruchu.
        Vector3 direction = transform.forward * forward + transform.right * sideways + Vector3.up * vertical;
        // Wynikowa prędkość ruchu.
        float speed = moveSpeed * (keyboard[sprintKey].isPressed ? sprintMultiplier : 1f);
        transform.position += direction.normalized * speed * Time.unscaledDeltaTime;
    }

    /// \brief Zwalnia blokadę kursora.
    void OnDisable()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }
}
