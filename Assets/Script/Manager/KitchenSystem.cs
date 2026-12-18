using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class KitchenSystem : MonoBehaviour
{
    public List<RecipeData> allRecipes; // 所有的菜谱
    public const int MaxSelectionCount = 3; // 最多选3个食物

    public RecipeData MatchRecipe(List<ItemData> selectedItems)
    {
        if (selectedItems == null || selectedItems.Count == 0) return null;

        foreach (RecipeData recipe in allRecipes)
        {
            if (recipe.item == null || recipe.item.Count != selectedItems.Count) continue;

            // 用"每个食材各有几个"来比对，避免 Contains 忽略数量
            Dictionary<ItemData, int> recipeCount = CountItems(recipe.item);
            Dictionary<ItemData, int> selectedCount = CountItems(selectedItems);

            if (SameCounts(recipeCount, selectedCount)) return recipe;
        }
        return null;
    }

    private Dictionary<ItemData, int> CountItems(List<ItemData> items)
    {
        Dictionary<ItemData, int> result = new Dictionary<ItemData, int>();
        foreach (ItemData item in items)
        {
            if (item == null) continue;
            if (result.ContainsKey(item)) result[item]++;
            else result[item] = 1;
        }
        return result;
    }

    private bool SameCounts(Dictionary<ItemData, int> a, Dictionary<ItemData, int> b)
    {
        if (a.Count != b.Count) return false;
        foreach (KeyValuePair<ItemData, int> pair in a)
        {
            if (!b.ContainsKey(pair.Key) || b[pair.Key] != pair.Value) return false;
        }
        return true;
    }
}
