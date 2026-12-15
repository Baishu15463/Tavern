using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
[CreateAssetMenu(menuName = "Event/SceneLoadEventSO")]
public class SceneLoadEventSO : ScriptableObject
{
    public UnityAction<GameSceneSO, Vector3, bool> LoadRequsetEvent;
    /// <summary>
    ///         
    /// </summary>
    /// <param name="location">要加载的场景</param>
    /// <param name="positionToGo">Player的目标坐标</param>
    /// <param name="fadeScreen">是否渐入渐出</param>
    public void RaiseLoadRequsetEvent(GameSceneSO location , Vector3 positionToGo , bool fadeScreen)
    {
        LoadRequsetEvent?.Invoke(location, positionToGo, fadeScreen);
    }
}
