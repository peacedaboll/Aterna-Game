using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace Aterna.Arama
{
    public sealed class BriarHUD:MonoBehaviour
    {
        public GameObject panel;public TMP_Text label;public Image[] buds;public Image growth;
        PlayerShooting shooting;
        void Start(){shooting=FindObjectOfType<PlayerShooting>();if(!shooting)panel.SetActive(false);else Compact();}
        void Compact()
        {
            var rect=panel.GetComponent<RectTransform>();rect.anchorMin=rect.anchorMax=new Vector2(0,1);rect.anchoredPosition=new Vector2(175,-174);rect.sizeDelta=new Vector2(310,58);
            label.rectTransform.anchoredPosition=new Vector2(0,12);label.rectTransform.sizeDelta=new Vector2(270,22);label.fontSize=16;
            for(int i=0;i<buds.Length;i++){buds[i].rectTransform.sizeDelta=new Vector2(15,9);buds[i].rectTransform.anchoredPosition=new Vector2(-32+i*25,-9);}
            growth.transform.SetParent(panel.transform,false);growth.rectTransform.anchorMin=growth.rectTransform.anchorMax=new Vector2(.5f,.5f);growth.rectTransform.pivot=new Vector2(0,.5f);growth.rectTransform.localScale=Vector3.one;growth.rectTransform.sizeDelta=new Vector2(220,3);growth.rectTransform.anchoredPosition=new Vector2(-110,-22);
        }        void Update(){if(!shooting)return;if(buds.Length<shooting.MaxCharges){var extra=Instantiate(buds[buds.Length-1],buds[0].transform.parent);extra.rectTransform.anchoredPosition+=Vector2.right*25;var next=new Image[buds.Length+1];buds.CopyTo(next,0);next[next.Length-1]=extra;buds=next;}panel.SetActive(shooting.IsEquipped&&Time.timeScale>0&&!CampaignCinematic.Active&&!InventoryUI.IsOpen);label.text=AternaLocalization.Format("briar.charges",shooting.Charges,shooting.MaxCharges);for(int i=0;i<buds.Length;i++)buds[i].color=i<shooting.Charges?new Color(.3f,1,.8f):new Color(.15f,.22f,.25f);growth.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,220*Mathf.Clamp01(shooting.RegrowProgress));}
    }
}


