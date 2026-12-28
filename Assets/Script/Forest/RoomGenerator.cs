using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public enum Direction
{
    Up,
    Down,
    Left,
    Right
}

public class RoomGenerator : MonoBehaviour
{


    public Direction direction;
    [Header("事件监听")]
    public RoomHasBeenReadySO roomReadyEvent;
    
    [Header("房间")] public GameObject[] room; // 房间预制体数组
    [Tooltip("特殊房间预制体（如 BackToTownScene），留空则全部随机普通房间")]
    public GameObject specialRoomPrefab;
    [Tooltip("-1 = 最后一个节点；0 = 第一个节点；其他值为指定序号（超出范围时取最后一个）")]
    public int specialRoomIndex = -1;
    public int numberOfRooms;
    public int maxTryCount;

    [Header("位置控制")] public Transform generatorPoint;
    public float offsetX;
    public float offsetY;

    public LayerMask roomLayer;

    public List<GameObject> rooms = new List<GameObject>();

    void Start()
    {
        // 1. 先确定所有房间的位置
        List<Vector3> positions = new List<Vector3>();
        positions.Add(generatorPoint.position);

        for (int i = 1; i < numberOfRooms; i++)
        {
            int tryCount = 0;
            Vector3 candidate = generatorPoint.position;
            do
            {
                candidate = generatorPoint.position + ChangePointPosition();
                tryCount++;
            }
            while (Physics2D.OverlapCircle(candidate, 0.1f, roomLayer) && tryCount < maxTryCount);

            if (tryCount >= maxTryCount)
            {
                Debug.LogWarning("生成失败，跳过该房间");
                continue;
            }

            generatorPoint.position = candidate;
            Physics2D.SyncTransforms();
            positions.Add(candidate);
        }

        // 2. 决定哪一间使用特殊房间（-1 表示最后一间）
        int specialIndex = -1;
        if (specialRoomPrefab != null && positions.Count > 0)
        {
            specialIndex = specialRoomIndex < 0
                ? positions.Count - 1
                : Mathf.Clamp(specialRoomIndex, 0, positions.Count - 1);
        }

        // 3. 实例化全部房间
        for (int i = 0; i < positions.Count; i++)
        {
            rooms.Add(SpawnRoom(positions[i], i == specialIndex));
        }

        Physics2D.SyncTransforms();

        // 4. 所有房间生成完毕后只广播一次，RoomController 会同步完成开关门
        roomReadyEvent.RaiseEvent(offsetX, offsetY);
        Physics2D.SyncTransforms();

        // 5. 让特殊房间生成随机内容（传送点位置、物品、敌人）
        for (int i = 0; i < rooms.Count; i++)
        {
            RoomRandomSpawner spawner = rooms[i].GetComponent<RoomRandomSpawner>();
            if (spawner != null)
            {
                spawner.GenerateContent(i == 0);
            }
        }
    }
    
    GameObject SpawnRoom(Vector3 spawnPoint, bool isSpecial)
    {
        GameObject prefab = isSpecial ? specialRoomPrefab : room[Random.Range(0, room.Length)];
        GameObject newRoom = Instantiate(prefab, spawnPoint, Quaternion.identity); // 在生成点位置实例化房间
        SceneManager.MoveGameObjectToScene(newRoom, gameObject.scene);
        Physics2D.SyncTransforms();
        return newRoom;
    }


    Vector3 ChangePointPosition()
    {
        Vector3 returnVector3;
        {

            direction = (Direction)Random.Range(0, 4); // 随机选择一个方向

            switch (direction)
            {
                case Direction.Up:
                    returnVector3 = new Vector3(0f, offsetY, 0f);
                    break;
                case Direction.Down:
                    returnVector3 = new Vector3(0f, -offsetY, 0f);
                    break;
                case Direction.Left:
                    returnVector3 = new Vector3(-offsetX, 0f, 0f);
                    break;
                case Direction.Right:
                    returnVector3 = new Vector3(offsetX, 0f, 0f);
                    break;
                default:
                    returnVector3 = Vector3.zero;
                    break;
            }
            return returnVector3;
        }
    }
}
