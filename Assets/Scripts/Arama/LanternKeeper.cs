using UnityEngine;
using TMPro;
using UnityEngine.UI;
namespace Aterna.Arama
{
    public sealed class LanternKeeper : MonoBehaviour
    {
        public SpriteRenderer visual; public Sprite[] frames; public TextMeshPro speech;
        Transform player;Health hp;bool moved;int page=-1;GameObject dialogue;TMP_Text text;
        public const string Helped="arama.keeper-helped";
        public bool IsSpeaking=>page>=0;
        void Start(){var p=GameObject.FindGameObjectWithTag("Player");if(p){player=p.transform;hp=p.GetComponent<Health>();}visual.sortingOrder=6;if(AramaProgress.Has(Helped)&&AramaProgress.BossDefeated)Relocate();BuildDialogue();}
        void Relocate(){transform.position=new Vector3(94,-12,0);moved=true;var region=GetComponent<AramaRenderRegion>();if(region)region.area=AramaRenderRegion.Area.Depths;var atmosphere=FindObjectOfType<SanctuaryAtmosphere>();if(atmosphere)atmosphere.RefreshRegions();}
        public bool Talk(){if(!player||!hp||hp.IsDead||Time.timeScale<=0||Vector2.Distance(player.position,transform.position+Vector3.up)>=2.8f||player.GetComponent<PlayerController>().IsControlLocked)return false;AramaProgress.Collect(Helped);page++;if(page>2)page=-1;Refresh();return true;}
        void Update(){if(!player)return;if(!moved&&AramaProgress.BossDefeated&&AramaProgress.Has(Helped)&&Vector2.Distance(player.position,transform.position)>12)Relocate();bool near=Vector2.Distance(player.position,transform.position+Vector3.up)<2.8f;
            if(!near||hp.IsDead)page=-1;if(near&&Input.GetKeyDown(KeyCode.E))Talk();visual.flipX=player.position.x>transform.position.x;visual.sprite=frames[(IsSpeaking?2:0)+(int)(Time.time*2)%2];
            if(speech){speech.gameObject.SetActive(near&&!IsSpeaking&&Time.timeScale>0);speech.text=RootwaysText.Pick("E · поговорить","E · talk");}Refresh();
        }
        void Refresh(){if(!dialogue)return;dialogue.SetActive(IsSpeaking&&Time.timeScale>0);if(!IsSpeaking)return;
            string[] ru=AramaProgress.BossDefeated?new[]{"За восточной аркой остались три узла. Пока они живы, к Матери не подступиться.","Под старым мостом есть сад. Сухие заросли скрывают сердцевину: разруби их размахом R.","Западный подъём ведёт обратно в знакомую рощу. Присмотрись к проходам, которые раньше были закрыты."}:new[]{"У фонаря можно перевести дух. Возьми мох: он затягивает раны.","Если силы иссякнут, сражайся. Удачные удары возвращают сосредоточение.","За первым крюковым ущельем есть руна размаха. Найди её на острове. Сухие заросли уступят этому удару."};
            string[] en=AramaProgress.BossDefeated?new[]{"Three roots remain beyond the eastern arch. While they live, the Mother cannot be reached.","A garden lies beneath the old bridge. Dry brambles hide a Seed Core. Cut them with R.","The western ascent returns to the familiar grove. Revisit passages that once refused you."}:new[]{"Rest by the lantern. Take this moss: it closes wounds.","If your strength fails, fight. Successful strikes restore focus.","Beyond the first grapple ravine, a cleave rune rests on an island. Its stroke breaks dry brambles."};
            if(AramaProgress.BossDefeated&&AramaProgress.CleansedNodes==1){ru[0]="Два узла ещё питают Матерь. Их корни тянутся на восток.";en[0]="Two roots still feed the Mother. Their tendrils lead east.";}if(AramaProgress.BossDefeated&&AramaProgress.CleansedNodes==2){ru[0]="Остался последний узел. Погаси его, прежде чем идти к Матери.";en[0]="One root remains. Silence it before facing the Mother.";}if(AramaProgress.BossDefeated&&AramaProgress.CleansedNodes==3){ru[0]="Узлы погасли. Матерь ждёт за восточными корнями.";en[0]="The roots have fallen silent. The Mother waits beyond the eastern roots.";}if(AramaProgress.FinalBossDefeated){ru=new[]{"Корни больше не держат лес. Восточная дорога открыта.","За топями стоит медная обитель. Возьми с собой свет.","Я останусь здесь. Фонарь будет гореть."};en=new[]{"The roots no longer bind the forest. The eastern road is open.","A copper monastery stands beyond the marsh. Carry the light with you.","I will remain here. The lantern will keep burning."};}
            text.text=RootwaysText.Pick("ХРАНИТЕЛЬ ФОНАРЯ","LANTERN KEEPER")+"   "+(page+1)+" / 3\n"+RootwaysText.Pick(ru[page],en[page])+"\n<size=18>"+RootwaysText.Pick(page==2?"E: закончить разговор":"E: дальше · отойди, чтобы закончить",page==2?"E: finish":"E: next · walk away to leave")+"</size>";
        }
        void BuildDialogue(){dialogue=new GameObject("Keeper conversation",typeof(RectTransform));var c=dialogue.AddComponent<Canvas>();c.renderMode=RenderMode.ScreenSpaceOverlay;c.sortingOrder=70;var scaler=dialogue.AddComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1920,1080);scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
            var panel=new GameObject("Dialogue card",typeof(RectTransform));panel.transform.SetParent(dialogue.transform,false);var r=panel.GetComponent<RectTransform>();r.anchorMin=r.anchorMax=new Vector2(.5f,0);r.anchoredPosition=new Vector2(0,210);r.sizeDelta=new Vector2(1040,180);var image=panel.AddComponent<Image>();var inventory=FindObjectOfType<InventoryUI>();AternaUIStyle.Frame(image,inventory?inventory.panelSprite:null,4);
            var label=new GameObject("Keeper words",typeof(RectTransform));label.transform.SetParent(panel.transform,false);var lr=label.GetComponent<RectTransform>();lr.anchorMin=Vector2.zero;lr.anchorMax=Vector2.one;lr.offsetMin=new Vector2(32,16);lr.offsetMax=new Vector2(-32,-16);text=label.AddComponent<TextMeshProUGUI>();label.AddComponent<DialogueMotion>();text.font=speech.font;text.fontSize=25;text.enableAutoSizing=true;text.fontSizeMin=20;text.fontSizeMax=25;text.color=new Color(.95f,.9f,.75f);text.alignment=TextAlignmentOptions.Center;dialogue.SetActive(false);
        }
        void OnDestroy(){if(dialogue)Destroy(dialogue);}
    }
}


