using System;
using UnityEngine;
using System.Collections.Generic;

public class RoomController : MonoBehaviour
{
    public Vector2Int gridPos;

    [Header("事件监听")]
    public RoomHasBeenReadySO roomHasBeenReady;
    
    
    [Header("四个方向的门/开口")]
    public GameObject doorUp;
    public GameObject doorDown;
    public GameObject doorLeft;
    public GameObject doorRight;

    [Header("四个方向的墙/封口（可选，没有就留空）")]
    public GameObject wallUp;
    public GameObject wallDown;
    public GameObject wallLeft;
    public GameObject wallRight;

    public LayerMask roomLayer;

    private float thisOffsetX;
    private float thisOffsetY;
    public Transform center;

    private Dictionary<Direction, bool> neighbors = new Dictionary<Direction, bool>();

    private void Start()
    {
        
    }

    void OnEnable()
    {
        roomHasBeenReady.OnEventRaised += HandleRoomReady;
    }

    void OnDisable()
    {
        roomHasBeenReady.OnEventRaised -= HandleRoomReady;
    }

    void HandleRoomReady(float offsetX, float offsetY)
    {
        // Debug.Log($"收到偏移：{offsetX}, {offsetY}");
        thisOffsetX = offsetX;
        thisOffsetY = offsetY;
        neighbors = CheckNeighborRooms();
        ChangeDoorAndRoad();
    }

    public Dictionary<Direction, bool> CheckNeighborRooms()
    {
        Dictionary<Direction, bool> result = new Dictionary<Direction, bool>();
        Vector3 upPos    = center.position + new Vector3(0f, thisOffsetY, 0f);
        Vector3 downPos  = center.position + new Vector3(0f, -thisOffsetY, 0f);
        Vector3 leftPos  = center.position + new Vector3(-thisOffsetX, 0f, 0f);
        Vector3 rightPos = center.position + new Vector3(thisOffsetX, 0f, 0f);
        
        result[Direction.Up]    = Physics2D.OverlapCircle(upPos, 0.2f, roomLayer) != null;
        result[Direction.Down]  = Physics2D.OverlapCircle(downPos, 0.2f, roomLayer) != null;
        result[Direction.Left]  = Physics2D.OverlapCircle(leftPos, 0.2f, roomLayer) != null;
        result[Direction.Right] = Physics2D.OverlapCircle(rightPos, 0.2f, roomLayer) != null;
        
        return result;
    }

    void ChangeDoorAndRoad()
    {
        bool openUp = neighbors[Direction.Up];
        if (doorUp != null) doorUp.SetActive(openUp);
        if (wallUp != null) wallUp.SetActive(!openUp);

        bool openDown = neighbors[Direction.Down];
        if (doorDown != null) doorDown.SetActive(openDown);
        if (wallDown != null) wallDown.SetActive(!openDown);

        bool openLeft = neighbors[Direction.Left];
        if (doorLeft != null) doorLeft.SetActive(openLeft);
        if (wallLeft != null) wallLeft.SetActive(!openLeft);

        bool openRight = neighbors[Direction.Right];
        if (doorRight != null) doorRight.SetActive(openRight);
        if (wallRight != null) wallRight.SetActive(!openRight);
    }

}