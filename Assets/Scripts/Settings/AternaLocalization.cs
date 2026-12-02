using System.Collections.Generic;
using UnityEngine;

public static class AternaLocalization
{
    private static readonly Dictionary<string, string[]> Words = new Dictionary<string, string[]>
    {
        {"menu.start", new[]{"ИГРАТЬ", "PLAY"}},
        {"menu.character_change", new[]{"СМЕНИТЬ ПЕРСОНАЖА", "CHANGE CHARACTER"}},
        {"boss.vesper", new[]{"ВЕСПЕР · БЕЗМОЛВНЫЙ КЛИНОК", "VESPER · THE SILENT BLADE"}},
        {"boss.warden", new[]{"СМОТРИТЕЛЬ ШЛЮЗА", "SLUICE WARDEN"}},
        {"vesper.intro", new[]{"Ты нашёл тишину под колоколами.\nДокажи, что умеешь слушать клинок.", "You found silence beneath the bells.\nProve you can hear a blade."}},
        {"vesper.mercy", new[]{"Клинок замолк.\nМоя жизнь: твой выбор.", "The blade falls silent.\nMy life is your choice."}},
        {"vesper.challenge", new[]{"ВСТУПИТЬ В БОЙ", "ACCEPT DUEL"}},
        {"vesper.leave", new[]{"ОТОЙТИ", "LEAVE"}},
        {"vesper.spare", new[]{"ПОЩАДИТЬ", "SPARE"}},
        {"vesper.execute", new[]{"ДОБИТЬ", "EXECUTE"}},
        {"menu.settings", new[]{"НАСТРОЙКИ", "SETTINGS"}},
        {"menu.exit", new[]{"ВЫХОД", "QUIT GAME"}},
        {"exit.confirm", new[]{"Выйти из игры?", "Quit the game?"}},
        {"exit.yes", new[]{"ВЫЙТИ", "QUIT"}},
        {"settings.title", new[]{"НАСТРОЙКИ", "SETTINGS"}},
        {"settings.resolution", new[]{"Разрешение", "Resolution"}},
        {"settings.windowed", new[]{"Оконный режим", "Windowed mode"}},
        {"settings.volume", new[]{"Громкость", "Volume"}},
        {"settings.language", new[]{"Язык", "Language"}},
        {"settings.back", new[]{"НАЗАД", "BACK"}},
        {"settings.confirm", new[]{"Сохранить изменения настроек?", "Save changes to settings?"}},
        {"settings.reset_only", new[]{"СБРОСИТЬ НАСТРОЙКИ", "RESET SETTINGS"}},
        {"settings.clear", new[]{"УДАЛИТЬ ПРОГРЕСС", "DELETE PROGRESS"}},
        {"settings.clear_info", new[]{"Прогресс и настройки сбрасываются отдельно", "Campaign progress and settings reset separately"}},
        {"settings.cleared", new[]{"Прогресс удалён", "Campaign progress deleted"}},
        {"yes", new[]{"ДА", "YES"}}, {"no", new[]{"НЕТ", "NO"}},
        {"pause.title", new[]{"ПАУЗА", "PAUSED"}},
        {"pause.resume", new[]{"ПРОДОЛЖИТЬ", "RESUME"}},
        {"pause.main", new[]{"ГЛАВНОЕ МЕНЮ", "MAIN MENU"}},
        {"pause.quit", new[]{"ВЫЙТИ ИЗ ИГРЫ", "QUIT GAME"}},
        {"pause.confirm", new[]{"Вернуться в главное меню?", "Return to the main menu?"}},
        {"character.title", new[]{"ПЕРСОНАЖ", "CHARACTER"}},
        {"character.close", new[]{"TAB: закрыть", "TAB: close"}},
        {"character.summary", new[]{"СОСТОЯНИЕ\n\nЗдоровье: {0} / {1}\n\nУПРАВЛЕНИЕ\n\nA / D: движение\nПробел: прыжок\nЛКМ: атака\n1: меч\n2: крюк\n3: Терновый побег\nESC: пауза", "STATUS\n\nHealth: {0} / {1}\n\nCONTROLS\n\nA / D: move\nSpace: jump\nLMB: attack\n1: sword\n2: grapple\n3: thornshoot\nESC: pause"}},
        {"character.inventory", new[]{"ИНВЕНТАРЬ", "INVENTORY"}},
        {"character.abilities", new[]{"СПОСОБНОСТИ", "ABILITIES"}},
        {"character.ability.none", new[]{"Пока нет выбранных способностей.", "No abilities selected yet."}},
        {"character.item.seal", new[]{"Печать охотника: урон меча +10", "Hunter's Seal: sword damage +10"}},
        {"equipment.title", new[]{"СНАРЯЖЕНИЕ", "EQUIPMENT"}},
        {"equipment.sword", new[]{"Меч", "Sword"}},
        {"equipment.hook", new[]{"Крюк", "Grapple"}},
        {"equipment.gun", new[]{"Терновый побег", "Thornshoot"}},
        {"equipment.available", new[]{"Доступно", "Available"}},
        {"equipment.locked", new[]{"Не найдено", "Not found"}},
        {"equipment.current", new[]{"В руках: {0}", "Equipped: {0}"}},
        {"cancel", new[]{"ОТМЕНА", "CANCEL"}},
        {"gameover.title", new[]{"ПОРАЖЕНИЕ", "GAME OVER"}},
        {"gameover.message", new[]{"Вы погибли.\nПопробовать снова?", "You died.\nTry again?"}},
        {"gameover.restart", new[]{"ПОПРОБОВАТЬ СНОВА", "TRY AGAIN"}},
        {"gameover.menu", new[]{"ГЛАВНОЕ МЕНЮ", "MAIN MENU"}},
        {"training.intro", new[]{"A / D: движение\nПробел: прыжок\nЛКМ: атака мечом\n\nВыполни испытания, чтобы продолжить путь.\nL: пропустить обучение", "A / D: move\nSpace: jump\nLMB: sword attack\n\nComplete the trials to continue your journey.\nL: skip training"}},
        {"training.practice", new[]{"ОБУЧЕНИЕ\nTAB: сведения о персонаже\nL: пропустить обучение", "TRAINING\nTAB: character details\nL: skip training"}},
        {"training.complete", new[]{"ИСПЫТАНИЕ ПРОЙДЕНО!\n\nЗагрузка карты…", "TRIAL COMPLETE!\n\nLoading the map…"}},
        {"training.objective", new[]{"Уничтожьте всех врагов: {0}/{1}", "Defeat all enemies: {0}/{1}"}},
        {"training.objective_done", new[]{"Задание выполнено!", "Objective complete!"}},
        {"notification.hook", new[]{"Получен крюк!\n2: выбрать · ЛКМ: зацеп · Пробел: отпустить", "Grapple acquired!\n2: equip · LMB: attach · Space: release"}},
        {"notification.gun", new[]{"Получен Терновый побег!\n3: выбрать · ЛКМ: выпустить шип", "Thornshoot acquired!\n3: equip · LMB: fire a thorn"}},
        {"loading.countdown", new[]{"Загрузка уровня через: {0}", "Loading level in: {0}"}},
        {"loading.wait", new[]{"Загрузка…", "Loading…"}},
        {"loading.error", new[]{"Ошибка загрузки уровня", "Could not load the level"}}
        ,{"choice.title", new[]{"ВЫБЕРИ ПЕРСОНАЖА", "CHOOSE YOUR CHARACTER"}}
        ,{"map.arama", new[]{"АРАМА", "ARAMA"}}
        ,{"map.batava", new[]{"БАТАВА", "BATAVA"}}
        ,{"map.ctown", new[]{"СИТАУН", "CTOWN"}}
        ,{"character.name", new[]{"Имя:", "Name:"}}
        ,{"hint.grapple", new[]{"2 / ЛКМ / ПРОБЕЛ", "2 / LMB / SPACE"}}
        ,{"briar.charges", new[]{"Терновый побег  {0} / {1}", "Thornshoot  {0} / {1}"}}
        ,{"arama.boss", new[]{"МОР’ГРАТ, ПОЖИРАТЕЛЬ КОРНЕЙ", "MOR’GRATH, ROOT DEVOURER"}}
        ,{"arama.boss_victory", new[]{"МОР’ГРАТ ПОВЕРЖЕН", "MOR’GRATH DEFEATED"}}
        ,{"arama.boss_victory_body", new[]{"Проход открыт.\nМожно идти дальше или вернуться в меню.", "The passage is open.\nKeep going or return to the menu."}}
        ,{"arama.continue", new[]{"ПРОДОЛЖИТЬ ПУТЬ", "CONTINUE EXPLORING"}}
        ,{"arama.save_menu", new[]{"В ГЛАВНОЕ МЕНЮ", "MAIN MENU"}}
        ,{"arama.level_victory", new[]{"АРАМА ПРОЙДЕНА", "ARAMA COMPLETE"}}
        ,{"arama.level_victory_body", new[]{"Прогресс сохранён.", "Progress saved."}}
        ,{"arama.map", new[]{"НА КАРТУ", "WORLD MAP"}}
        ,{"arama.completed", new[]{"ПРОЙДЕН", "COMPLETED"}}
        ,{"arama.already", new[]{"УРОВЕНЬ ПРОЙДЕН!", "LEVEL COMPLETED!"}}
        ,{"arama.already_body", new[]{"Арама уже пройдена.\nНачать заново можно после очистки кэша в настройках.", "Arama is complete.\nClear the cache in settings to start again."}}
        ,{"arama.exit_hint", new[]{"ПОКИНУТЬ УРОВЕНЬ [E]", "LEAVE LEVEL [E]"}}
        ,{"arama.fork_hint", new[]{"Верхний путь: обход шипов\nНижний путь: к сердцу леса", "Upper path: avoid the thorns\nLower path: reach the forest heart"}}
        ,{"arama.seal", new[]{"Меч улучшен. Урон +10.", "Sword upgraded. Damage +10."}}
        ,{"arama.seal_inventory", new[]{"Улучшение меча: урон +10", "Sword upgrade: damage +10"}}
        ,{"ok", new[]{"ПОНЯТНО", "OK"}}
    };
    public static string Get(string key) => Get(key, GameSettings.RuntimeLanguage);
    public static string Get(string key, GameLanguage language) => (Words.TryGetValue(key, out var values) ? values[(int)language == 1 ? 1: 0]: key).Replace(" — ",": ").Replace("—",":");
    public static string Format(string key, params object[] values) => string.Format(Get(key), values);
    public static IEnumerable<string> AllStrings { get { foreach (var pair in Words) foreach (var word in pair.Value) yield return word; } }
}



