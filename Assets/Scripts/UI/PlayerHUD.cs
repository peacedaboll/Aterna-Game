using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class PlayerHUD : MonoBehaviour
{
    [Header("Player")]
    [SerializeField] private Health playerHealth;

    [Header("Health UI")]
    [SerializeField] private Slider healthBar;
    [SerializeField] private TMP_Text healthText;

    [Header("Equipment UI")]
    [SerializeField] private TMP_Text weaponText;
    [SerializeField] private PlayerEquipment equipment;

    [Header("Notification UI")]
    [SerializeField] private GameObject notificationPanel;
    [SerializeField] private TMP_Text notificationText;

    [Header("Character Panel")]
    [SerializeField] private GameObject characterPanel;
    [SerializeField] private TMP_Text characterInfo;

    private string notificationKey;
    private Aterna.Arama.LanternKeeper keeper;
    private Canvas sharedCanvas;
    private Image sharedHP,sharedFocus;
    private TMP_Text sharedValue,sharedFocusValue,guardValue;
    private PlayerAbilities abilities;
    void BuildSharedHUD()
    {
        if(!playerHealth)return;
        var inventory=playerHealth.GetComponent<InventoryUI>();if(!inventory)return;
        var old=healthBar?healthBar.GetComponentInParent<Canvas>():null;
        Sprite portrait=null;
        if(old){foreach(var image in old.GetComponentsInChildren<Image>(true))if(image.sprite&&image.rectTransform.sizeDelta.y>90&&image.type==Image.Type.Simple){portrait=image.sprite;break;}old.gameObject.SetActive(false);}
        if(VesperPlayer.Selected&&VesperArt.Current)portrait=VesperArt.Current.Portrait;
        sharedCanvas=AternaUIStyle.Canvas("Campaign player health",34);
        var frame=AternaUIStyle.Box(sharedCanvas.transform,"Player frame",Vector2.zero,new Vector2(310,142),AternaUIStyle.Ink);
        frame.rectTransform.anchorMin=frame.rectTransform.anchorMax=new Vector2(0,1);frame.rectTransform.anchoredPosition=new Vector2(175,-97);
        AternaUIStyle.Frame(frame,inventory.panelSprite,3.5f);
        var face=AternaUIStyle.Box(frame.transform,"Portrait",new Vector2(-104,0),new Vector2(72,84),Color.white);face.sprite=portrait;face.preserveAspect=true;if(!portrait)face.gameObject.SetActive(false);
        sharedHP=AternaUIStyle.Meter(frame.transform,"Player vitality",new Vector2(37,15),new Vector2(166,13),AternaUIStyle.Blood);
        sharedFocus=AternaUIStyle.Meter(frame.transform,"Player focus",new Vector2(37,-14),new Vector2(166,7),AternaUIStyle.Focus);
        sharedValue=AternaUIStyle.Label(frame.transform,"Health value",new Vector2(37,36),new Vector2(166,24),18,inventory.font);
        sharedFocusValue=AternaUIStyle.Label(frame.transform,"Focus value",new Vector2(37,-35),new Vector2(180,22),15,inventory.font);
        guardValue=AternaUIStyle.Label(frame.transform,"Guard value",new Vector2(37,-55),new Vector2(190,22),15,inventory.font);
        abilities=playerHealth.GetComponent<PlayerAbilities>();
    }
    void LateUpdate()
    {
        if(sharedCanvas&&playerHealth){AternaUIStyle.Fill(sharedHP,playerHealth.CurrentHealth/playerHealth.MaxHealth,166);AternaUIStyle.Fill(sharedFocus,abilities?abilities.Focus/3f:0,166);sharedValue.text=Mathf.CeilToInt(playerHealth.CurrentHealth)+" / "+Mathf.CeilToInt(playerHealth.MaxHealth);sharedFocusValue.text=Aterna.Arama.RootwaysText.Pick("Сосредоточение ","Focus ")+(abilities?abilities.Focus:0)+" / 3";var guard=playerHealth.GetComponent<PlayerDefence>();if(guardValue)guardValue.text=guard?(guard.GuardBroken?Aterna.Arama.RootwaysText.Pick("Защита сломана","Guard broken"):Aterna.Arama.RootwaysText.Pick("Стойкость ","Guard ")+guard.Guard.ToString("0.0")+" / 3"):"";var vesper=playerHealth.GetComponent<VesperPlayer>();if(vesper){AternaUIStyle.Fill(sharedFocus,vesper.Power/100,166);sharedFocusValue.text=Aterna.Arama.RootwaysText.Pick("Натиск ","Onslaught ")+Mathf.FloorToInt(vesper.Power)+" / 100";}sharedCanvas.gameObject.SetActive(!CampaignCinematic.Active&&!InventoryUI.IsOpen&&!Aterna.Arama.RootwaysMap.IsOpen&&!Aterna.Batava.BatavaWorld.MapOpen&&!ClockWorld.MapOpen);}
        if(!notificationPanel||!notificationPanel.activeInHierarchy||!playerHealth||!playerHealth.GetComponent<Aterna.Arama.AramaTraversal>())return;
        var camera=Camera.main;var shape=playerHealth.GetComponent<Collider2D>();if(!camera||!shape)return;
        var canvas=notificationPanel.GetComponentInParent<Canvas>();float scale=canvas?canvas.scaleFactor:1;
        float low=camera.WorldToScreenPoint(shape.bounds.min).y,high=camera.WorldToScreenPoint(shape.bounds.max).y;
        float top=Screen.height-210*scale;bool overlapsTop=high>top-36*scale&&low<top+36*scale;
        var rect=notificationPanel.GetComponent<RectTransform>();rect.anchorMin=rect.anchorMax=overlapsTop?new Vector2(.5f,0):new Vector2(.5f,1);rect.anchoredPosition=new Vector2(0,overlapsTop?145:-210);
    }
    private void OnEnable() { GameSettings.LanguageChanged += RefreshLanguage; }
    private void OnDisable() { GameSettings.LanguageChanged -= RefreshLanguage; }
    private void RefreshLanguage(GameLanguage language)
    {
        if (!string.IsNullOrEmpty(notificationKey) && notificationText) notificationText.text = AternaLocalization.Get(notificationKey);
        UpdateCharacterInfo();
    }
    public void ShowLocalizedNotification(string key) { ShowNotification(AternaLocalization.Get(key)); notificationKey = key; }
    private Coroutine notificationCoroutine;

    private void Start()
    {
        keeper=FindObjectOfType<Aterna.Arama.LanternKeeper>();
        if (playerHealth == null) playerHealth = FindObjectOfType<Health>();
        if (playerHealth != null)
        {
            playerHealth.HealthChanged += UpdateHealth;
            UpdateHealth(playerHealth.CurrentHealth, playerHealth.MaxHealth);
            playerHealth.Died += OnPlayerDied;
        }
        if (characterPanel != null) characterPanel.SetActive(false);
        if (notificationPanel != null) notificationPanel.SetActive(false);
        UpdateCharacterInfo();
        BuildSharedHUD();
    }

    private void Update()
    {
        if(notificationPanel&&notificationCoroutine!=null)notificationPanel.SetActive(!CampaignCinematic.Active&&Time.timeScale>0&&(!playerHealth||!playerHealth.IsDead)&&(!keeper||!keeper.IsSpeaking));
        if (!InventoryUI.Available && Input.GetKeyDown(KeyCode.Tab) && characterPanel != null && Time.timeScale > 0f &&
            (!playerHealth || !playerHealth.IsDead))
        {
            characterPanel.SetActive(!characterPanel.activeSelf);
            if (characterPanel.activeSelf) UpdateCharacterInfo();
        }

        if (weaponText != null && equipment != null)
        {
            string key=equipment.currentItem==PlayerEquipment.EquippedItem.Sword ? "equipment.sword" : equipment.currentItem==PlayerEquipment.EquippedItem.GrappleHook ? "equipment.hook" : "equipment.gun";
            weaponText.text=AternaLocalization.Format("equipment.current",equipment.GetComponent<Aterna.Batava.BatavaArms>()&&equipment.GetComponent<Aterna.Batava.BatavaArms>().SpearHeld?Aterna.Arama.RootwaysText.Pick("Медное копьё","Copper spear"):AternaLocalization.Get(key));
        }
        if(characterPanel != null && characterPanel.activeSelf) UpdateCharacterInfo();
    }
    private void UpdateHealth(float current, float maximum)
    {
        if (healthBar != null) { healthBar.maxValue = maximum; healthBar.value = current; }
        if (healthText != null) healthText.text = Mathf.CeilToInt(current) + " / " + Mathf.CeilToInt(maximum);
        if (characterPanel != null && characterPanel.activeSelf) UpdateCharacterInfo();
    }

    private void UpdateCharacterInfo()
    {
        if (characterInfo == null || playerHealth == null) return;
        characterInfo.enableAutoSizing = true;
        characterInfo.fontSizeMin = 18f;
        characterInfo.fontSizeMax = 24f;
        characterInfo.text = AternaLocalization.Format("character.summary", Mathf.CeilToInt(playerHealth.CurrentHealth), Mathf.CeilToInt(playerHealth.MaxHealth));

        if (equipment != null)
        {
            string currentKey = equipment.currentItem == PlayerEquipment.EquippedItem.Sword ? "equipment.sword" :
                equipment.currentItem == PlayerEquipment.EquippedItem.GrappleHook ? "equipment.hook" : "equipment.gun";
            characterInfo.text += "\n" + AternaLocalization.Format("equipment.current", AternaLocalization.Get(currentKey));
        }
        if (CampaignPlayer.HasProgress(playerHealth.gameObject) && Aterna.Arama.AramaProgress.Has(Aterna.Arama.AramaProgress.Seal))
            characterInfo.text += "\n• " + AternaLocalization.Get("character.item.seal") + "\n";
        if (playerHealth.GetComponent<Aterna.Arama.AramaRootStep>())
        {
            characterInfo.text += "\n" + Aterna.Arama.RootwaysText.Pick("M: карта области", "M: area map");
            if (Aterna.Arama.AramaProgress.RootStepUnlocked) characterInfo.text += "\n" + Aterna.Arama.RootwaysText.Pick("SHIFT: Корневой шаг у отмеченных зарослей", "SHIFT: Rootstep beside marked roots");
            if (Aterna.Arama.AramaProgress.Has(Aterna.Arama.RootReward.MossHeart)) characterInfo.text += "\n" + Aterna.Arama.RootwaysText.Pick("Сердце мха: здоровье +2", "Moss Heart: maximum health +2");
            if (Aterna.Arama.AramaProgress.Has(Aterna.Arama.RootReward.SeedCore)) characterInfo.text += "\n" + Aterna.Arama.RootwaysText.Pick("Сердцевина: 4 заряда, рост медленнее", "Seed Core: 4 charges, slower regrowth");
        }


    }
    public void ShowNotification(string message)
    {
        if(DifficultyRules.IsCampaign&&DifficultyRules.Selected!=GameDifficulty.Easy&&!string.IsNullOrEmpty(message))message=message.Split('\n')[0].Replace(" · TAB","");
        if (string.IsNullOrWhiteSpace(message) || notificationPanel == null || notificationText == null) return;
        if (notificationCoroutine != null) StopCoroutine(notificationCoroutine);
        notificationCoroutine = StartCoroutine(NotificationRoutine(message));
    }

    private IEnumerator NotificationRoutine(string message)
    {
        notificationKey = null;
        notificationText.text = message;
        notificationPanel.SetActive(true);
        yield return new WaitForSeconds(3f);
        notificationPanel.SetActive(false);
        notificationCoroutine = null;
        notificationKey = null;
    }

    private void OnPlayerDied()
    {
        CloseCharacterPanel();
        if (healthText != null) healthText.text = "0 / " + Mathf.CeilToInt(playerHealth.MaxHealth);
    }

    public void CloseCharacterPanel()
    {
        if (InventoryUI.Available && InventoryUI.Owner == (playerHealth ? playerHealth.gameObject : null))
            InventoryUI.Owner.GetComponent<InventoryUI>().Close();
        if (characterPanel) characterPanel.SetActive(false);
    }

    private void OnDestroy()
    {
        if(sharedCanvas)Destroy(sharedCanvas.gameObject);
        if (playerHealth != null)
        {
            playerHealth.HealthChanged -= UpdateHealth;
            playerHealth.Died -= OnPlayerDied;
        }
    }
}

