using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AwardBox : MonoBehaviour, IInteractable
{
    public Sprite Open;
    public SpriteRenderer spriteRenderer;
    public DropTable chestTable;
    public void TriggerAction()
    {
        spriteRenderer.sprite = Open;
        LootSpawner.Spawn(chestTable, this , 1);
        this.gameObject.tag = "Untagged";
    }
}
