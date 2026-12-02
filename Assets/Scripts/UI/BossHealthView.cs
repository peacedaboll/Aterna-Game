using UnityEngine;
using UnityEngine.UI;
using TMPro;

public sealed class BossHealthView : MonoBehaviour
{
    Canvas canvas;Image fill;TMP_Text caption,value;float shown=1;
    public bool Visible=>canvas&&canvas.gameObject.activeSelf;
    public void Present(Health health,string name,string phase,bool visible)
    {
        if(!canvas)
        {
            var inventory=FindObjectOfType<InventoryUI>();canvas=AternaUIStyle.Canvas("Campaign boss health",35);
            var frame=AternaUIStyle.Box(canvas.transform,"Boss frame",Vector2.zero,new Vector2(980,112),AternaUIStyle.Ink);
            frame.rectTransform.anchorMin=frame.rectTransform.anchorMax=new Vector2(.5f,1);frame.rectTransform.anchoredPosition=new Vector2(0,-82);
            AternaUIStyle.Frame(frame,inventory?inventory.panelSprite:null,3.5f);
            caption=AternaUIStyle.Label(frame.transform,"Boss identity",new Vector2(0,27),new Vector2(870,34),26,inventory?inventory.font:null);
            fill=AternaUIStyle.Meter(frame.transform,"Boss vitality",new Vector2(0,-6),new Vector2(850,14),AternaUIStyle.Blood);
            value=AternaUIStyle.Label(frame.transform,"Boss vitality value",new Vector2(0,-32),new Vector2(850,24),17,inventory?inventory.font:null);
        }
        if(visible&&!Visible)shown=health?health.CurrentHealth/health.MaxHealth:1;
        canvas.gameObject.SetActive(visible);if(!visible||!health)return;
        caption.text=name+(string.IsNullOrEmpty(phase)?"":" · "+phase);value.text=Mathf.CeilToInt(health.CurrentHealth)+" / "+Mathf.CeilToInt(health.MaxHealth);
        shown=Mathf.MoveTowards(shown,health.CurrentHealth/health.MaxHealth,Time.unscaledDeltaTime*2);AternaUIStyle.Fill(fill,shown,850);
    }
    void OnDisable(){if(canvas)canvas.gameObject.SetActive(false);}
    void OnDestroy(){if(canvas)Destroy(canvas.gameObject);}
}
