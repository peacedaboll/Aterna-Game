using UnityEngine;
using TMPro;

public sealed class FinalPassageLabel:MonoBehaviour
{
    public ClockInteraction passage;public TMP_Text label;int previous=-1;
    void OnEnable(){GameSettings.LanguageChanged+=Language;}
    void Language(GameLanguage language){Refresh();}
    void Update(){int count=ClockProgress.Finale.trials.Count;if(previous!=count)Refresh();}
    void Refresh(){if(!label||!passage)return;previous=ClockProgress.Finale.trials.Count;label.text=passage.PassageName;}
    void OnDisable(){GameSettings.LanguageChanged-=Language;}
}
