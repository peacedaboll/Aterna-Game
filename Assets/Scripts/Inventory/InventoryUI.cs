using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Aterna.Arama;

[DefaultExecutionOrder(-10)]
public sealed class InventoryUI : MonoBehaviour
{
    public InventoryCatalog catalog;
    public TMP_FontAsset font;
    public Sprite panelSprite, buttonSprite;
    static InventoryUI instance;
    public static bool Available => instance;
    public static bool IsOpen => instance && instance.open;
    public static GameObject Owner => instance ? instance.gameObject : null;
    public static int LastCloseFrame { get; private set; } = -1;
    public GameObject Panel => panel;
    public InventoryCatalog.Category CurrentCategory { get; private set; }
    public string SelectedId => selected != null ? selected.id : "";
    GameObject canvasObject, panel;
    TMP_Text title, summary, footer, detailName, detailKind, detailText, detailState, actionText, hotbar, pageLabel;
    Button action; Button[] tabs, cards;
    TMP_Text[] tabLabels, cardLabels, runes;
    Image[] cardImages, icons;Image masteryProgress;
    InventoryCatalog.Entry[] visible;
    InventoryCatalog.Entry selected;
    Health health; PlayerEquipment equipment; PlayerController control; PlayerAbilities abilities;
    bool open; float previousTimeScale;
    int cardPage;
    VesperInventoryStats vesperStats;
    readonly Color cream = new Color(.95f,.91f,.8f), teal = new Color(.35f,.85f,.75f), gold = new Color(.95f,.75f,.35f);

