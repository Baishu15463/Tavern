using System;
using UnityEngine;

[CreateAssetMenu(fileName = "RoomHasBeenReadySO", menuName = "Tavern/Events/RoomHasBeenReadySO")]
public class RoomHasBeenReadySO : ScriptableObject
{
    
    public event Action<float, float> OnEventRaised;
    
    public float CurrentOffsetX { get; private set; }
    public float CurrentOffsetY { get; private set; }
    
    public void RaiseEvent(float offsetX, float offsetY)
    {
        CurrentOffsetX = offsetX;
        CurrentOffsetY = offsetY;

        OnEventRaised?.Invoke(offsetX, offsetY);
    }
}