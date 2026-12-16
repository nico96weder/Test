
using FishNet.Object;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerMovement : NetworkBehaviour
{
    [SerializeField] private float moveSpeed = 5f;

    void Update()
    {
        if (!IsOwner) return;

        var keyboard = Keyboard.current;
        if (keyboard == null) return;

        Vector3 direction = Vector3.zero;

        if (keyboard.wKey.isPressed) direction.z += 1;
        if (keyboard.sKey.isPressed) direction.z -= 1;
        if (keyboard.aKey.isPressed) direction.x -= 1;
        if (keyboard.dKey.isPressed) direction.x += 1;

        transform.position += direction.normalized
            * moveSpeed * Time.deltaTime;
    }
}
