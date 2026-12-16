using FishNet.Component.Spawning;
using FishNet.Component.Transforming;
using FishNet.Connection;
using FishNet.Object;
using FishNet.Object.Synchronizing;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class PlayerMovement : NetworkBehaviour
{
    private const int MaxHp = 3;
    private const int IgnoreRaycastLayer = 2;
    private const float ShotRange = 100f;
    private const float RespawnProtection = 1f;
    private const float HitMarkerDuration = 0.2f;
    private const float FallLimit = -10f;
    private static readonly Vector3 EyeOffset = new Vector3(0f, 0.6f, 0f);

    // Used when the scene's PlayerSpawner has no spawn points
    private static readonly Vector3[] DefaultSpawnPoints =
    {
        new Vector3(-12f, 1.1f, -12f),
        new Vector3(12f, 1.1f, 12f),
        new Vector3(-12f, 1.1f, 12f),
        new Vector3(12f, 1.1f, -12f)
    };

    [SerializeField] private float moveSpeed = 5f;
    [SerializeField] private float sprintSpeed = 8f;
    [SerializeField] private float jumpHeight = 1.3f;
    [SerializeField] private float gravity = -20f;
    [SerializeField] private float mouseSensitivity = 0.1f;

    private readonly SyncVar<int> hp = new SyncVar<int>(MaxHp);
    private CharacterController controller;
    private float yaw;
    private float pitch;
    private float verticalSpeed;
    private float hitMarkerEndTime;
    private float protectedUntil;

    // Without a lobby window the captured cursor alone decides
    private static bool HasInput => Cursor.lockState == CursorLockMode.Locked
        && (LobbyWindow.Instance == null || !LobbyWindow.Instance.IsOpen);

    void Awake()
    {
        controller = GetComponent<CharacterController>();
    }

    public override void OnStartClient()
    {
        if (!IsOwner) return;

        MoveToSpawn(GetSpawnPoint(OwnerId));
        if (LobbyWindow.Instance == null) SetCursorLocked(true);
    }

    public override void OnStopClient()
    {
        if (!IsOwner) return;

        if (LobbyWindow.Instance == null) SetCursorLocked(false);
        else LobbyWindow.Instance.SetOpen(true);
    }

    void Update()
    {
        if (!IsOwner) return;

        var keyboard = Keyboard.current;
        var mouse = Mouse.current;
        if (keyboard == null || mouse == null) return;

        if (LobbyWindow.Instance == null)
        {
            // Escape frees the cursor for the HUD, right click captures it again
            if (keyboard.escapeKey.wasPressedThisFrame) SetCursorLocked(false);
            else if (mouse.rightButton.wasPressedThisFrame) SetCursorLocked(true);
        }

        bool hasInput = HasInput;
        if (hasInput) Look(mouse);
        Move(keyboard, hasInput);

        if (hasInput && mouse.leftButton.wasPressedThisFrame)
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

        GUI.Label(new Rect(20f, Screen.height - 40f, 100f, 25f), $"HP: {hp.Value}");
        if (!HasInput) return;

        DrawCross(8f, Color.white);

        if (Time.time < hitMarkerEndTime)
        {
            GUIUtility.RotateAroundPivot(45f, new Vector2(Screen.width, Screen.height) * 0.5f);
            DrawCross(14f, Color.red);
        }
    }

    private static void DrawCross(float size, Color color)
    {
        float x = Screen.width * 0.5f;
        float y = Screen.height * 0.5f;
        GUI.color = color;
        GUI.DrawTexture(new Rect(x - size, y - 1f, size * 2f, 2f), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(x - 1f, y - size, 2f, size * 2f), Texture2D.whiteTexture);
        GUI.color = Color.white;
    }

    private void Look(Mouse mouse)
    {
        Vector2 look = mouse.delta.ReadValue() * mouseSensitivity;
        yaw += look.x;
        pitch = Mathf.Clamp(pitch - look.y, -89f, 89f);
        transform.rotation = Quaternion.Euler(0f, yaw, 0f);
    }

    // Gravity keeps working while the lobby is open, only the keys are ignored
    private void Move(Keyboard keyboard, bool hasInput)
    {
        Vector3 direction = Vector3.zero;
        float speed = moveSpeed;

        if (controller.isGrounded && verticalSpeed < 0f) verticalSpeed = -2f;

        if (hasInput)
        {
            if (keyboard.wKey.isPressed) direction.z += 1;
            if (keyboard.sKey.isPressed) direction.z -= 1;
            if (keyboard.aKey.isPressed) direction.x -= 1;
            if (keyboard.dKey.isPressed) direction.x += 1;
            if (keyboard.leftShiftKey.isPressed) speed = sprintSpeed;

            if (controller.isGrounded && keyboard.spaceKey.wasPressedThisFrame)
                verticalSpeed = Mathf.Sqrt(jumpHeight * -2f * gravity);
        }

        verticalSpeed += gravity * Time.deltaTime;

        Vector3 velocity = transform.rotation * direction.normalized * speed;
        velocity.y = verticalSpeed;
        CollisionFlags collisions = controller.Move(velocity * Time.deltaTime);

        if ((collisions & CollisionFlags.Above) != 0 && verticalSpeed > 0f) verticalSpeed = 0f;
        if (transform.position.y < FallLimit) MoveToSpawn(GetSpawnPoint(OwnerId));
    }

    [ServerRpc]
    private void ShootServerRpc(Vector3 origin, Vector3 direction)
    {
        // Players move by transform, so the colliders are brought up to date first
        Physics.SyncTransforms();

        // The shooter leaves the raycast layers so players can't hit themselves
        int ownLayer = gameObject.layer;
        gameObject.layer = IgnoreRaycastLayer;
        bool hasHit = Physics.Raycast(origin, direction, out RaycastHit hit, ShotRange);
        gameObject.layer = ownLayer;

        Vector3 end = hasHit ? hit.point : origin + direction.normalized * ShotRange;
        bool hitPlayer = hasHit && hit.collider.TryGetComponent(out PlayerMovement target)
            && target.TakeHit();

        ShowShotObserversRpc(origin, end, hitPlayer);
    }

    [ObserversRpc]
    private void ShowShotObserversRpc(Vector3 origin, Vector3 end, bool hitPlayer)
    {
        if (IsOwner && hitPlayer) hitMarkerEndTime = Time.time + HitMarkerDuration;

        // Starts beside the eye, where the shooter can see the tracer too
        Vector3 start = origin + Quaternion.LookRotation(end - origin) * new Vector3(0.25f, -0.2f, 0.5f);
        Color tracerColor = Color.HSVToRGB(Mathf.Repeat(OwnerId * 0.3f, 1f), 1f, 1f);
        ShotEffect.Show(start, end, tracerColor, hitPlayer ? Color.red : Color.yellow);
    }

    // Returns whether the hit counted
    [Server]
    private bool TakeHit()
    {
        if (Time.time < protectedUntil) return false;

        hp.Value--;
        if (hp.Value > 0) return true;

        hp.Value = MaxHp;
        protectedUntil = Time.time + RespawnProtection;
        RespawnTargetRpc(Owner, GetSpawnPoint(Random.Range(0, 1000)));
        return true;
    }

    // Movement is client authoritative, so the owner moves itself
    [TargetRpc]
    private void RespawnTargetRpc(NetworkConnection conn, Vector3 position)
    {
        MoveToSpawn(position);
    }

    private Vector3 GetSpawnPoint(int index)
    {
        var spawner = NetworkManager.GetComponent<PlayerSpawner>();
        if (spawner == null || spawner.Spawns.Length == 0)
            return DefaultSpawnPoints[index % DefaultSpawnPoints.Length];

        return spawner.Spawns[index % spawner.Spawns.Length].position;
    }

    private void MoveToSpawn(Vector3 position)
    {
        // An enabled CharacterController would undo the position change
        controller.enabled = false;
        transform.position = position;
        yaw = Quaternion.LookRotation(new Vector3(-position.x, 0f, -position.z)).eulerAngles.y;
        pitch = 0f;
        verticalSpeed = 0f;
        transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        controller.enabled = true;
        GetComponent<NetworkTransform>().Teleport();
    }

    private static void SetCursorLocked(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }
}
