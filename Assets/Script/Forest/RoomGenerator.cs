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

    [Header("房间")]
    public GameObject[] room; // 房间预制体数组
    [Tooltip("特殊房间预制体（如 BackToTownScene），留空则全部随机普通房间")]
    public GameObject specialRoomPrefab;
    [Tooltip("-1 = 最后一个节点；0 = 第一个节点；其他值为指定序号（超出范围时取最后一个）")]
    public int specialRoomIndex = -1;
    public int numberOfRooms;
    public int maxTryCount;

    [Header("位置控制")]
    public Transform generatorPoint;
    public float offsetX;
    public float offsetY;

    public LayerMask roomLayer;

    [Header("重叠检测")]
    [Tooltip("用于 OverlapBox 的房间尺寸")]
    public Vector2 roomSize = new Vector2(10f, 8f);

    public List<GameObject> rooms = new List<GameObject>();

    void Start()
    {
        rooms.Clear();

        // 0. 起点房间（第一间），先生成普通房间，特殊房间在最后统一替换
        Vector3 startPos = generatorPoint.position;
        GameObject firstRoom = SpawnRoom(startPos, false);
        if (firstRoom != null)
        {
            rooms.Add(firstRoom);
            Physics2D.SyncTransforms();
        }

        
        for (int i = 1; i < numberOfRooms; i++)
        {
            int tryCount = 0;
            bool placed = false;
            Vector3 candidate = generatorPoint.position;

            do
            {
                candidate = generatorPoint.position + ChangePointPosition();
                tryCount++;
                
                Collider2D hit = Physics2D.OverlapBox(candidate, roomSize, 0f, roomLayer);
                if (hit == null)
                {
                    generatorPoint.position = candidate;
                    Physics2D.SyncTransforms();

                    GameObject newRoom = SpawnRoom(candidate, false);
                    if (newRoom != null)
                    {
                        rooms.Add(newRoom);
                        placed = true;
                    }
                }
            }
            while (!placed && tryCount < maxTryCount);

            if (!placed)
            {
                Debug.LogWarning("生成失败，跳过该房间");
                // 失败后 generatorPoint 不移动，下一次仍从当前位置尝试新方向
            }
        }

        
        if (specialRoomPrefab != null && rooms.Count > 0)
        {
            int specialIndex = specialRoomIndex < 0
                ? rooms.Count - 1
                : Mathf.Clamp(specialRoomIndex, 0, rooms.Count - 1);

            GameObject oldRoom = rooms[specialIndex];
            if (oldRoom != null)
            {
                Vector3 specialPos = oldRoom.transform.position;
                oldRoom.SetActive(false);
                Destroy(oldRoom);

                GameObject specialRoom = SpawnRoom(specialPos, true);
                rooms[specialIndex] = specialRoom; 
            }
            Physics2D.SyncTransforms();
        }

        Physics2D.SyncTransforms();

       
        if (roomReadyEvent != null)
        {
            roomReadyEvent.RaiseEvent(offsetX, offsetY);
        }
        Physics2D.SyncTransforms();

        // 让房间生成随机内容
        for (int i = 0; i < rooms.Count; i++)
        {
            if (rooms[i] == null) continue;
            RoomRandomSpawner spawner = rooms[i].GetComponent<RoomRandomSpawner>();
            if (spawner != null)
            {
                spawner.GenerateContent(i == 0);
            }
        }
    }

    GameObject SpawnRoom(Vector3 spawnPoint, bool isSpecial)
    {
        GameObject prefab;

        if (isSpecial && specialRoomPrefab != null)
        {
            prefab = specialRoomPrefab;
        }
        else
        {
            if (room == null || room.Length == 0)
            {
                Debug.LogError("room 数组为空，无法生成房间");
                return null;
            }
            prefab = room[Random.Range(0, room.Length)];
        }

        GameObject newRoom = Instantiate(prefab, spawnPoint, Quaternion.identity);
        SceneManager.MoveGameObjectToScene(newRoom, gameObject.scene);
        Physics2D.SyncTransforms();
        return newRoom;
    }

    Vector3 ChangePointPosition()
    {
        Vector3 returnVector3;
        direction = (Direction)Random.Range(0, 4);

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