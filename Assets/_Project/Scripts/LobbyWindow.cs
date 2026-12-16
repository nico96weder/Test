using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Collapses the lobby canvas and owns the mouse cursor: free while the lobby is open, captured while it is closed.
/// Only rendering and clicks are switched off, so the lobby itself keeps running while the window is closed.
/// </summary>
public class LobbyWindow : MonoBehaviour
{
    public static LobbyWindow Instance { get; private set; }

    [SerializeField] private Canvas canvas;
    [SerializeField] private GraphicRaycaster raycaster;
    [SerializeField] private Button minimizeButton;

    public bool IsOpen { get; private set; }

    void Awake()
    {
        Instance = this;
        minimizeButton.onClick.AddListener(() => SetOpen(false));
    }

    void Start()
    {
        SetOpen(true);
    }

    void OnDestroy()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    void Update()
    {
        if (Keyboard.current != null && Keyboard.current.tabKey.wasPressedThisFrame)
            SetOpen(!IsOpen);

        // The editor and alt-tab release the cursor, so a click captures it again
        bool clicked = Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
        if (!IsOpen && clicked && Cursor.lockState != CursorLockMode.Locked)
            ApplyCursor();
    }

    void OnGUI()
    {
        GUI.Label(new Rect(Screen.width - 130f, 10f, 120f, 25f),
            IsOpen ? "TAB: Play" : "TAB: Lobby");
    }

    public void SetOpen(bool open)
    {
        IsOpen = open;
        canvas.enabled = open;
        raycaster.enabled = open;

        // A focused text field would otherwise keep receiving keys
        if (!open && EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);

        ApplyCursor();
    }

    private void ApplyCursor()
    {
        Cursor.lockState = IsOpen ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = IsOpen;
    }
}
