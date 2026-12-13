using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

public class Facility_Input : MonoBehaviour
{
    [Header("Referensi")]
    public Grid grid;

    [Header("Pengaturan Sentuhan")]
    public float maxTapMovement = 15f;
    public float longPressDuration = 0.4f;

    private Vector2 touchStart;
    private Vector3Int pressingCell;
    private Vector3Int lastDragCell;
    private float pressTimer;
    private bool touchActive;
    private bool isDraggingUI;
    private bool hasLastDragCell;
    private int activeTouchId = -1;

    private void OnEnable()
    {
        Facility_Notify.OnTemplateDragBegin += HandleUIDragBegin;
        Facility_Notify.OnTemplateDragMove += HandleUIDragMove;
        Facility_Notify.OnTemplateDragEnd += HandleUIDragEnd;
    }

    private void OnDisable()
    {
        Facility_Notify.OnTemplateDragBegin -= HandleUIDragBegin;
        Facility_Notify.OnTemplateDragMove -= HandleUIDragMove;
        Facility_Notify.OnTemplateDragEnd -= HandleUIDragEnd;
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
        if (!TryGetCell(screenPos, out pressingCell)) return;
        touchStart = screenPos;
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
        bool valid = TryGetCell(screenPos, out Vector3Int endCell);
        ResetTouch();
        if (valid)
            Facility_Notify.CellTapped(endCell);
    }

    private void TickLongPress() {
        if ((pressTimer += Time.deltaTime) >= longPressDuration) {
            Vector3Int cell = pressingCell;
            ResetTouch();
            Facility_Notify.CellLongPressed(cell);
        }
    }

    private void HandleUIDragBegin(FacilityTemplate template, Vector2 screenPos)
    {
        isDraggingUI = true;
        ResetTouch();
        if (!TryGetCell(screenPos, out Vector3Int cell)) return;
        lastDragCell = cell;
        hasLastDragCell = true;
        Facility_Notify.DragCellChanged(cell);
    }

    private void HandleUIDragMove(Vector2 screenPos)
    {
        if (!isDraggingUI || !TryGetCell(screenPos, out Vector3Int cell)) return;
        if (hasLastDragCell && cell == lastDragCell) return;
        lastDragCell = cell;
        hasLastDragCell = true;
        Facility_Notify.DragCellChanged(cell);
    }

    private void HandleUIDragEnd(Vector2 screenPos)
    {
        if (!isDraggingUI) return;
        isDraggingUI = false;
        hasLastDragCell = false;
        if (TryGetCell(screenPos, out Vector3Int cell))
            Facility_Notify.DragEnded(cell);
    }

    private bool TryGetCell(Vector2 screenPos, out Vector3Int cell)
    {
        if (grid == null)
        {
            cell = Vector3Int.zero;
            return false;
        }
        cell = grid.ScreenToCell(screenPos);
        return true;
    }

    private void ResetTouch()
    {
        touchActive = false;
        activeTouchId = -1;
        pressTimer = 0f;
    }
}
