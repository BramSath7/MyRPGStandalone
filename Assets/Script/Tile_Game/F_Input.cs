using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

public class Facility_Input : MonoBehaviour
{
    public static Facility_Input instance;

    [Header("Referensi")]
    public Grid grid;
    public Camera targetCamera;

    [Header("Pengaturan Sentuhan")]
    public float maxTapMovement = 15f;
    public float longPressDuration = 0.4f;

    public event Action<Vector3Int> OnCellTapped;
    public event Action<Vector3Int> OnCellLongPressed;
    public event Action<Vector3Int> OnDragCellChanged;
    public event Action<Vector3Int> OnDragEnded;

    private Vector2 touchStart;
    private Vector3Int pressingCell;
    private float pressTimer;
    private bool touchActive;
    private bool isDraggingUI;
    private int activeTouchId = -1;

    private void Awake()
    {
        instance = this;
        if (targetCamera == null) targetCamera = Camera.main;
    }

    private void Update()
    {
        if (isDraggingUI) return;

        if (HandleTouchscreen()) return;

#if UNITY_EDITOR || UNITY_STANDALONE
        HandleMouse();
#endif
    }

    private bool HandleTouchscreen()
    {
        Touchscreen ts = Touchscreen.current;
        if (ts == null) return false;

        int activeCount = 0;
        TouchControl primary = null;
        foreach (TouchControl t in ts.touches)
        {
            if (!t.press.isPressed && t.phase.ReadValue() == TouchPhase.None) continue;
            activeCount++;
            if (primary == null) primary = t;
        }

        if (activeCount == 0 || primary == null) return false;

        if (activeCount > 1)
        {
            ResetTouch();
            return true;
        }

        int touchId = primary.touchId.ReadValue();
        Vector2 pos = primary.position.ReadValue();
        TouchPhase phase = primary.phase.ReadValue();

        if (phase == TouchPhase.Began)
        {
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject(touchId))
            {
                ResetTouch();
                return true;
            }
            activeTouchId = touchId;
            BeginPress(pos);
            return true;
        }

        if (!touchActive || touchId != activeTouchId) return true;

        switch (phase)
        {
            case TouchPhase.Moved:
                MovePress(pos);
                break;

            case TouchPhase.Stationary:
                TickLongPress();
                break;

            case TouchPhase.Ended:
                EndPress(pos);
                break;

            case TouchPhase.Canceled:
                ResetTouch();
                break;
        }

        return true;
    }

    private void HandleMouse()
    {
        Mouse mouse = Mouse.current;
        if (mouse == null) return;

        Vector2 pos = mouse.position.ReadValue();

        if (mouse.leftButton.wasPressedThisFrame)
        {
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            {
                ResetTouch();
                return;
            }
            BeginPress(pos);
        }
        else if (mouse.leftButton.isPressed && touchActive)
        {
            MovePress(pos);
        }
        else if (mouse.leftButton.wasReleasedThisFrame && touchActive)
        {
            EndPress(pos);
        }
    }

    private void BeginPress(Vector2 screenPos)
    {
        touchStart = screenPos;
        pressingCell = ScreenToCell(screenPos);
        pressTimer = 0f;
        touchActive = true;
    }

    private void MovePress(Vector2 screenPos)
    {
        float maxMove = Screen.dpi > 0f ? Mathf.Max(maxTapMovement, Screen.dpi * 0.1f) : maxTapMovement;
        if (Vector2.Distance(touchStart, screenPos) > maxMove)
        {
            ResetTouch();
            return;
        }
        TickLongPress();
    }

    private void EndPress(Vector2 screenPos)
    {
        Vector3Int endCell = ScreenToCell(screenPos);
        ResetTouch();
        OnCellTapped?.Invoke(endCell);
    }

    private void TickLongPress()
    {
        if ((pressTimer += Time.deltaTime) >= longPressDuration)
        {
            Vector3Int cell = pressingCell;
            ResetTouch();
            OnCellLongPressed?.Invoke(cell);
        }
    }

    private void ResetTouch()
    {
        touchActive = false;
        activeTouchId = -1;
        pressTimer = 0f;
    }

    public void BeginUIDrag(Vector2 screenPos)
    {
        isDraggingUI = true;
        ResetTouch();
        OnDragCellChanged?.Invoke(ScreenToCell(screenPos));
    }

    public void UpdateUIDrag(Vector2 screenPos)
    {
        if (!isDraggingUI) return;
        OnDragCellChanged?.Invoke(ScreenToCell(screenPos));
    }

    public void EndUIDrag(Vector2 screenPos)
    {
        if (!isDraggingUI) return;
        isDraggingUI = false;
        OnDragEnded?.Invoke(ScreenToCell(screenPos));
    }

    public Vector3Int ScreenToCell(Vector2 screenPos)
    {
        float depth = -targetCamera.transform.position.z;
        Vector3 world = targetCamera.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, depth));
        world.z = 0f;
        return grid.WorldToCell(world);
    }
}
