using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using TMPro;
using Aterna.Arama;

[InitializeOnLoad]
public static class InventoryInstaller
{
    const string CatalogPath = "Assets/Resources/Inventory/PlayerInventory.asset";
    static InventoryInstaller()
    {
        EditorApplication.update += () => {
            if(EditorApplication.isCompiling || EditorApplication.isPlayingOrWillChangePlaymode || !File.Exists("Temp/inventory-install.request")) return;
            File.Delete("Temp/inventory-install.request");
            try { Install(); File.WriteAllText("Temp/inventory-install.result","PASS"); }
            catch(Exception e) { File.WriteAllText("Temp/inventory-install.result",e.ToString()); Debug.LogException(e); }
        };
    }
    [MenuItem("Tools/Aterna/Install Inventory and Abilities")]
    public static void Install()
    {
        if(EditorSceneManager.GetActiveScene().isDirty) throw new Exception("Save scene edits before installing inventory.");
        var setup=EditorSceneManager.GetSceneManagerSetup();
        try {
            foreach(string name in new[]{"Arama","Traning"}) {
                var scene=EditorSceneManager.OpenScene("Assets/Scenes/"+name+".unity");
                Configure(UnityEngine.Object.FindObjectOfType<PlayerController>().gameObject);
                var old=GameObject.Find("TabCanvasPlayer"); if(old) old.SetActive(false);
                EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
            }
            AssetDatabase.SaveAssets();
        } finally { EditorSceneManager.RestoreSceneManagerSetup(setup); }
    }
    public static void Configure(GameObject player)
    {
        if(!player.GetComponent<PlayerAbilities>())player.AddComponent<PlayerAbilities>();
        var view=player.GetComponent<InventoryUI>();if(!view)view=player.AddComponent<InventoryUI>();
        view.catalog=Catalog();view.font=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Art/UI/AternaUI/AternaUI SDF.asset");
        view.panelSprite=AssetDatabase.LoadAllAssetsAtPath("Assets/Art/UI/AternaUI/Aterna_Panel.png").OfType<Sprite>().First();
        view.buttonSprite=AssetDatabase.LoadAllAssetsAtPath("Assets/Art/UI/AternaUI/Aterna_Button.png").OfType<Sprite>().First();
        string letters=string.Concat(view.catalog.entries.Select(e=>e.russianName+e.russianDescription+e.russianHint))+"СосредоточениеВЕЩИСПОСОБНОСТИРЕЛИКВИИ";
        view.font.TryAddCharacters(letters,out string missing);EditorUtility.SetDirty(view.font);
        PlayerAnimationInstaller.Configure(player);
    }
    static InventoryCatalog Catalog()
    {
        var catalog=AssetDatabase.LoadAssetAtPath<InventoryCatalog>(CatalogPath);if(catalog)return catalog;
        Directory.CreateDirectory("Assets/Resources/Inventory");AssetDatabase.Refresh();
        catalog=ScriptableObject.CreateInstance<InventoryCatalog>();
        var gear=InventoryCatalog.Category.Equipment;var skill=InventoryCatalog.Category.Abilities;var relic=InventoryCatalog.Category.Relics;
        catalog.entries=new[]{
            Entry("sword",gear,"1","Меч странницы","Wanderer's sword","Обычная атака возвращает 1 сосредоточение при попадании по врагу. Сосредоточение питает активные способности.","A successful basic sword attack restores 1 focus. Focus powers active abilities.","Доступен с начала пути.","Available from the start."),
            Entry("hook",gear,"2","Крюк","Grapple hook","2 — выбрать. ЛКМ по доступному якорю — зацепиться. Пробел или повторный клик — отпустить. Сплошные стены перекрывают зацеп.","2 — equip. LMB at an available anchor — grapple. Space or another click — release. Solid walls block the hook.","Найдите крюк в лесной роще Arama.","Find the hook in Arama's relic grove."),
            Entry("thornshoot",gear,"3","Терновый побег","Thornshoot","3 — выбрать. ЛКМ — выпустить шип. Заряды постепенно отрастают. Сердцевина увеличивает запас до четырёх, но замедляет рост.","3 — equip. LMB — fire a thorn. Charges regrow over time. The Seed Core raises capacity to four but slows regrowth.","Исследуйте тайник под разрушающимся мостом.","Explore the cache beneath the crumbling bridge."),
            Entry("cleave",skill,"R","Терновый удар","Thorn cleave","Тяжёлый удар мечом: 150% обычного урона. Нужна земля под ногами. Во время замаха нельзя двигаться; попадание врага прерывает удар. Не возвращает сосредоточение.","A heavy sword strike for 150% basic damage. Requires solid footing. Movement stops during the windup; taking damage interrupts it. Does not restore focus.","Откроется после получения крюка.","Unlocked when you acquire the hook."),
            Entry("restore",skill,"Q","Живой мох","Living moss","Восстанавливает 2 здоровья после короткой подготовки. Стоит 2 сосредоточения. Получение урона прерывает лечение; потраченное сосредоточение не возвращается.","Restores 2 health after a short channel. Costs 2 focus. Taking damage interrupts healing; spent focus is not refunded.","Поговорите с Хранителем фонаря в западной роще.","Speak to the Lantern Keeper in the western grove."),
            Entry("rootstep",skill,"SHIFT","Корневой шаг","Rootstep","Проход сквозь отмеченные светящиеся корни. Работает только у корневых печатей, не расходует сосредоточение и не даёт боевой неуязвимости.","Step through marked glowing roots. Works only beside root seals, costs no focus and grants no combat invulnerability.","Одолейте подбосса Arama.","Defeat Arama's Regent."),
            Entry(RootReward.MossHeart,relic,"+2","Сердце мха","Moss Heart","Постоянно увеличивает максимальное здоровье на 2 в Arama. Не занимает слот и действует после загрузки сохранения.","Permanently adds 2 maximum health in Arama. Uses no slot and survives reloading.","Вернитесь с Корневым шагом в верхние западные руины.","Return to the upper western ruins with Rootstep."),
            Entry(RootReward.SeedCore,relic,"+1","Сердцевина","Seed Core","Добавляет четвёртый заряд Тернового побега. Восстановление одного заряда занимает 2,5 секунды вместо 2.","Adds a fourth Thornshoot charge. Each charge regrows in 2.5 seconds instead of 2.","Поднимитесь к тайному алтарю под старым мостом.","Climb to the hidden altar beneath the old bridge."),
            Entry(AramaProgress.Seal,relic,"+10","Печать Регента","Regent's seal","Постоянно усиливает обычный удар мечом на 10 урона в Arama. Терновый удар также получает это усиление.","Permanently adds 10 basic sword damage in Arama. Thorn cleave benefits from this upgrade too.","Исследуйте верхний путь восточнее арены после победы.","Explore the upper trail east of the arena after victory.")
        };
        catalog.entries.Single(e=>e.id=="hook").icon=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Images/Grapple.png");
        AssetDatabase.CreateAsset(catalog,CatalogPath);EditorUtility.SetDirty(catalog);return catalog;
    }
    static InventoryCatalog.Entry Entry(string id,InventoryCatalog.Category category,string rune,string ru,string en,string ruDescription,string enDescription,string ruHint,string enHint)
    {
        return new InventoryCatalog.Entry{id=id,category=category,rune=rune,russianName=ru,englishName=en,russianDescription=ruDescription,englishDescription=enDescription,russianHint=ruHint,englishHint=enHint};
    }
}
