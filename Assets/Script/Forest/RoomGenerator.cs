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
    public int numberOfRooms;
    public int maxTryCount;

    [Header("位置控制")] public Transform generatorPoint;
    public float offsetX;
    public float offsetY;

    public LayerMask roomLayer;

    public List<GameObject> rooms = new List<GameObject>();

    void Start()
    {
        rooms.Add(SpawnRoom(generatorPoint.position));
        int tryCount = 0;
        for (int i = 1; i < numberOfRooms; i++)
        {
            tryCount = 0;
            do
            {
                generatorPoint.position += ChangePointPosition();
                tryCount++;
            }
            while (Physics2D.OverlapCircle(generatorPoint.position, 0.1f, roomLayer) && tryCount < maxTryCount);
            if (tryCount >= maxTryCount) {
                Debug.LogWarning("生成失败，跳过该房间");
                continue;
            }
            rooms.Add(SpawnRoom(generatorPoint.position));

            if (i == numberOfRooms - 1)
            {
                roomReadyEvent.RaiseEvent(offsetX, offsetY);
            }
        }
        
        
    }
    
    GameObject SpawnRoom(Vector3 spawnPoint)
    {
        int randomRoomIndex = Random.Range(0, room.Length); // 随机选择一个房间预制体
        GameObject newRoom = Instantiate(room[randomRoomIndex], spawnPoint, Quaternion.identity); // 在生成点位置实例化房间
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
