using FishNet.Component.Transforming;
using FishNet.Connection;
using FishNet.Object;
using FishNet.Object.Synchronizing;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerMovement : NetworkBehaviour
{
    private const int MaxHp = 3;
    private static readonly Vector3 EyeOffset = new Vector3(0f, 0.6f, 0f);

    private static readonly Vector3[] SpawnPoints =
    {
        new Vector3(-12f, 1f, -12f),
        new Vector3(12f, 1f, 12f),
        new Vector3(-12f, 1f, 12f),
        new Vector3(12f, 1f, -12f)
    };

    [SerializeField] private float moveSpeed = 5f;
    [SerializeField] private float mouseSensitivity = 0.1f;

    private readonly SyncVar<int> hp = new SyncVar<int>(MaxHp);
    private float yaw;
    private float pitch;

    public override void OnStartClient()
    {
        if (!IsOwner) return;

        MoveToSpawn(SpawnPoints[OwnerId % SpawnPoints.Length]);
        SetCursorLocked(true);
    }

    public override void OnStopClient()
    {
        if (IsOwner) SetCursorLocked(false);
    }

    void Update()
    {
        if (!IsOwner) return;

        var keyboard = Keyboard.current;
        var mouse = Mouse.current;
        if (keyboard == null || mouse == null) return;

        // Escape frees the cursor for the HUD, right click captures it again
        if (keyboard.escapeKey.wasPressedThisFrame) SetCursorLocked(false);
        else if (mouse.rightButton.wasPressedThisFrame) SetCursorLocked(true);

        bool locked = Cursor.lockState == CursorLockMode.Locked;

        if (locked)
        {
            Vector2 look = mouse.delta.ReadValue() * mouseSensitivity;
            yaw += look.x;
            pitch = Mathf.Clamp(pitch - look.y, -89f, 89f);
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        }

        Vector3 direction = Vector3.zero;

        if (keyboard.wKey.isPressed) direction.z += 1;
        if (keyboard.sKey.isPressed) direction.z -= 1;
        if (keyboard.aKey.isPressed) direction.x -= 1;
        if (keyboard.dKey.isPressed) direction.x += 1;

        Vector3 move = transform.rotation * direction.normalized
            * moveSpeed * Time.deltaTime;

        // Separate axes so the player slides along cover
        TryMove(new Vector3(move.x, 0f, 0f));
        TryMove(new Vector3(0f, 0f, move.z));

        if (locked && mouse.leftButton.wasPressedThisFrame)
            ShootServerRpc(transform.position + EyeOffset,
                Quaternion.Euler(pitch, yaw, 0f) * Vector3.forward);
    }

    void LateUpdate()
    {
        // Every client uses its own scene camera as first-person view
        if (IsOwner && Camera.main != null)
            Camera.main.transform.SetPositionAndRotation(
                transform.position + EyeOffset, Quaternion.Euler(pitch, yaw, 0f));
    }

    void OnGUI()
    {
        if (!IsOwner) return;

        float x = Screen.width * 0.5f;
        float y = Screen.height * 0.5f;
        GUI.DrawTexture(new Rect(x - 8f, y - 1f, 16f, 2f), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(x - 1f, y - 8f, 2f, 16f), Texture2D.whiteTexture);
        GUI.Label(new Rect(20f, Screen.height - 40f, 100f, 25f), $"HP: {hp.Value}");
    }

    private void TryMove(Vector3 move)
    {
        if (move == Vector3.zero) return;

        // Own collider overlaps the start of the cast and is therefore ignored
        Vector3 offset = Vector3.up * 0.5f;
        if (!Physics.CapsuleCast(transform.position + offset, transform.position - offset,
                0.4f, move.normalized, move.magnitude + 0.1f))
            transform.position += move;
    }

    [ServerRpc]
    private void ShootServerRpc(Vector3 origin, Vector3 direction)
    {
        // Disable the shooter's collider so players can't hit themselves
        var ownCollider = GetComponent<Collider>();
        ownCollider.enabled = false;
        bool hasHit = Physics.Raycast(origin, direction, out RaycastHit hit, 100f);
        ownCollider.enabled = true;

        if (hasHit && hit.collider.TryGetComponent(out PlayerMovement target))
            target.TakeHit();
    }

    [Server]
    private void TakeHit()
    {
        hp.Value--;
        if (hp.Value > 0) return;

        hp.Value = MaxHp;
        RespawnTargetRpc(Owner, SpawnPoints[Random.Range(0, SpawnPoints.Length)]);
    }

    // Movement is client authoritative, so the owner moves itself
    [TargetRpc]
    private void RespawnTargetRpc(NetworkConnection conn, Vector3 position)
    {
        MoveToSpawn(position);
    }

    private void MoveToSpawn(Vector3 position)
    {
        transform.position = position;
        yaw = Quaternion.LookRotation(new Vector3(-position.x, 0f, -position.z)).eulerAngles.y;
        pitch = 0f;
        transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        GetComponent<NetworkTransform>().Teleport();
    }

    private static void SetCursorLocked(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }
}