    void Awake()
    {
        instance = this; LastCloseFrame = -1;
        health = GetComponent<Health>(); equipment = GetComponent<PlayerEquipment>();
        control = GetComponent<PlayerController>(); abilities = GetComponent<PlayerAbilities>();
        Build();
    }
    void OnEnable() { if(health) health.Died += Close; GameSettings.LanguageChanged += LanguageChanged; }
    void OnDisable() { if(health) health.Died -= Close; GameSettings.LanguageChanged -= LanguageChanged; Close(); }
    void LanguageChanged(GameLanguage language) { if(open) Refresh(); }
    void Update()
    {
        if (open && (health.IsDead || control.IsControlLocked)) Close();
        if (Input.GetKeyDown(KeyCode.Tab)) { if(open) Close(); else Open(); }
        if (open && Input.GetKeyDown(KeyCode.Escape)) Close();
        if (open)
        {
            if(Input.GetKeyDown(KeyCode.RightArrow))SelectCategory((InventoryCatalog.Category)(((int)CurrentCategory+1)%3));
            if(Input.GetKeyDown(KeyCode.LeftArrow))SelectCategory((InventoryCatalog.Category)(((int)CurrentCategory+2)%3));
            if(visible!=null&&visible.Length>0&&(Input.GetKeyDown(KeyCode.UpArrow)||Input.GetKeyDown(KeyCode.DownArrow)))
            { int delta=Input.GetKeyDown(KeyCode.UpArrow)?-1:1;int index=System.Array.IndexOf(visible,selected);selected=visible[(index+delta+visible.Length)%visible.Length]; }
            if(Input.GetKeyDown(KeyCode.Comma))ChangePage(-1);if(Input.GetKeyDown(KeyCode.Period))ChangePage(1);
            if(Input.GetKeyDown(KeyCode.Return)||Input.GetKeyDown(KeyCode.KeypadEnter))EquipSelected();
            Refresh();
        }
        RefreshHotbar();
    }
    public bool Open()
    {
        if (open) return true;
        if (!catalog || !health || health.IsDead || control.IsControlLocked || Time.timeScale <= 0 ||
            ClockWorld.MapOpen || RootwaysMap.IsOpen || Aterna.Batava.BatavaWorld.MapOpen || abilities && abilities.IsBusy) return false;
        previousTimeScale = Time.timeScale; open = true;
        panel.SetActive(true); Time.timeScale = 0;var survey=GameObject.Find("Batava live survey");if(survey)survey.GetComponent<Canvas>().enabled=false;
        SelectCategory(CurrentCategory);
        Aterna.Audio.AternaAudio.Play(Aterna.Audio.SoundCue.Pause);
        return true;
    }
    public void Close()
    {
        if(!open) return;
        open = false; if(panel) panel.SetActive(false);
        var survey=GameObject.Find("Batava live survey");if(survey)survey.GetComponent<Canvas>().enabled=true;
        Time.timeScale = previousTimeScale; LastCloseFrame = Time.frameCount;
    }
    public void SelectCategory(InventoryCatalog.Category category)
    {
        CurrentCategory = category;
        visible = catalog.entries.Where(e => e.category == category).ToArray();
        selected = visible.FirstOrDefault(); Refresh();
    }
    public bool SelectEntry(string id)
    {
        var entry = catalog.entries.FirstOrDefault(e => e.id == id);
        if(entry == null) return false;
        SelectCategory(entry.category); selected = entry; Refresh(); return true;
    }
    public bool EquipSelected()
    {
        if(!open || selected == null || selected.category != InventoryCatalog.Category.Equipment || !InventoryCatalog.Unlocked(selected,gameObject)) return false;
        if(GetComponent<VesperPlayer>()){if(selected.id==VesperLegacy.Sickle){bool equipped=GetComponent<VesperLegacy>()&&GetComponent<VesperLegacy>().Equip(true);Refresh();return equipped;}bool ok=GetComponent<VesperPlayer>().SelectChain(selected.id=="vesper-chain");Refresh();return ok;}
        if(selected.id=="copperspear"){bool equipped=GetComponent<Aterna.Batava.BatavaArms>()&&GetComponent<Aterna.Batava.BatavaArms>().EquipSpear(true);Refresh();return equipped;}
        if(GetComponent<Aterna.Batava.BatavaArms>())GetComponent<Aterna.Batava.BatavaArms>().Sword(true);
        var item = selected.id == "sword" ? PlayerEquipment.EquippedItem.Sword : (selected.id == "hook"||selected.id=="vesper-chain") ? PlayerEquipment.EquippedItem.GrappleHook : PlayerEquipment.EquippedItem.Gun;
        bool result = equipment.TryEquipFromInventory(item); Refresh(); return result;
    }
    bool Equipped(InventoryCatalog.Entry entry) => GetComponent<VesperPlayer>()?(entry.id==VesperLegacy.Sickle?GetComponent<VesperLegacy>()&&GetComponent<VesperLegacy>().WeaponSelected:entry.id=="vesper-chain"?GetComponent<VesperPlayer>().ChainSelected:entry.id=="sword"&&!GetComponent<VesperPlayer>().ChainSelected&&(!GetComponent<VesperLegacy>()||!GetComponent<VesperLegacy>().WeaponSelected)): entry.id=="copperspear"&&GetComponent<Aterna.Batava.BatavaArms>()&&GetComponent<Aterna.Batava.BatavaArms>().SpearHeld || entry.id == "sword" && equipment.currentItem == PlayerEquipment.EquippedItem.Sword&&(!GetComponent<Aterna.Batava.BatavaArms>()||!GetComponent<Aterna.Batava.BatavaArms>().SpearHeld) ||
        (entry.id == "hook"||entry.id=="vesper-chain") && equipment.currentItem == PlayerEquipment.EquippedItem.GrappleHook || entry.id == "thornshoot" && equipment.currentItem == PlayerEquipment.EquippedItem.Gun;
    void Refresh()
    {
        if(!catalog || !title) return;
        title.text = RootwaysText.Pick("ВЕЩИ И СПОСОБНОСТИ", "INVENTORY & ABILITIES");
        summary.text = RootwaysText.Pick("Здоровье", "Health") + "  " + Mathf.CeilToInt(health.CurrentHealth) + " / " + health.MaxHealth +
            "     ·     " + RootwaysText.Pick("Сосредоточение", "Focus") + "  " + (abilities ? abilities.Focus : 0) + " / 3";
        if(GetComponent<VesperPlayer>())summary.text=RootwaysText.Pick("Веспер · Натиск ","Vesper · Onslaught ")+Mathf.FloorToInt(GetComponent<VesperPlayer>().Power)+" / 100 · HP "+Mathf.CeilToInt(health.CurrentHealth)+" / "+health.MaxHealth;
        if(!GetComponent<VesperPlayer>()&&GetComponent<AramaMastery>())summary.text+="   ·   "+RootwaysText.Pick("Мастерство ","Mastery ")+AramaProgress.MasteryLevel+" · "+AramaProgress.Experience+(AramaProgress.MasteryLevel<3?" / "+(AramaProgress.MasteryLevel==1?20:50):"")+" XP";if(masteryProgress){float from=AramaProgress.MasteryLevel==1?0:20,to=AramaProgress.MasteryLevel==1?20:50;AternaUIStyle.Fill(masteryProgress,AramaProgress.MasteryLevel>=3?1:(AramaProgress.Experience-from)/(to-from),600);}
        footer.text = RootwaysText.Pick("Стрелки: выбор · ENTER: взять в руки · TAB / ESC: закрыть", "Arrows: select · ENTER: equip · TAB / ESC: close");
        if(GetComponent<TrainingStudent>())footer.text=RootwaysText.Pick("Стрелки: выбор · ENTER: взять в руки · TAB / ESC: закрыть","Arrows: select · ENTER: equip · TAB / ESC: close");
        if(GetComponent<AramaMastery>()){footer.text=RootwaysText.Pick("Стрелки: выбор · < / >: страницы · ENTER: снаряжение · TAB / ESC: закрыть","Arrows: select · < / >: pages · ENTER: equipment · TAB / ESC: close");footer.fontSize=16;footer.rectTransform.sizeDelta=new Vector2(1240,70);}
        string[] names = { RootwaysText.Pick("СНАРЯЖЕНИЕ","EQUIPMENT"), RootwaysText.Pick("СПОСОБНОСТИ","ABILITIES"), RootwaysText.Pick("РЕЛИКВИИ","RELICS") };
        cardPage=visible!=null&&selected!=null?Mathf.Max(0,System.Array.IndexOf(visible,selected))/3:0;
        if(pageLabel)pageLabel.text=(cardPage+1)+" / "+Mathf.Max(1,(visible.Length+2)/3);
        for(int i=0;i<3;i++)
        {
            tabLabels[i].text=names[i]; tabs[i].GetComponent<Image>().color=(int)CurrentCategory==i?Color.white:new Color(.65f,.68f,.73f);
            int entryIndex=cardPage*3+i;bool exists=visible!=null && entryIndex<visible.Length; cards[i].gameObject.SetActive(exists); if(!exists)continue;
            var entry=visible[entryIndex]; bool unlocked=InventoryCatalog.Unlocked(entry,gameObject);
            cardLabels[i].text=entry.Name+"\n<size=18>"+(unlocked?(Equipped(entry)?RootwaysText.Pick("В руках","Equipped"):RootwaysText.Pick("Открыто","Unlocked")):RootwaysText.Pick("Не найдено","Locked"))+"</size>";
            cardLabels[i].color=unlocked?cream:new Color(.55f,.59f,.65f);
            cardImages[i].color=entry==selected?Color.white:new Color(.65f,.68f,.73f);
            runes[i].text=entry.icon?"":entry.rune; runes[i].color=unlocked?gold:new Color(.35f,.39f,.45f);
            icons[i].sprite=entry.icon; icons[i].enabled=entry.icon; icons[i].color=unlocked?Color.white:Color.gray;
        }
        if(GetComponent<VesperPlayer>()&&masteryProgress)AternaUIStyle.Fill(masteryProgress,GetComponent<VesperPlayer>().Power/100,600);
        if(selected==null)return;
        bool owned=InventoryCatalog.Unlocked(selected,gameObject);
        detailName.text=selected.Name;
        detailKind.text=names[(int)selected.category]+"   /   "+(owned?RootwaysText.Pick("ОТКРЫТО","UNLOCKED"):RootwaysText.Pick("ЗАКРЫТО","LOCKED"));
        detailText.text=GetComponent<VesperPlayer>()&&selected.id=="sword"?VesperPlayer.Stats+VesperPlayer.BossStats:selected.Description;
        detailState.text=owned?Status(selected):CampaignItemHints.For(selected,gameObject);
        bool structured=GetComponent<VesperPlayer>()&&(selected.category==InventoryCatalog.Category.Equipment||selected.category==InventoryCatalog.Category.Abilities&&(selected.id.StartsWith("vesper-")&&selected.id!="vesper-wall"||selected.id==RelicTechnique.Ink||selected.id==VesperLegacy.Thread));
        if(vesperStats){vesperStats.gameObject.SetActive(structured);if(structured)vesperStats.Show(selected,gameObject);}detailText.gameObject.SetActive(!structured);detailState.gameObject.SetActive(!structured);
        if(!owned&&GetComponent<TrainingStudent>())
        {
            if(selected.id=="hook"||selected.id=="cleave")detailState.text=RootwaysText.Pick("Возьми учебный крюк у стойки: E.","Take the practice hook at the stand: E.");
            if(selected.id=="restore")detailState.text=RootwaysText.Pick("Отдохни у фонаря на дальнем берегу: E.","Rest at the lantern on the far bank: E.");
        }
        action.interactable=owned && selected.category==InventoryCatalog.Category.Equipment && !Equipped(selected);
        actionText.text=selected.category==InventoryCatalog.Category.Equipment?(owned?(Equipped(selected)?RootwaysText.Pick("УЖЕ В РУКАХ","EQUIPPED"):RootwaysText.Pick("ВЫБРАТЬ ПРЕДМЕТ","EQUIP")):RootwaysText.Pick("СНАЧАЛА НАЙДИТЕ ПРЕДМЕТ","FIND THIS ITEM FIRST")):
            owned?RootwaysText.Pick("ДОСТУПНО В ИГРЕ","AVAILABLE IN GAME"):RootwaysText.Pick("ЕЩЁ НЕ ОТКРЫТО","NOT YET UNLOCKED");
    }
    string Status(InventoryCatalog.Entry entry)
    {
        if(entry.id.StartsWith("vesper-")&&entry.category!=InventoryCatalog.Category.Relics){var v=GetComponent<VesperPlayer>();if(!v)return entry.Description;float wait=entry.id=="vesper-pact"?v.PactRemaining:entry.id=="vesper-blades"?v.BladesRemaining:entry.id=="vesper-eclipse"?v.EclipseRemaining:entry.id=="vesper-phase"?v.PhaseRemaining:0;return RootwaysText.Pick("Натиск ","Onslaught ")+Mathf.FloorToInt(v.Power)+" / 100 · "+(wait>0?RootwaysText.Pick("Откат ","Cooldown ")+Mathf.CeilToInt(wait)+"s":RootwaysText.Pick("Готово","Ready"));}
        if(GetComponent<VesperPlayer>()&&entry.id=="restore")return RootwaysText.Pick("Q · Лечение 25 HP · Цена 2 · Откат 12 с","Q · Restore 25 HP · Cost 2 · Cooldown 12 s")+"\n"+Readiness(true);if(GetComponent<VesperPlayer>()&&entry.id=="livingmoss")return RootwaysText.Pick("Q · Личное лечение 25 HP","Q · Personal restoration: 25 HP");if(GetComponent<VesperPlayer>()&&entry.id=="sword")return RootwaysText.Pick("ЛКМ · Комбо 420 → 650 → 1100","LMB · Combo 420 → 650 → 1100");if(entry.id=="cleave")return RootwaysText.Pick("R · Урон 150% · Цена 1 · Откат 3 с", "R · Damage 150% · Cost 1 · Cooldown 3 s")+"\n"+Readiness(false);
        if(entry.id=="restore")return (GetComponent<AramaMastery>()&&AramaProgress.MasteryLevel>=3?RootwaysText.Pick("Q · Лечение 3 HP · Цена 2 · Откат 12 с","Q · Restore 3 HP · Cost 2 · Cooldown 12 s"):RootwaysText.Pick("Q · Лечение 2 HP · Цена 2 · Откат 12 с", "Q · Restore 2 HP · Cost 2 · Cooldown 12 s"))+"\n"+Readiness(true);
        if(entry.id=="city.dial-pulse")return RootwaysText.Pick("G · Цена 1 · Откат 8 с","G · Cost 1 · Cooldown 8 s")+"\n"+(GetComponent<SecondHand>()&&GetComponent<SecondHand>().Remaining>0?Mathf.CeilToInt(GetComponent<SecondHand>().Remaining)+"s":RootwaysText.Pick("Готово","Ready"));if(entry.id=="rootdash")return AramaProgress.Has("city.silver-thread")?RootwaysText.Pick("Left Ctrl · Откат 0.85 с · Без неуязвимости","Left Ctrl · 0.85 s cooldown · No invulnerability"):RootwaysText.Pick("Left Ctrl · Откат 1.2 с · Без неуязвимости","Left Ctrl · 1.2 s cooldown · No invulnerability");if(entry.id=="sprout")return RootwaysText.Pick("Space в воздухе · Один раз до приземления","Space in midair · Once per landing");if(entry.id=="livingmoss")return RootwaysText.Pick("Изученное Q восстанавливает 3 HP","Learned Q restores 3 HP");if(entry.id=="rootstep")return RootwaysText.Pick("SHIFT возле отмеченных корней", "SHIFT beside marked roots");
        if(entry.id=="copperspear")return RootwaysText.Pick("ЛКМ · Дальний выпад · R · Усиленный выпад", "LMB · Long thrust · R · Heavy thrust");
        if(entry.id=="sword")return RootwaysText.Pick("ЛКМ · Урон: ", "LMB · Damage: ")+GetComponent<PlayerCombat>().Damage;
        return RootwaysText.Pick("Эффект действует, пока предмет найден.", "This effect remains active once discovered.");
    }
    string Readiness(bool healing)
    {
        float remaining=healing?abilities.HealRemaining:abilities.HeavyRemaining;
        if(remaining>0)return RootwaysText.Pick("Готовность через ","Ready in ")+Mathf.CeilToInt(remaining)+RootwaysText.Pick(" с"," s");
        if(abilities.Focus<(healing?2:1))return RootwaysText.Pick("Недостаточно сосредоточения","Not enough focus");
        if(healing&&health.CurrentHealth>=health.MaxHealth)return RootwaysText.Pick("Здоровье полностью восстановлено","Health is already full");
        if(!healing&&!control.IsGrounded)return RootwaysText.Pick("Для удара нужна опора","Requires solid footing");
        return RootwaysText.Pick("Готово к применению","Ready to use");
    }
    void RefreshHotbar()
    {
        if(!hotbar)return;if(DifficultyRules.IsCampaign&&DifficultyRules.Selected!=GameDifficulty.Easy){hotbar.transform.parent.gameObject.SetActive(false);return;}
        if(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name=="Traning"){hotbar.transform.parent.gameObject.SetActive(false);return;}
        var vesper=GetComponent<VesperPlayer>();if(vesper){hotbar.transform.parent.gameObject.SetActive(!CampaignCinematic.Active&&!open&&Time.timeScale>0&&!health.IsDead);hotbar.text=RootwaysText.Pick(vesper.ChainSelected?"ЛКМ Цепь · 1 Глефа":"ЛКМ Глефа · 2 Цепь",vesper.ChainSelected?"LMB Chain · 1 Glaive":"LMB Glaive · 2 Chain")+RootwaysText.Pick(" · Q Договор · R Серпы · Ctrl Натиск · F Затмение · ПКМ Блок · TAB Вещи"," · Q Pact · R Crescents · Ctrl Charge · F Eclipse · RMB Guard · TAB Items");return;}
        hotbar.transform.parent.gameObject.SetActive(!CampaignCinematic.Active&&!open && Time.timeScale>0 && health && !health.IsDead);
        string slot(int key,string ru,string en,bool unlocked,PlayerEquipment.EquippedItem item) => "<color="+(unlocked?(equipment.currentItem==item&&(item!=PlayerEquipment.EquippedItem.Sword||!GetComponent<Aterna.Batava.BatavaArms>()||!GetComponent<Aterna.Batava.BatavaArms>().SpearHeld)?"#EFC267":"#CCDCCF"):"#68727D")+">"+key+" "+RootwaysText.Pick(ru,en)+"</color>";
        var parts=new System.Collections.Generic.List<string>{slot(1,"Меч","Sword",true,PlayerEquipment.EquippedItem.Sword)};
        if(equipment.hasGrappleHook)parts.Add(slot(2,"Крюк","Hook",true,PlayerEquipment.EquippedItem.GrappleHook));
        if(equipment.hasGun)parts.Add(slot(3,"Побег","Thornshoot",true,PlayerEquipment.EquippedItem.Gun));
        var arms=GetComponent<Aterna.Batava.BatavaArms>();if(arms&&Aterna.Batava.BatavaProgress.Current.spear)parts.Add(RootwaysText.Pick("4 Копьё","4 Spear"));
        if(abilities&&abilities.HealUnlocked)parts.Add("Q "+(abilities.HealRemaining>0?Mathf.CeilToInt(abilities.HealRemaining)+"s":RootwaysText.Pick("Лечение (2)","Restore (2)")));
        if(abilities&&abilities.HeavyUnlocked)parts.Add("R "+(abilities.HeavyRemaining>0?Mathf.CeilToInt(abilities.HeavyRemaining)+"s":RootwaysText.Pick("Размах (1)","Cleave (1)")));
        if(AramaProgress.Has("city.dial-pulse"))parts.Add(RootwaysText.Pick("G Секунда","G Second Hand"));
        parts.Add(RootwaysText.Pick("ПКМ Блок","RMB Guard"));parts.Add(RootwaysText.Pick("TAB Вещи","TAB Items"));if(GetComponent<AramaRootStep>()||arms||GetComponent<SecondHand>())parts.Add(RootwaysText.Pick("M Карта","M Map"));hotbar.text=string.Join(" · ",parts);

    }
    void Build()
    {
        canvasObject=new GameObject("Inventory and abilities UI");var canvas=canvasObject.AddComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=180;
        var scaler=canvasObject.AddComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1920,1080);scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;canvasObject.AddComponent<GraphicRaycaster>();
        var hot=Box(canvasObject.transform,"Ability hotbar",Vector2.zero,new Vector2(1200,64),new Color(.025f,.045f,.07f,.92f));AternaUIStyle.Frame(hot,panelSprite,5);var hr=hot.rectTransform;hr.anchorMin=hr.anchorMax=new Vector2(.5f,0);hr.anchoredPosition=new Vector2(0,45);hotbar=Text(hot.transform,Vector2.zero,new Vector2(1170,52),20);hotbar.enableAutoSizing=true;hotbar.fontSizeMin=16;hotbar.fontSizeMax=20;
        panel=new GameObject("Inventory panel",typeof(RectTransform));panel.transform.SetParent(canvasObject.transform,false);var full=panel.GetComponent<RectTransform>();full.anchorMin=Vector2.zero;full.anchorMax=Vector2.one;full.offsetMin=full.offsetMax=Vector2.zero;panel.AddComponent<Image>().color=new Color(.015f,.025f,.04f,.93f);
        var frame=Box(panel.transform,"Inventory frame",Vector2.zero,new Vector2(1380,820),Color.white);if(panelSprite){frame.sprite=panelSprite;frame.type=Image.Type.Sliced;frame.pixelsPerUnitMultiplier=2.2f;}
        title=Text(frame.transform,new Vector2(0,340),new Vector2(1230,65),36);summary=Text(frame.transform,new Vector2(0,275),new Vector2(1200,45),24);footer=Text(frame.transform,new Vector2(0,-365),new Vector2(1240,55),18);
        if(!GetComponent<VesperPlayer>())masteryProgress=AternaUIStyle.Meter(frame.transform,"Mastery progress",new Vector2(0,240),new Vector2(600,4),AternaUIStyle.Focus);
        tabs=new Button[3];tabLabels=new TMP_Text[3];cards=new Button[3];cardLabels=new TMP_Text[3];runes=new TMP_Text[3];cardImages=new Image[3];icons=new Image[3];
        for(int i=0;i<3;i++)
        {
            int index=i;tabs[i]=Button(frame.transform,"Category "+i,new Vector2((i-1)*430,200),new Vector2(410,58),out tabLabels[i]);tabs[i].onClick.AddListener(()=>SelectCategory((InventoryCatalog.Category)index));
            cards[i]=Button(frame.transform,"Item card "+i,new Vector2(-335,65-i*145),new Vector2(600,128),out cardLabels[i]);cardImages[i]=cards[i].GetComponent<Image>();cardLabels[i].rectTransform.anchoredPosition=new Vector2(55,0);cardLabels[i].rectTransform.sizeDelta=new Vector2(445,100);cardLabels[i].fontSize=25;cardLabels[i].alignment=TextAlignmentOptions.MidlineLeft;
            runes[i]=Text(cards[i].transform,new Vector2(-242,0),new Vector2(92,90),30);icons[i]=Box(cards[i].transform,"Item icon",new Vector2(-242,0),new Vector2(75,75),Color.white);icons[i].preserveAspect=true;icons[i].raycastTarget=false;
            cards[i].onClick.AddListener(()=>{int entryIndex=cardPage*3+index;if(visible!=null&&entryIndex<visible.Length){selected=visible[entryIndex];Refresh();}});
        }
        var detail=Box(frame.transform,"Item details",new Vector2(330,-45),new Vector2(600,440),new Color(.025f,.045f,.075f,.96f));
        AternaUIStyle.Frame(detail,panelSprite,4);
        detailName=Text(detail.transform,new Vector2(0,160),new Vector2(530,70),31);detailKind=Text(detail.transform,new Vector2(0,100),new Vector2(530,40),19);detailKind.color=teal;
        detailText=Text(detail.transform,new Vector2(0,0),new Vector2(520,135),24);detailText.alignment=TextAlignmentOptions.TopLeft;detailText.enableAutoSizing=true;detailText.fontSizeMin=18;detailText.fontSizeMax=24;
        detailState=Text(detail.transform,new Vector2(0,-105),new Vector2(520,70),21);detailState.color=gold;
        var statsRoot=new GameObject("Vesper statistics",typeof(RectTransform));statsRoot.transform.SetParent(detail.transform,false);statsRoot.GetComponent<RectTransform>().sizeDelta=new Vector2(540,260);vesperStats=statsRoot.AddComponent<VesperInventoryStats>();statsRoot.SetActive(false);
        action=Button(frame.transform,"Equip selected",new Vector2(330,-280),new Vector2(570,60),out actionText);if(buttonSprite){var image=action.GetComponent<Image>();image.sprite=buttonSprite;image.type=Image.Type.Sliced;image.pixelsPerUnitMultiplier=5;image.color=Color.white;}action.onClick.AddListener(()=>EquipSelected());
        pageLabel=Text(frame.transform,new Vector2(-335,-310),new Vector2(250,40),20);
        panel.SetActive(false);
        TMP_Text previousText,nextText;
        var previousPage=Button(frame.transform,"Previous ability page",new Vector2(-580,-310),new Vector2(110,40),out previousText);previousText.text="<";previousText.fontSize=18;previousPage.onClick.AddListener(()=>ChangePage(-1));
        var nextPage=Button(frame.transform,"Next ability page",new Vector2(-90,-310),new Vector2(110,40),out nextText);nextText.text=">";nextText.fontSize=18;nextPage.onClick.AddListener(()=>ChangePage(1));
    }
    public void ChangePage(int delta){if(visible==null||visible.Length==0)return;int pages=(visible.Length+2)/3;int page=(cardPage+delta+pages)%pages;selected=visible[page*3];Refresh();}
    Image Box(Transform parent,string name,Vector2 position,Vector2 size,Color color)
    {
        var go=new GameObject(name,typeof(RectTransform));go.transform.SetParent(parent,false);var rect=go.GetComponent<RectTransform>();rect.anchorMin=rect.anchorMax=new Vector2(.5f,.5f);rect.anchoredPosition=position;rect.sizeDelta=size;var image=go.AddComponent<Image>();image.color=color;return image;
    }
    TMP_Text Text(Transform parent,Vector2 position,Vector2 size,int fontSize)
    {
        var go=new GameObject("Label",typeof(RectTransform));go.transform.SetParent(parent,false);var rect=go.GetComponent<RectTransform>();rect.anchorMin=rect.anchorMax=new Vector2(.5f,.5f);rect.anchoredPosition=position;rect.sizeDelta=size;var text=go.AddComponent<TextMeshProUGUI>();text.font=font;text.fontSize=fontSize;text.color=cream;text.alignment=TextAlignmentOptions.Center;text.enableWordWrapping=true;text.raycastTarget=false;return text;
    }
    Button Button(Transform parent,string name,Vector2 position,Vector2 size,out TMP_Text label)
    {
        var image=Box(parent,name,position,size,AternaUIStyle.Ink);AternaUIStyle.Frame(image,name.StartsWith("Item card")?panelSprite:buttonSprite,5);var button=image.gameObject.AddComponent<Button>();image.raycastTarget=true;var colors=button.colors;colors.highlightedColor=new Color(1,.94f,.77f);colors.pressedColor=new Color(.65f,.8f,.75f);colors.disabledColor=new Color(.5f,.5f,.5f);button.colors=colors;label=Text(image.transform,Vector2.zero,size-Vector2.one*14,24);return button;
    }
    void OnDestroy(){Close();if(canvasObject)Destroy(canvasObject);if(instance==this)instance=null;}
}





