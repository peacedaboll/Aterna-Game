using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using Aterna.Arama;
public sealed class FinaleMapReveal:MonoBehaviour
{
    public bool Revealing{get;private set;}public Button Portal{get;private set;}
    public Vector2[] Origins{get;private set;}public Image[] Seals{get;private set;}
    static Vector2 InCanvas(Transform source,Canvas destination)
    {
        // Chapter buttons live on a camera canvas; the portal lives on an overlay canvas.
        var origin=source.GetComponentInParent<Canvas>().rootCanvas;var target=(RectTransform)destination.transform;
        var screen=RectTransformUtility.WorldToScreenPoint(origin.renderMode==RenderMode.ScreenSpaceOverlay?null:origin.worldCamera,source.position);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(target,screen,destination.renderMode==RenderMode.ScreenSpaceOverlay?null:destination.worldCamera,out var point);return point-target.rect.center;
    }
    IEnumerator Start()
    {
        if(!ClockProgress.FinaleUnlocked)yield break;var canvas=GetComponentInParent<Canvas>();if(!canvas)canvas=FindObjectOfType<Canvas>();if(!canvas)yield break;
        var node=AternaUIStyle.Box(canvas.transform,"Zero Hour portal",new Vector2(0,280),new Vector2(190,190),Color.white);node.sprite=ClockArt.Current?ClockArt.Current.kit[6]:null;node.preserveAspect=true;node.raycastTarget=true;Portal=node.gameObject.AddComponent<Button>();Portal.onClick.AddListener(()=>{if(ClockProgress.FinaleUnlocked)SceneDelayLoader.LoadSelectedScene("ZeroHour");});
        var plate=AternaUIStyle.Box(node.transform,"Name plate",new Vector2(0,-110),new Vector2(340,64),AternaUIStyle.Ink);AternaUIStyle.Frame(plate,null);plate.raycastTarget=true;plate.gameObject.AddComponent<Button>().onClick.AddListener(()=>{if(Portal&&Portal.interactable)Portal.onClick.Invoke();});AternaUIStyle.Label(plate.transform,"Title",Vector2.zero,new Vector2(320,50),24,null).text=RootwaysText.Pick("НУЛЕВОЙ ЧАС","ZERO HOUR")+(ClockProgress.Finale.completed?RootwaysText.Pick(" · ПРОЙДЕНО"," · COMPLETE"):"");
        if(ClockProgress.Finale.completed){var replay=AternaUIStyle.Box(node.transform,"Replay ending",new Vector2(0,-178),new Vector2(340,54),AternaUIStyle.Ink);AternaUIStyle.Frame(replay,null);replay.raycastTarget=true;var button=replay.gameObject.AddComponent<Button>();button.onClick.AddListener(()=>{if(!Portal||!Portal.interactable)return;FinalEnding.ReplayRequested=true;SceneDelayLoader.LoadSelectedScene("ZeroHour");});AternaUIStyle.Label(replay.transform,"Replay label",Vector2.zero,new Vector2(310,45),22,null).text=RootwaysText.Pick("ПОВТОРИТЬ СЦЕНУ","REPLAY SCENE");}
        if(ClockProgress.Finale.revealSeen)yield break;
        Aterna.Audio.AternaAudio.Play(Aterna.Audio.SoundCue.Upgrade);Revealing=true;Portal.interactable=false;var veil=AternaUIStyle.Box(canvas.transform,"Convergence shadow",Vector2.zero,new Vector2(1920,1080),Color.clear);veil.rectTransform.anchorMin=Vector2.zero;veil.rectTransform.anchorMax=Vector2.one;veil.rectTransform.sizeDelta=Vector2.zero;veil.transform.SetSiblingIndex(node.transform.GetSiblingIndex());var sources=new[]{GameObject.Find("AramaMap"),GameObject.Find("BatavaMap"),GameObject.Find("CTownMap")};var sparks=new Image[3];Color[] colors={new Color(.4f,.9f,.65f),new Color(.9f,.6f,.25f),new Color(.65f,.5f,1)};
        Origins=new Vector2[3];Seals=sparks;Canvas.ForceUpdateCanvases();
        for(int i=0;i<3;i++){sparks[i]=AternaUIStyle.Box(canvas.transform,"Converging seal",Vector2.zero,new Vector2(40,40),colors[i]);var marker=sources[i]?sources[i].transform.Find("Map marker"):null;if(marker&&marker.GetComponent<Image>())sparks[i].sprite=marker.GetComponent<Image>().sprite;sparks[i].preserveAspect=true;}
        for(float t=0;t<3.2f;t+=Time.unscaledDeltaTime)
        {
            float progress=Mathf.Clamp01(t/3.2f);node.rectTransform.localScale=Vector3.one*Mathf.SmoothStep(.05f,1,progress);node.rectTransform.localRotation=Quaternion.Euler(0,0,Mathf.Sin(progress*Mathf.PI)*6);node.color=new Color(1,1,1,progress);veil.color=new Color(.015f,.01f,.04f,Mathf.Sin(progress*Mathf.PI)*.42f);
            for(int i=0;i<3;i++){var marker=sources[i]?sources[i].transform.Find("Map marker"):null;Origins[i]=sources[i]?InCanvas(marker?marker:sources[i].transform,canvas):node.rectTransform.anchoredPosition;sparks[i].rectTransform.anchoredPosition=Vector2.Lerp(Origins[i],node.rectTransform.anchoredPosition,Mathf.SmoothStep(0,1,progress))+Vector2.up*Mathf.Sin(progress*Mathf.PI)*60;sparks[i].color=colors[i]*new Color(1,1,1,1-progress*.7f);}
            yield return null;
        }
        foreach(var spark in sparks)Destroy(spark.gameObject);Destroy(veil.gameObject);node.rectTransform.localScale=Vector3.one;node.rectTransform.localRotation=Quaternion.identity;node.color=Color.white;Portal.interactable=true;Aterna.Audio.AternaAudio.Play(Aterna.Audio.SoundCue.Gate);Revealing=false;ClockProgress.Finale.revealSeen=true;ClockProgress.SaveFinal();
    }
}
