using UnityEngine;

public class ItemOnWorld : MonoBehaviour
{
    public ItemData thisItem;
    public OnItemChangeSO onItemGained;

    private bool picked = false;   // 新增：防止重复拾取

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (picked) return;                    // 已捡过，直接忽略后续触发
        if (!other.CompareTag("Player")) return;

        picked = true;                         // 先上锁，再广播
        if (thisItem != null && onItemGained != null)
        {
            onItemGained.RaiseEvent(thisItem);
            Debug.Log("拾取物广播: " + gameObject.name + " id=" + GetInstanceID() + " frame=" + Time.frameCount);

        }


        Destroy(gameObject);
    }
}
