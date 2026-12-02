using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
public static class SecretCharacterMenu
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]static void Boot(){SceneManager.sceneLoaded-=Loaded;SceneManager.sceneLoaded+=Loaded;}
    static void Loaded(Scene scene,LoadSceneMode mode){if(scene.name!="Menu"||!CharacterSelection.VesperUnlocked)return;var canvas=AternaUIStyle.Canvas("Unlocked character selection",25);canvas.gameObject.AddComponent<GraphicRaycaster>();var image=AternaUIStyle.Box(canvas.transform,"Change character",new Vector2(-650,-440),new Vector2(440,70),AternaUIStyle.Ink);AternaUIStyle.Frame(image,AternaUISkin.Current?AternaUISkin.Current.button:null);image.raycastTarget=true;image.gameObject.AddComponent<Button>().onClick.AddListener(()=>{Time.timeScale=1;SceneManager.LoadScene("ChoiseCharacter");});AternaUIStyle.Label(image.transform,"Caption",Vector2.zero,new Vector2(410,60),26,null).gameObject.AddComponent<LocalizedText>().SetKey("menu.character_change");}
}

