using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class InventoryManager : MonoBehaviour
{
    public static InventoryManager Instance;

    [Header("背包")]
    public GameObject slotGrid;
    public Slot slotPrefab;
    public Text itemInformation;
    public List<ItemData> allItemsDatabase;

    [Header("厨房底部格子")]
    public Transform kitchenGrid;        // ButtonContainer
    public GameObject kitchenSlotPrefab; // Btn_Tomato
    public int pageSize = 8;
    public TMP_Text pageText;         

    [Header("事件通道")]
    public OnInventoryChangeSO onInventoryChanged;

    private int kitchenPage = 0;
    private List<ItemData> bagItems = new List<ItemData>();
    

    private void Awake() { Instance = this; }

    private void OnEnable()
    {
        if (onInventoryChanged != null) onInventoryChanged.OnEventRaised += RefreshAll;
        RefreshAll();
    }
    private void OnDisable()
    {
        if (onInventoryChanged != null) onInventoryChanged.OnEventRaised -= RefreshAll;
    }

    // 一次刷新同时喂两个容器
    public void RefreshAll()
    {
        RebuildList();
        if (slotGrid != null && slotPrefab != null)
        {
            ClearGrid(slotGrid.transform);
            foreach (ItemData data in bagItems)
                FillOne(slotPrefab.gameObject, slotGrid.transform, data, Count(data));
        }
        FillKitchenGrid();
    }

    // 唯一的数据查询：inventory 字典 → ItemData 列表
    private void RebuildList()
    {
        bagItems.Clear();
        if (GameDataManager.Instance == null || allItemsDatabase == null) return;
        foreach (var kv in GameDataManager.Instance.inventory)
        {
            if (kv.Value <= 0) continue;
            ItemData data = allItemsDatabase.Find(x => x.itemID == kv.Key);
            if (data != null) bagItems.Add(data);
        }
        bagItems.Sort((a, b) => a.itemID.CompareTo(b.itemID)); // 翻页顺序稳定
    }

    private int Count(ItemData data)
    {
        return GameDataManager.Instance != null ? GameDataManager.Instance.GetItemCount(data) : 0;
    }

    private void FillKitchenGrid()
    {
        if (kitchenGrid == null || kitchenSlotPrefab == null) return;
        ClearGrid(kitchenGrid);
        int maxPage = Mathf.Max(0, Mathf.CeilToInt(bagItems.Count / (float)pageSize) - 1);
        if (kitchenPage > maxPage) kitchenPage = maxPage;

        int start = kitchenPage * pageSize;
        int end = Mathf.Min(start + pageSize, bagItems.Count);
        for (int i = start; i < end; i++)
        {
            ItemData data = bagItems[i];
            FillOne(kitchenSlotPrefab, kitchenGrid, data, Count(data));
        }
        if (pageText != null) pageText.text = (kitchenPage + 1) + " / " + (maxPage + 1);
    }

    // 通用填充：兼容原背包格子(Slot)和厨房按钮(Button)
    private void FillOne(GameObject prefab, Transform parent, ItemData data, int count)
    {
        GameObject go = Instantiate(prefab, parent);
        Slot slot = go.GetComponent<Slot>();
        if (slot != null)
        {
            slot.slotItem = data;
            if (slot.slotImage != null && data.image != null) slot.slotImage.sprite = data.image;
            if (slot.slotIndex != null) slot.slotIndex.text = count.ToString();
            return;
        }
        Image img = go.GetComponent<Image>();
        if (img != null && data.image != null) img.sprite = data.image;
        TMP_Text txt = go.GetComponentInChildren<TMP_Text>();
        if (txt != null) txt.text = " x" + count;
        Button btn = go.GetComponent<Button>();
        if (btn != null)
        {
            ItemData captured = data;
            btn.onClick.AddListener(() =>
            {
                if (UIController.Instance != null) UIController.Instance.AddItem(captured);
            });
        }
    }

    private void ClearGrid(Transform grid)
    {
        foreach (Transform child in grid) Destroy(child.gameObject);
    }

    public void NextPage()
    {
        int maxPage = Mathf.Max(0, Mathf.CeilToInt(bagItems.Count / (float)pageSize) - 1);
        if (kitchenPage < maxPage) { kitchenPage++; FillKitchenGrid(); }
    }
    public void PrevPage()
    {
        if (kitchenPage > 0) { kitchenPage--; FillKitchenGrid(); }
    }
}
