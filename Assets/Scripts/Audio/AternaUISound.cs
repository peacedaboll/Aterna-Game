using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Aterna.Audio
{
    [RequireComponent(typeof(Selectable))]
    public sealed class AternaUISound : MonoBehaviour, IPointerEnterHandler, IPointerDownHandler, IPointerClickHandler, ISubmitHandler, IMoveHandler
    {
        Selectable control;
        Button button;
        Toggle toggle;
        Slider slider;
        TMP_Dropdown dropdown;
        void Awake()
        {
            control = GetComponent<Selectable>();
            button = GetComponent<Button>(); toggle = GetComponent<Toggle>();
            slider = GetComponent<Slider>(); dropdown = GetComponent<TMP_Dropdown>();
            if (toggle) toggle.onValueChanged.AddListener(Toggled);
            if (slider) slider.onValueChanged.AddListener(Adjusted);
            if (dropdown) dropdown.onValueChanged.AddListener(Changed);
        }
        bool Available => control && control.IsActive() && control.IsInteractable();
        void Click() { if (control && control.IsInteractable()) AternaAudio.Play(SoundCue.Click); }
        void Toggled(bool value) { Click(); }
        void Adjusted(float value) { if (Available) AternaAudio.Play(SoundCue.Adjust); }
        void Changed(int value) { Click(); }
        public void OnPointerEnter(PointerEventData data) { if (Available) AternaAudio.Play(SoundCue.Hover); }
        public void OnPointerDown(PointerEventData data) { if (Available && button && data.button == PointerEventData.InputButton.Left) Click(); }
        public void OnPointerClick(PointerEventData data) { if (dropdown && data.button == PointerEventData.InputButton.Left) Click(); }
        public void OnSubmit(BaseEventData data) { if (button || dropdown) Click(); }
        public void OnMove(AxisEventData data) { if (Available) AternaAudio.Play(SoundCue.Hover); }
        void OnDestroy()
        {
            if (toggle) toggle.onValueChanged.RemoveListener(Toggled);
            if (slider) slider.onValueChanged.RemoveListener(Adjusted);
            if (dropdown) dropdown.onValueChanged.RemoveListener(Changed);
        }
    }
}
