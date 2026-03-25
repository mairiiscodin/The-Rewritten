using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Quản lý tất cả các slot trong minigame
/// Cho phép kéo thả từng slot vào để quản lý thủ công
/// </summary>
public class SlotContainerManager : MonoBehaviour
{
    [Header("Slot Management")]
    [Tooltip("Danh sách các slot được quản lý. Có thể kéo thả từng slot vào đây")]
    public List<SlotManager> managedSlots = new List<SlotManager>();
    
    [Tooltip("Tự động tìm tất cả SlotManager trong children khi Start")]
    public bool autoFindSlotsInChildren = true;
    
    [Tooltip("Tự động sắp xếp slot theo thứ tự trong hierarchy")]
    public bool autoSortByHierarchy = true;
    
    [Header("Debug")]
    public bool showDebugLogs = true;

    private void Awake()
    {
        if (autoFindSlotsInChildren)
        {
            FindSlotsInChildren();
        }
    }
    
    private void Start()
    {
        ValidateSlots();
    }
    
    /// <summary>
    /// Tự động tìm tất cả SlotManager trong children
    /// </summary>
    public void FindSlotsInChildren()
    {
        SlotManager[] foundSlots = GetComponentsInChildren<SlotManager>(true);
        
        if (foundSlots.Length > 0)
        {
            managedSlots.Clear();
            managedSlots.AddRange(foundSlots);
        }
        
        if (autoSortByHierarchy)
        {
            SortSlotsByHierarchy();
        }
        
        AssignSlotIndices();
    }
    
    /// <summary>
    /// Thêm một slot vào danh sách quản lý
    /// </summary>
    public void AddSlot(SlotManager slot)
    {
        if (slot != null && !managedSlots.Contains(slot))
        {
            managedSlots.Add(slot);
            slot.SetSlotIndex(managedSlots.Count - 1);
        }
    }
    
    /// <summary>
    /// Xóa một slot khỏi danh sách quản lý
    /// </summary>
    public void RemoveSlot(SlotManager slot)
    {
        if (managedSlots.Contains(slot))
        {
            managedSlots.Remove(slot);
            AssignSlotIndices();
        }
    }
    
    /// <summary>
    /// Xóa tất cả slots
    /// </summary>
    public void ClearSlots()
    {
        managedSlots.Clear();
    }
    
    /// <summary>
    /// Sắp xếp slots theo thứ tự trong hierarchy
    /// </summary>
    public void SortSlotsByHierarchy()
    {
        managedSlots.Sort((a, b) => a.transform.GetSiblingIndex().CompareTo(b.transform.GetSiblingIndex()));
        AssignSlotIndices();
    }
    
    /// <summary>
    /// Gán index cho tất cả slots
    /// </summary>
    public void AssignSlotIndices()
    {
        for (int i = 0; i < managedSlots.Count; i++)
        {
            if (managedSlots[i] != null)
            {
                managedSlots[i].SetSlotIndex(i);
            }
        }
    }
    
    /// <summary>
    /// Kiểm tra và validate danh sách slots
    /// </summary>
    public void ValidateSlots()
    {
        // Xóa các slot null
        managedSlots.RemoveAll(slot => slot == null);
        
        // Gán lại index
        AssignSlotIndices();
    }
    
    /// <summary>
    /// Lấy slot tại index
    /// </summary>
    public SlotManager GetSlot(int index)
    {
        if (index >= 0 && index < managedSlots.Count)
        {
            return managedSlots[index];
        }
        return null;
    }
    
    /// <summary>
    /// Lấy slot trống tiếp theo
    /// </summary>
    public SlotManager GetNextEmptySlot()
    {
        foreach (var slot in managedSlots)
        {
            if (slot != null && !slot.IsFilled)
            {
                return slot;
            }
        }
        return null;
    }
    
    /// <summary>
    /// Lấy index của slot trống tiếp theo
    /// </summary>
    public int GetNextEmptySlotIndex()
    {
        for (int i = 0; i < managedSlots.Count; i++)
        {
            if (managedSlots[i] != null && !managedSlots[i].IsFilled)
            {
                return i;
            }
        }
        return -1;
    }
    
    /// <summary>
    /// Xóa tất cả chữ trong các slot
    /// </summary>
    public void ClearAllSlots()
    {
        foreach (var slot in managedSlots)
        {
            if (slot != null)
            {
                slot.ClearSlot();
            }
        }
    }
    
    /// <summary>
    /// Lấy từ hiện tại được tạo từ các slot
    /// </summary>
    public string GetCurrentWord()
    {
        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        foreach (var slot in managedSlots)
        {
            if (slot != null && slot.IsFilled)
            {
                sb.Append(slot.CurrentLetter);
            }
        }
        return sb.ToString();
    }
    
    /// <summary>
    /// Lấy số lượng slot đã được điền
    /// </summary>
    public int GetFilledSlotCount()
    {
        int count = 0;
        foreach (var slot in managedSlots)
        {
            if (slot != null && slot.IsFilled)
            {
                count++;
            }
        }
        return count;
    }
    
    /// <summary>
    /// Lấy tổng số slot
    /// </summary>
    public int GetTotalSlotCount()
    {
        return managedSlots.Count;
    }
    
    /// <summary>
    /// Kiểm tra tất cả slot đã được điền chưa
    /// </summary>
    public bool AreAllSlotsFilled()
    {
        foreach (var slot in managedSlots)
        {
            if (slot != null && !slot.IsFilled)
            {
                return false;
            }
        }
        return managedSlots.Count > 0;
    }
    
    #region Editor Helpers
    
    /// <summary>
    /// Button để refresh slots trong Editor
    /// </summary>
    [ContextMenu("Refresh Slots")]
    private void RefreshSlotsEditor()
    {
        FindSlotsInChildren();
    }
    
    /// <summary>
    /// Button để clear tất cả slots trong Editor
    /// </summary>
    [ContextMenu("Clear All Slots")]
    private void ClearAllSlotsEditor()
    {
        ClearAllSlots();
    }
    
    #endregion
}
