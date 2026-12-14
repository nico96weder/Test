using UnityEngine;
using UnityEngine.InputSystem;

public class WuerfelBewegung : MonoBehaviour
{
    [SerializeField] private float geschwindigkeit = 5f;

    void Update()
    {
        var k = Keyboard.current;
        if (k == null) return;

        Vector3 r = Vector3.zero;
        if (k.wKey.isPressed) r.z += 1;
        if (k.sKey.isPressed) r.z -= 1;
        if (k.aKey.isPressed) r.x -= 1;
        if (k.dKey.isPressed) r.x += 1;

        transform.position += r.normalized * geschwindigkeit * Time.deltaTime;
    }
}