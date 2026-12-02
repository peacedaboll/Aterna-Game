using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Aterna.Arama;
public sealed class SecretCharacterChoice:MonoBehaviour
{
    public Image portrait;public TMP_Text caption;Button button;
    TMP_Text heroineName,backHint;
    void Start(){button=GetComponent<Button>();var colors=ColorBlock.defaultColorBlock;colors.disabledColor=Color.white;button.colors=colors;button.onClick.RemoveAllListeners();button.onClick.AddListener(Choose);BuildCards();backHint=AternaUIStyle.Label(GetComponentInParent<Canvas>().transform,"Character selection back",Vector2.zero,new Vector2(900,45),23,null);backHint.rectTransform.anchorMin=backHint.rectTransform.anchorMax=new Vector2(.5f,0);backHint.rectTransform.anchoredPosition=new Vector2(0,50);Refresh();GameSettings.LanguageChanged+=Language;}
    void BuildCards()
    {
        var canvas=GetComponentInParent<Canvas>();var background=canvas.transform.Find("Panel");if(background)AternaUIStyle.Frame(background.GetComponent<Image>(),null,1);
        foreach(string name in new[]{"MainPlayer","SecretPlayer"}){
            var card=transform.parent.Find(name) as RectTransform;if(!card)continue;
            var frame=AternaUIStyle.Box(card.parent,name+" frame",card.anchoredPosition+Vector2.down*30,new Vector2(400,480),AternaUIStyle.Ink);AternaUIStyle.Frame(frame,null,3);frame.transform.SetSiblingIndex(card.GetSiblingIndex());
            if(name=="MainPlayer")heroineName=AternaUIStyle.Label(card,"Heroine name",new Vector2(0,-225),new Vector2(350,65),26,null);
        }
    }
    void Language(GameLanguage value){Refresh();}
    void Refresh(){bool open=CharacterSelection.VesperUnlocked;button.interactable=open;if(heroineName)heroineName.text=RootwaysText.Pick("СТРАННИЦА","WANDERER");if(portrait){portrait.sprite=open&&VesperArt.Current?VesperArt.Current.Portrait:null;portrait.color=open?Color.white:AternaUIStyle.Ink;var feedback=GetComponent<AternaButtonFeedback>();if(feedback)feedback.SetNormalTint(portrait.color);}caption.rectTransform.anchoredPosition=open?new Vector2(0,-225):Vector2.zero;caption.rectTransform.sizeDelta=open?new Vector2(350,80):new Vector2(350,180);caption.fontSizeMin=open?20:72;caption.fontSizeMax=open?28:100;caption.fontSize=open?26:96;caption.text=open?RootwaysText.Pick("ВЕСПЕР","VESPER"):"?";if(backHint)backHint.text=RootwaysText.Pick("Esc · Главное меню","Esc · Main menu");}
    void Update(){if(Input.GetKeyDown(KeyCode.Escape))Back();}
    public void Back(){Time.timeScale=1;PlayerPrefs.Save();UnityEngine.SceneManagement.SceneManager.LoadScene("Menu");}
    public void Choose(){if(CharacterSelection.SelectVesper()){Time.timeScale=1;UnityEngine.SceneManagement.SceneManager.LoadScene("Traning");}}
    void OnDestroy(){GameSettings.LanguageChanged-=Language;}
}

