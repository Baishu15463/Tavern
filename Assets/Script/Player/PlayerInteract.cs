using UnityEngine;


public class PlayerInteract : MonoBehaviour
{
    [Header("交互设置")]
    public string interactTag = "Interactable"; // 设定交互物品的Tag
    bool showCanInteract = false;
    private IInteractable currentInteractable;

    public GameObject showF; // 显示按F提示的UI

    void Update()
    {
        // 检测按 F 键，并且当前有可交互的物体
        if (Input.GetKeyDown(KeyCode.F) && currentInteractable != null)
        {
            currentInteractable.TriggerAction();
            currentInteractable = null;
            showCanInteract = false;
            Debug.Log("离开交互范围");
        }

        if (showCanInteract)
        {
            // 显示提示信息
            showF.SetActive(true);
        }
        else
        {
            // 隐藏提示信息
            showF.SetActive(false);
        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag(interactTag))
        {
            if (collision.TryGetComponent(out IInteractable interactable))
            {
                currentInteractable = interactable;
                Debug.Log($"靠近了 {collision.name}，按 F 键交互");
                showCanInteract = true;
            }
            else
            {
                Debug.LogWarning($"物体 {collision.name} 带有交互Tag，但没有实现 IInteractable 接口！");
            }
        }
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        if (collision.CompareTag(interactTag))
        {
            if (collision.TryGetComponent(out IInteractable interactable))
            {
                if (currentInteractable == interactable)
                {
                    currentInteractable = null;
                    Debug.Log("离开交互范围");
                    showCanInteract = false;
                }
            }
        }
    }
}