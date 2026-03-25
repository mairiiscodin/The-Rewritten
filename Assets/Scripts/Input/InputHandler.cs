using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// InputHandler - Xử lý input từ ngườii chơi, tách biệt khỏi GameManager
/// </summary>
public class InputHandler : MonoBehaviour
{
    public static InputHandler Instance { get; private set; }
    
    [Header("Input Settings")]
    [Tooltip("Thời gian chờ giữa các lần di chuyển liên tiếp - NÊN LỚN HƠN moveDuration một chút (vd: moveDuration=0.2 thì đặt 0.22) để animation chạy hết trước khi nhận input mới")]
    public float moveCooldown = 0.22f;
    
    [Tooltip("Bật/Tắt input")]
    public bool inputEnabled = true;
    
    // Events
    public System.Action<Vector2Int> OnMoveInput;
    public System.Action OnRestartInput;
    public System.Action OnSnapToGridInput;
    public System.Action OnUndoInput;
    
    private float _lastMoveTime;
    private Vector2Int _lastMoveDirection;
    
    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }
    
    void Update()
    {
        if (!inputEnabled) return;
        
        var keyboard = Keyboard.current;
        if (keyboard == null) return;
        
        HandleMovementInput(keyboard);
        HandleFunctionInput(keyboard);
    }
    
    private void HandleMovementInput(Keyboard keyboard)
    {
        Vector2Int? direction = null;
        
        // Kiểm tra các phím di chuyển - Sử dụng isPressed để hỗ trợ giữ phím
        if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed)
            direction = Vector2Int.up;
        else if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed)
            direction = Vector2Int.down;
        else if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed)
            direction = Vector2Int.left;
        else if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed)
            direction = Vector2Int.right;
        
        // Chỉ di chuyển nếu:
        // 1. Có hướng được nhấn
        // 2. Đủ thời gian cooldown
        if (direction.HasValue && CanMove())
        {
            _lastMoveDirection = direction.Value;
            _lastMoveTime = Time.time;
            OnMoveInput?.Invoke(direction.Value);
        }
    }
    
    private void HandleFunctionInput(Keyboard keyboard)
    {
        // Undo - Ctrl+Z hoặc chỉ Z (giống Baba Is You)
        bool ctrlPressed = keyboard.leftCtrlKey.isPressed || keyboard.rightCtrlKey.isPressed;
        if ((ctrlPressed && keyboard.zKey.wasPressedThisFrame) || keyboard.zKey.wasPressedThisFrame)
        {
            OnUndoInput?.Invoke();
        }
        
        // Restart
        if (keyboard.rKey.wasPressedThisFrame)
        {
            OnRestartInput?.Invoke();
        }
        
        // Debug: Snap all to grid
        if (keyboard.gKey.wasPressedThisFrame)
        {
            OnSnapToGridInput?.Invoke();
        }
    }
    
    private bool CanMove()
    {
        return Time.time - _lastMoveTime >= moveCooldown;
    }
    
    /// <summary>
    /// Vô hiệu hóa input tạm thờii
    /// </summary>
    public void DisableInput()
    {
        inputEnabled = false;
    }
    
    /// <summary>
    /// Kích hoạt lại input
    /// </summary>
    public void EnableInput()
    {
        inputEnabled = true;
    }
}
