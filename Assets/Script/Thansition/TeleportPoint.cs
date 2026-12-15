using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TeleportPoint : MonoBehaviour, IInteractable
{
    public GameSceneSO sceneToGo;
    public SceneLoadEventSO loadEventSO;
    public Vector3 positionToGo;
    public void TriggerAction()
    {
        Debug.Log($"[{gameObject.name}] 触发传送，当前内存里的真实坐标是: {positionToGo},要前往的场景是：{sceneToGo}");

        loadEventSO.RaiseLoadRequsetEvent(sceneToGo , positionToGo , true);

    }
}
