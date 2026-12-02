using UnityEngine;
using TMPro;

public sealed class ConversationCard:MonoBehaviour
{
    static ConversationCard active;
    Canvas canvas;Transform origin,player;float until;
    public static void Show(Transform source,string speaker,string message)
    {
        if(active)Destroy(active.gameObject);
        var host=new GameObject("NPC conversation");active=host.AddComponent<ConversationCard>();active.origin=source;
        var actor=GameObject.FindGameObjectWithTag("Player");active.player=actor?actor.transform:null;
        active.canvas=AternaUIStyle.Canvas("Conversation",70);active.canvas.transform.SetParent(host.transform,false);
        var card=AternaUIStyle.Box(active.canvas.transform,"Dialogue",new Vector2(0,-300),new Vector2(1120,190),AternaUIStyle.Ink);AternaUIStyle.Frame(card,null);
        var name=AternaUIStyle.Label(card.transform,"Speaker",new Vector2(0,59),new Vector2(1030,34),23,null);name.color=AternaUIStyle.Gold;name.text=speaker;
        var words=AternaUIStyle.Label(card.transform,"Words",new Vector2(0,-15),new Vector2(1030,100),27,null);words.text=message;words.gameObject.AddComponent<DialogueMotion>();
        active.until=Time.time+Mathf.Max(5,message.Length*.035f+2);
    }
    void Update(){if(!player||!origin||Time.time>until||Vector2.Distance(origin.position,player.position)>6||player.GetComponent<Health>().IsDead){Destroy(gameObject);return;}canvas.enabled=Time.timeScale>0&&!CampaignCinematic.Active&&!InventoryUI.IsOpen;}
    void OnDestroy(){if(active==this)active=null;}
}
