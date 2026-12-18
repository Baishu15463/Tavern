using UnityEngine;

public class KitchenInteractable : MonoBehaviour, IInteractable
{
    public VoidEventSO openKitchenEvent; // 拖 OnOpenKitchenSO

    public void TriggerAction()
    {
        if (openKitchenEvent == null) { Debug.LogError("没拖开厨房事件！"); return; }
        openKitchenEvent.RaiseEvent(); // 按F时广播"打开厨房"
    }
}
