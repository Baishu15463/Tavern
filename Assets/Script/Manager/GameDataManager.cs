using System;
using UnityEngine;
using System.Collections.Generic;

public class GameDataManager : MonoBehaviour
{
    public static GameDataManager Instance;
    public int money = 0;

    //字典的 Key(物品ID）
    public Dictionary<int, int> inventory = new Dictionary<int, int>();

    [Header("事件通道")]
    public OnItemChangeSO onItemGained;
    public OnInventoryChangeSO onInventoryChanged;

    /// <summary>金币变化时广播：(当前金币)。所有 AddMoney / RemoveMoney / SetMoney 都会触发，UI 订阅它刷新显示。</summary>
    public event Action<int> OnMoneyChanged;
    public int Money => money;
    

    private void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this; DontDestroyOnLoad(gameObject);
    }

    private void OnEnable()
    {
        if (onItemGained != null) onItemGained.OnEventRaised += HandleItemGained;
    }

    private void OnDisable()
    {
        if (onItemGained != null) onItemGained.OnEventRaised -= HandleItemGained;
    }

    private void HandleItemGained(ItemData item)
    {
        Debug.Log("收到物品: " + (item != null ? item.itemName : "null") + " 我的id=" + GetInstanceID() + " frame=" + Time.frameCount);

        if (item == null)
        {
            Debug.LogError("大喇叭响了，但传过来的物品是空的！检查菜谱的 Result Dish 有没有拖！");
            return;
        }

 

        AddItem(item, 1);

        if (onInventoryChanged != null) onInventoryChanged.RaiseEvent();
    }

    public bool HasIngredients(RecipeData recipe)
    {
        if (recipe == null || recipe.item == null) return false;
        Dictionary<int, int> need = CountByID(recipe.item);
        foreach (KeyValuePair<int, int> pair in need)
        {
            if (!inventory.ContainsKey(pair.Key) || inventory[pair.Key] < pair.Value) return false;
        }
        return true;
    }

    public void ConsumeIngredients(RecipeData recipe)
    {
        if (recipe == null || recipe.item == null) return;
        Dictionary<int, int> need = CountByID(recipe.item);
        foreach (KeyValuePair<int, int> pair in need)
        {
            if (inventory.ContainsKey(pair.Key))
            {
                inventory[pair.Key] -= pair.Value;
                if (inventory[pair.Key] < 0) inventory[pair.Key] = 0;
            }
        }
        if (onInventoryChanged != null) onInventoryChanged.RaiseEvent();
    }

    private Dictionary<int, int> CountByID(List<ItemData> items)
    {
        Dictionary<int, int> result = new Dictionary<int, int>();
        foreach (ItemData item in items)
        {
            if (item == null) continue;
            if (result.ContainsKey(item.itemID)) result[item.itemID]++;
            else result[item.itemID] = 1;
        }
        return result;
    }

    public void AddItem(ItemData itemData, int amount)
    {
        if (itemData == null) return;
        // itemID 加
        if (inventory.ContainsKey(itemData.itemID)) inventory[itemData.itemID] += amount;
        else inventory[itemData.itemID] = amount;
    }

    public int GetItemCount(ItemData item)
    {
        if (item == null) return 0;
        //  itemID 查
        return inventory.ContainsKey(item.itemID) ? inventory[item.itemID] : 0;
    }

    /// <summary>获得金币：amount <= 0 时忽略；成功后广播 OnMoneyChanged。</summary>
    public void AddMoney(int amount)
    {
        if (amount <= 0) return;
        money += amount;
        OnMoneyChanged?.Invoke(money);
    }

    /// <summary>花费金币：余额不足返回 false 且不改变、不广播；成功扣钱并广播 OnMoneyChanged。</summary>
    public bool RemoveMoney(int amount)
    {
        if (amount <= 0) return true;
        if (money < amount) return false;
        money -= amount;
        OnMoneyChanged?.Invoke(money);
        return true;
    }

    /// <summary>直接设置金币数（读档 / 重置用），不低于 0；值有变化才广播。</summary>
    public void SetMoney(int value)
    {
        value = Mathf.Max(0, value);
        if (value == money) return;
        money = value;
        OnMoneyChanged?.Invoke(money);
    }
}