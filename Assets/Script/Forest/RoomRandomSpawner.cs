using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 挂载在特殊房间（如 BackToTownScene）根节点上。
/// 在房间布局确定后，随机摆放回城传送点，并随机生成物品与敌人（敌人暂为预留）。
/// </summary>
public class RoomRandomSpawner : MonoBehaviour
{
    [Header("房间可行走范围")]
    [Tooltip("房间中心点，随机点以它为原点")]
    public Transform center;
    [Tooltip("可行走区域半宽高（世界单位），随机点不会超出该范围")]
    public Vector2 walkableHalfSize = new Vector2(9.5f, 5.5f);
    [Tooltip("墙、门、场景内障碍物所在的碰撞层")]
    public LayerMask obstacleMask;
    [Tooltip("随机点周围需要预留的空白半径，避免贴到边缘碰撞体")]
    public float obstaclePadding = 0.5f;
    [Tooltip("单次取点的最大尝试次数")]
    public int maxTry = 60;

    [Header("传送点")]
    public Transform teleportToTown;
    public bool randomizeTeleport = true;

    [Header("物品刷新")]
    public Vector2Int itemCountRange = new Vector2Int(2, 4);
    public List<GameObject> itemPrefabs = new List<GameObject>();
    [Tooltip("已生成物体之间的最小间距")]
    public float minDistanceBetweenSpawns = 1.5f;

    [Header("敌人刷新")]
    public bool enableEnemies = false;
    public Vector2Int enemyCountRange = new Vector2Int(1, 3);
    public List<GameObject> enemyPrefabs = new List<GameObject>();

    private readonly List<Vector3> occupiedPoints = new List<Vector3>();
    private readonly Collider2D[] overlapResults = new Collider2D[8];
    private ContactFilter2D obstacleFilter;

    /// <summary>
    /// 由 RoomGenerator 在所有房间生成、门与墙状态确定后调用。
    /// </summary>
    /// <param name="isFirstRoom">第一个房间不生成敌人</param>
    public void GenerateContent(bool isFirstRoom)
    {
        if (center == null)
        {
            Debug.LogError($"[{name}] RoomRandomSpawner 缺少 center 引用，跳过随机内容生成。", this);
            return;
        }

        occupiedPoints.Clear();
        obstacleFilter = new ContactFilter2D { useTriggers = false };
        obstacleFilter.SetLayerMask(obstacleMask);
        Physics2D.SyncTransforms();

        if (randomizeTeleport && teleportToTown != null)
        {
            PlaceTeleport();
        }

        SpawnItems();
        SpawnEnemies(isFirstRoom);
    }

    private void PlaceTeleport()
    {
        if (teleportToTown == null)
        {
            Debug.LogWarning($"[{name}] 未绑定 teleportToTown，跳过传送点随机。", this);
            return;
        }

        if (!TryGetRandomPoint(out Vector3 point))
        {
            Debug.LogWarning($"[{name}] 未找到传送点可放置的位置，保持原位。", this);
            return;
        }

        teleportToTown.position = new Vector3(point.x, point.y, teleportToTown.position.z);
    }

    private void SpawnItems()
    {
        if (itemPrefabs == null || itemPrefabs.Count == 0) return;

        int count = Random.Range(itemCountRange.x, itemCountRange.y + 1);
        for (int i = 0; i < count; i++)
        {
            GameObject prefab = itemPrefabs[Random.Range(0, itemPrefabs.Count)];
            if (prefab == null) continue;

            if (!TryGetRandomPoint(out Vector3 point))
            {
                Debug.LogWarning($"[{name}] 物品取点失败，跳过该物品。", this);
                continue;
            }

            SpawnPrefab(prefab, point);
            occupiedPoints.Add(point);
        }
    }

    private void SpawnEnemies(bool isFirstRoom)
    {
        if (!enableEnemies) return;

        if (isFirstRoom)
        {
            Debug.Log($"[{name}] 第一个房间不生成敌人，已跳过。", this);
            return;
        }

        if (enemyPrefabs == null || enemyPrefabs.Count == 0) return;

        int count = Random.Range(enemyCountRange.x, enemyCountRange.y + 1);
        for (int i = 0; i < count; i++)
        {
            GameObject prefab = enemyPrefabs[Random.Range(0, enemyPrefabs.Count)];
            if (prefab == null) continue;

            if (!TryGetRandomPoint(out Vector3 point))
            {
                Debug.LogWarning($"[{name}] 敌人取点失败，跳过该敌人。", this);
                continue;
            }

            SpawnPrefab(prefab, point);
            occupiedPoints.Add(point);
        }
    }

    /// <summary>
    /// 在房间可行走范围内随机取点：不超出范围、不碰到障碍物/边缘碰撞体、不与已生成物体重叠。
    /// </summary>
    private bool TryGetRandomPoint(out Vector3 point)
    {
        Vector3 origin = center.position;

        for (int i = 0; i < maxTry; i++)
        {
            Vector3 candidate = origin + new Vector3(
                Random.Range(-walkableHalfSize.x, walkableHalfSize.x),
                Random.Range(-walkableHalfSize.y, walkableHalfSize.y),
                0f);

            if (Physics2D.OverlapBox(candidate, Vector2.one * (obstaclePadding * 2f), 0f, obstacleFilter, overlapResults) > 0)
            {
                continue;
            }

            bool tooClose = false;
            for (int j = 0; j < occupiedPoints.Count; j++)
            {
                if (Vector2.Distance(candidate, occupiedPoints[j]) < minDistanceBetweenSpawns)
                {
                    tooClose = true;
                    break;
                }
            }
            if (tooClose) continue;

            point = new Vector3(candidate.x, candidate.y, origin.z);
            return true;
        }

        point = origin;
        return false;
    }

    /// <summary>
    /// 生成到房间根节点下（随场景卸载），并抵消房间根节点的缩放，保持预制体原本的世界尺寸。
    /// </summary>
    private GameObject SpawnPrefab(GameObject prefab, Vector3 worldPoint)
    {
        GameObject instance = Instantiate(prefab, worldPoint, Quaternion.identity, transform);

        Vector3 parentScale = transform.lossyScale;
        Vector3 prefabScale = prefab.transform.localScale;
        instance.transform.localScale = new Vector3(
            parentScale.x != 0f ? prefabScale.x / parentScale.x : prefabScale.x,
            parentScale.y != 0f ? prefabScale.y / parentScale.y : prefabScale.y,
            parentScale.z != 0f ? prefabScale.z / parentScale.z : prefabScale.z);

        return instance;
    }
}
