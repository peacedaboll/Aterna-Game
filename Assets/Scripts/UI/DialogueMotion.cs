using TMPro;
using UnityEngine;

// Reveal TMP characters, including rich text, without rebuilding the string every frame.
[RequireComponent(typeof(TMP_Text))]
public sealed class DialogueMotion:MonoBehaviour
{
    TMP_Text label;string previous;float began;CanvasGroup group;
    public bool Revealing=>label&&label.textInfo!=null&&label.maxVisibleCharacters<label.textInfo.characterCount;
    void Awake(){label=GetComponent<TMP_Text>();group=gameObject.AddComponent<CanvasGroup>();}
    void OnEnable(){previous=null;}
    void LateUpdate()
    {
        if(previous!=label.text){previous=label.text;began=Time.unscaledTime;label.ForceMeshUpdate();label.maxVisibleCharacters=0;}
        float age=Time.unscaledTime-began;
        label.maxVisibleCharacters=Mathf.FloorToInt(age/ .022f);
        group.alpha=Mathf.Clamp01(age/.15f);
    }
}
