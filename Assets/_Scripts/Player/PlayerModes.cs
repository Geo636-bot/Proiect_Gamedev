using System;
using UnityEngine;
using UnityEngine.InputSystem;

public enum PlayerMode
{
    None,
    Craft,
    Build,
    Bag
}

// which panel the player has open
public class PlayerModes : MonoBehaviour
{
    public PlayerMode Current { get; private set; }
    // number keys choose from the row
    public bool UsesNumbers => Current == PlayerMode.Craft || Current == PlayerMode.Build;
    // also true the frame it closes
    public bool UsesMouse => Current == PlayerMode.Build || Time.frameCount == buildClosedFrame;

    public event Action<PlayerMode> Changed;
    public event Action<int> NumberPressed; // starts from 0

    private PlayerControls controls;
    private int buildClosedFrame = -1;

    void Awake()
    {
        controls = new PlayerControls();
        controls.Player.QuickBar.performed += OnNumber;
    }

    void OnEnable()
    {
        controls.Player.Enable();
    }

    void OnDisable()
    {
        controls.Player.Disable();
        Close();
    }

    void OnDestroy()
    {
        controls.Player.QuickBar.performed -= OnNumber;
        controls.Dispose();
    }

    void Update()
    {
        if (Time.timeScale <= 0f)
        {
            return;
        }

        if (controls.Player.Craft.WasPressedThisFrame())
        {
            Toggle(PlayerMode.Craft);
        }
        if (controls.Player.Build.WasPressedThisFrame())
        {
            Toggle(PlayerMode.Build);
        }
        if (controls.Player.Inventory.WasPressedThisFrame())
        {
            Toggle(PlayerMode.Bag);
        }
    }

    // the same key closes it
    public void Toggle(PlayerMode mode)
    {
        Set(Current == mode ? PlayerMode.None : mode);
    }

    public void Close()
    {
        Set(PlayerMode.None);
    }

    private void Set(PlayerMode mode)
    {
        if (Current == mode)
        {
            return;
        }
        if (Current == PlayerMode.Build)
        {
            buildClosedFrame = Time.frameCount;
        }
        Current = mode;
        Changed?.Invoke(Current);
    }

    // bindings follow the number order
    private void OnNumber(InputAction.CallbackContext context)
    {
        if (UsesNumbers && Time.timeScale > 0f)
        {
            NumberPressed?.Invoke(context.action.GetBindingIndexForControl(context.control));
        }
    }
}
