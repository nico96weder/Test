
using UnityEngine;
using UnityEngine.InputSystem;

public class tpcam : MonoBehaviour
{
    [Header("Bewegung")]
    [SerializeField] private float geschwindigkeit = 5f;
    [SerializeField] private float sprint = 10f;

    [Header("Kamera")]
    [SerializeField] private float sensitivitaet = 0.2f;

    [Header("Springen")]
    [SerializeField] private float sprunghoehe = 1.5f;
    [SerializeField] private float schwerkraft = -9.81f;
    [SerializeField] private float bodenhoehe = 1.7f;

    private float yaw;
    private float pitch;
    private float vertikaleGeschwindigkeit;

    void Start()
    {
        yaw = transform.eulerAngles.y;
        pitch = transform.eulerAngles.x;

        if (pitch > 180f)
            pitch -= 360f;
    }

    void Update()
    {
        var k = Keyboard.current;
        var m = Mouse.current;

        if (k == null || m == null) return;

        // Kamera drehen
        if (m.rightButton.isPressed)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;

            Vector2 maus = m.delta.ReadValue();

            yaw += maus.x * sensitivitaet;
            pitch -= maus.y * sensitivitaet;
            pitch = Mathf.Clamp(pitch, -89f, 89f);
        }
        else
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        transform.rotation = Quaternion.Euler(pitch, yaw, 0f);

        // Bewegung
        Quaternion richtung = Quaternion.Euler(0f, yaw, 0f);

        Vector3 bewegung = Vector3.zero;

        if (k.wKey.isPressed) bewegung.z += 1;
        if (k.sKey.isPressed) bewegung.z -= 1;
        if (k.aKey.isPressed) bewegung.x -= 1;
        if (k.dKey.isPressed) bewegung.x += 1;

        float tempo = k.leftShiftKey.isPressed
            ? sprint : geschwindigkeit;

        transform.position += richtung *
            bewegung.normalized * tempo * Time.deltaTime;

        // Bodenkontrolle
        bool amBoden = transform.position.y <= bodenhoehe;

        if (amBoden && vertikaleGeschwindigkeit < 0f)
            vertikaleGeschwindigkeit = 0f;

        // Springen
        if (amBoden && k.spaceKey.wasPressedThisFrame)
        {
            vertikaleGeschwindigkeit =
                Mathf.Sqrt(sprunghoehe * -2f * schwerkraft);
        }

        // Schwerkraft
        vertikaleGeschwindigkeit +=
            schwerkraft * Time.deltaTime;

        Vector3 position = transform.position;

        position.y += vertikaleGeschwindigkeit * Time.deltaTime;
        position.y = Mathf.Max(position.y, bodenhoehe);

        transform.position = position;
    }
}
