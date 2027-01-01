using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 掉落表：所有掉落来源（敌人死亡、宝箱开启……）共用的配置资产。
/// 生成时按 rollCountRange 随机抽若干次，每次按 weight 权重抽中一项，再按该项的 countRange 掉若干份。
/// 具体生成逻辑在 LootSpawner 里。
/// </summary>
[CreateAssetMenu(fileName = "NewDropTable", menuName = "Tavern/Drop Table")]
public class DropTable : ScriptableObject
{
    [Serializable]
    public class Entry
    {
        [Tooltip("掉落的预制体（食材、金币等）")]
        public GameObject prefab;
        [Tooltip("抽签权重，0 表示不会掉")]
        [Min(0)] public int weight = 1;
        [Tooltip("抽中这一项时掉落几个（含两端）")]
        public Vector2Int countRange = new Vector2Int(1, 1);
    }

    [Tooltip("可掉落的内容")]
    public List<Entry> entries = new List<Entry>();
    [Tooltip("一共从表里抽几次（含两端）：敌人通常 1~1，宝箱可以填 2~4")]
    public Vector2Int rollCountRange = new Vector2Int(1, 1);

    /// <summary>按权重随机抽一项；没有有效项（prefab 为空或权重为 0）时返回 null。</summary>
    public Entry PickWeighted()
    {
        if (entries == null || entries.Count == 0) return null;

        int totalWeight = 0;
        for (int i = 0; i < entries.Count; i++)
        {
            Entry entry = entries[i];
            if (entry != null && entry.prefab != null && entry.weight > 0)
                totalWeight += entry.weight;
        }
        if (totalWeight <= 0) return null;

        int roll = UnityEngine.Random.Range(0, totalWeight);
        for (int i = 0; i < entries.Count; i++)
        {
            Entry entry = entries[i];
            if (entry == null || entry.prefab == null || entry.weight <= 0) continue;
            roll -= entry.weight;
            if (roll < 0) return entry;
        }
        return null;
    }
}
