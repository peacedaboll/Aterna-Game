using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;

public sealed class ChapterPreview:MonoBehaviour
{
    Canvas canvas;
    void Start()
    {
        if(!EventSystem.current)new GameObject("EventSystem",typeof(EventSystem),typeof(StandaloneInputModule));
        canvas=AternaUIStyle.Canvas("Chapter preview",50);canvas.gameObject.AddComponent<GraphicRaycaster>();
        var panel=AternaUIStyle.Box(canvas.transform,"Preview frame",Vector2.zero,new Vector2(1000,500),Color.white);AternaUIStyle.Frame(panel,null,3);
        AternaUIStyle.Label(panel.transform,"Chapter name",new Vector2(0,125),new Vector2(850,70),42,null).text="CTOWN";
        AternaUIStyle.Label(panel.transform,"Development status",new Vector2(0,20),new Vector2(850,70),28,null).text=Aterna.Arama.RootwaysText.Pick("Локация в разработке","This chapter is in development");
        var image=AternaUIStyle.Box(panel.transform,"Return to map",new Vector2(0,-130),new Vector2(650,70),Color.white);AternaUIStyle.Frame(image,AternaUISkin.Current?AternaUISkin.Current.button:null,5);image.raycastTarget=true;image.gameObject.AddComponent<Button>().onClick.AddListener(Back);
        AternaUIStyle.Label(image.transform,"Back label",Vector2.zero,new Vector2(600,60),25,null).text=Aterna.Arama.RootwaysText.Pick("Вернуться на карту · Esc","Return to map · Esc");
    }
    void Update(){if(Input.GetKeyDown(KeyCode.Escape))Back();}
    public void Back(){Time.timeScale=1;SceneManager.LoadScene("Map");}
    void OnDestroy(){if(canvas)Destroy(canvas.gameObject);}
}
