using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

public class UIController : MonoBehaviour
{
    public static UIController Instance;
    private void Awake() { Instance = this; }

    [Header("厨房")]
    public KitchenSystem kitchen;
    public TMP_Text resultText;

    [Header("数据")]
    public OnItemChangeSO onItemGained;

    [Header("熔炉开面板")]
    public VoidEventSO openKitchenEvent;
    public GameObject kitchenPanel;

    [Header("新UI槽位")]
    public Image[] slotImages;
    public Image resultImage;

    private List<ItemData> selectedItems = new List<ItemData>();

    private void OnEnable()
    {
        if (openKitchenEvent != null) openKitchenEvent.OnEventRaised += OpenKitchen;
    }
    private void OnDisable()
    {
        if (openKitchenEvent != null) openKitchenEvent.OnEventRaised -= OpenKitchen;
    }

    private void OpenKitchen()
    {
        if (kitchenPanel != null) kitchenPanel.SetActive(true);
    }

    public void CloseKitchen()
    {
        if (kitchenPanel != null) kitchenPanel.SetActive(false);
        ClearSelection();
    }

    public void AddItem(ItemData item)
    {
        if (item == null) return;
        if (selectedItems.Count >= KitchenSystem.MaxSelectionCount)
        {
            resultText.text = "最多只能选 3 个食物！";
            return;
        }
        selectedItems.Add(item);
        UpdateSlots();
        resultText.text = "已选 " + selectedItems.Count + "/3";
    }

    public void RemoveLastItem()
    {
        if (selectedItems.Count > 0) { selectedItems.RemoveAt(selectedItems.Count - 1); UpdateSlots(); }
    }

    public void ClearSelection()
    {
        selectedItems.Clear();
        UpdateSlots();
    }

    private void UpdateSlots()
    {
        if (slotImages == null) return;
        for (int i = 0; i < slotImages.Length; i++)
        {
            if (slotImages[i] == null) continue;
            if (i < selectedItems.Count && selectedItems[i] != null && selectedItems[i].image != null)
            {
                slotImages[i].sprite = selectedItems[i].image;
                slotImages[i].color = Color.white;
            }
            else
            {
                slotImages[i].sprite = null;
                slotImages[i].color = new Color(1, 1, 1, 0);
            }
        }
    }

    public void OnCookButtonClick()
    {
        if (selectedItems.Count == 0) { resultText.text = "烹饪失败！请先选择食物"; return; }

        RecipeData matched = kitchen.MatchRecipe(selectedItems);
        if (matched == null)
        {
            resultText.text = "烹饪失败！没有对应的菜谱";
            ClearSelection();
            return;
        }
        if (!GameDataManager.Instance.HasIngredients(matched))
        {
            resultText.text = "烹饪失败！食材不够";
            ClearSelection();
            return;
        }
        GameDataManager.Instance.ConsumeIngredients(matched);
        GameDataManager.Instance.AddMoney(matched.basePrice);
        if (onItemGained != null && matched.resultDish != null)
            onItemGained.RaiseEvent(matched.resultDish);
        else
            Debug.LogError("大喇叭没挂，或菜谱没设成品！");

        if (resultImage != null && matched.resultDish != null && matched.resultDish.image != null)
        {
            resultImage.sprite = matched.resultDish.image;
            resultImage.color = Color.white;
        }
        resultText.text = "烹饪成功！做出：" + matched.recipeName + "\n赚了 " + matched.basePrice + " 金币";
        ClearSelection();
    }
}
