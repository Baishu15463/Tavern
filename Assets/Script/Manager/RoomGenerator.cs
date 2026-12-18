using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class RoomGenerator : MonoBehaviour
{
    public enum Direction
    {
        Up,
        Down,
        Left,
        Right
    }

    public Direction direction;

    [Header("房间")]
    public GameObject[] room; // 房间预制体数组
    public int numberOfRooms;

    [Header("位置控制")]
    public Transform generatorPoint;
    public float offsetX;
    public float offsetY;

    public List<GameObject> rooms = new List<GameObject>();
    private HashSet<Vector2Int> occupiedGrid = new HashSet<Vector2Int>();
    private Vector2Int currentGrid = Vector2Int.zero;

    void Start()
    {
        SpawnRoom(currentGrid); // 在初始位置生成第一个房间

        for (int i = 1; i < numberOfRooms; i++)
        {
            Vector2Int nextGrid = currentGrid;
            int tryCount = 0;
            do
            {
                nextGrid = currentGrid + GetRandomDir();
                tryCount++;
            }
            while (occupiedGrid.Contains(nextGrid) && tryCount < 10); // 避免无限循环

            if(occupiedGrid.Contains(nextGrid))
            {
                Debug.LogWarning("无法找到新的位置生成房间，可能已达到最大尝试次数。");
                currentGrid = PickRandomOccupiedGrid(); // 随机选择一个已占用的网格作为新的起点
                continue;
            }

            currentGrid = nextGrid;
            SpawnRoom(currentGrid);

        }
    }

    void Update()
    {
        
    }
    /// <summary>
    /// 在指定的逻辑网格坐标处随机实例化一个房间，并记录到已生成列表和占用网格集合中
    /// </summary>
    /// <param name="gridPos">房间在逻辑网格中的坐标（如 (0,0)、(1,0)）</param>
    void SpawnRoom(Vector2Int gridPos)  
    {
        Vector3 worldPos = new Vector3(generatorPoint.position.x + gridPos.x * offsetX, generatorPoint.position.y + gridPos.y * offsetY, 0f );

        GameObject newRoom = Instantiate(room[Random.Range(0, room.Length)], worldPos, Quaternion.identity);

        rooms.Add(newRoom);
        occupiedGrid.Add(gridPos);
    }

    Vector2Int PickRandomOccupiedGrid()
    {
        int index = Random.Range(0, occupiedGrid.Count);
        int i = 0; 
        foreach (var grid in occupiedGrid)
        {
            if (i == index)
                return grid;
            i++;
        }
        return Vector2Int.zero; // 如果没有找到，返回默认值
    }

    Vector2Int GetRandomDir()
    {
        switch (Random.Range(0, 4))
        {
            case 0: return Vector2Int.up;
            case 1: return Vector2Int.down;
            case 2: return Vector2Int.left;
            default: return Vector2Int.right;
        }
    }


}
