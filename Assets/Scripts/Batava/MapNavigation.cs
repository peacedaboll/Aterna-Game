using TMPro;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
namespace Aterna.Batava
{
    public sealed class MapNavigation:MonoBehaviour
    {
        public Button back,batava;
        public TMP_Text backText,batavaStatus,cityStatus;
        Button city;
        void Start()
        {
            back.onClick=new Button.ButtonClickedEvent();back.onClick.AddListener(Back);
            batava.onClick=new Button.ButtonClickedEvent();batava.onClick.AddListener(EnterBatava);
            var cityObject=GameObject.Find("CTownMap");if(cityObject){city=cityObject.GetComponent<Button>();city.onClick=new Button.ButtonClickedEvent();city.onClick.AddListener(EnterCity);var marker=city.transform.Find("Map marker");if(marker)marker.GetComponent<Image>().color=Color.white;}
            var badge=FindObjectOfType<Aterna.Arama.AramaMapStatus>();if(badge){badge.enabled=false;if(badge.completedBadge)badge.completedBadge.SetActive(false);}
            Refresh();if(!GetComponent<FinaleMapReveal>())gameObject.AddComponent<FinaleMapReveal>();
        }
        void OnEnable(){GameSettings.LanguageChanged+=Language;}
        void OnDisable(){GameSettings.LanguageChanged-=Language;}
        void Language(GameLanguage value){Refresh();}
        void Refresh()
        {
            if(backText)backText.text=BatavaProgress.Text("← Главное меню · Esc","← Main menu · Esc");
            if(batava)batava.interactable=true;if(city)city.interactable=true;
            if(batavaStatus)batavaStatus.text=BatavaProgress.Current.completed?BatavaProgress.Text("BATAVA · Завершено","BATAVA · Complete"):BatavaProgress.Text("BATAVA · Медные топи","BATAVA · Copper Marshes");
            if(cityStatus)cityStatus.text=ClockProgress.City.completed?BatavaProgress.Text("CTOWN · Завершено","CTOWN · Complete"):BatavaProgress.Text("CTOWN · Город часов","CTOWN · Clock City");

            var arama=GameObject.Find("AramaMap");if(arama){var label=arama.GetComponentsInChildren<TMP_Text>().FirstOrDefault(t=>t.name=="Map Label");if(label){var local=label.GetComponent<LocalizedText>();if(local)local.enabled=false;label.text=Arama.AramaProgress.Completed?BatavaProgress.Text("ARAMA · Завершено","ARAMA · Complete"):"ARAMA";}}
        }
        void Update(){if(Input.GetKeyDown(KeyCode.Escape))Back();}
        public void Back(){Time.timeScale=1;PlayerPrefs.Save();SceneManager.LoadScene("Menu");}
        public void EnterBatava(){SceneDelayLoader.LoadSelectedScene("Batava");}
        public void EnterCity(){SceneDelayLoader.LoadSelectedScene("CTown");}
    }
}
