using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Spawn(生成表, Component source（一般直接this）, 生成半径)
/// </summary>
public static class LootSpawner
{
    /// <summary>
    /// 按掉落表在来源（敌人 / 宝箱）所在位置附近生成掉落物。
    /// 掉落物会挂到来源的父节点（例如房间根节点）下，随房间 / 场景一起卸载；
    /// 来源没有父节点时移入来源所在场景，避免 additive 场景卸载后掉落物残留在常驻场景里。
    /// </summary>
    public static void Spawn(DropTable table, Component source, float scatterRadius = 0.6f)
    {
        if (source == null) return;
        SpawnInternal(table, source.transform.position, source.transform.parent, source.gameObject.scene, scatterRadius);
    }

    /// <summary>按掉落表在 worldPosition 附近生成掉落物；sceneParent 可为 null（留空时放进当前 active scene）。</summary>
    public static void Spawn(DropTable table, Vector3 worldPosition, Transform sceneParent, float scatterRadius = 0.6f)
    {
        Scene fallbackScene = sceneParent != null ? sceneParent.gameObject.scene : SceneManager.GetActiveScene();
        SpawnInternal(table, worldPosition, sceneParent, fallbackScene, scatterRadius);
    }

    private static void SpawnInternal(DropTable table, Vector3 worldPosition, Transform sceneParent, Scene fallbackScene, float scatterRadius)
    {
        if (table == null) return;

        int rolls = Random.Range(table.rollCountRange.x, table.rollCountRange.y + 1);
        for (int i = 0; i < rolls; i++)
        {
            DropTable.Entry entry = table.PickWeighted();
            if (entry == null) continue;

            int count = Random.Range(entry.countRange.x, entry.countRange.y + 1);
            for (int c = 0; c < count; c++)
            {
                Vector2 offset = scatterRadius > 0f
                    ? Random.insideUnitCircle * scatterRadius
                    : Vector2.zero;
                SpawnOne(entry.prefab, worldPosition + (Vector3)offset, sceneParent, fallbackScene);
            }
        }
    }

    /// <summary>生成单个掉落物：先独立生成保持原世界尺寸，再挂到 sceneParent 下或移入 fallbackScene。</summary>
    public static GameObject SpawnOne(GameObject prefab, Vector3 worldPosition, Transform sceneParent, Scene fallbackScene = default)
    {
        if (prefab == null) return null;

        GameObject drop = Object.Instantiate(prefab, worldPosition, Quaternion.identity);

        if (sceneParent != null)
            drop.transform.SetParent(sceneParent, true);      // true：保持世界位置和缩放
        else if (fallbackScene.IsValid())
            SceneManager.MoveGameObjectToScene(drop, fallbackScene);

        return drop;
    }
}
