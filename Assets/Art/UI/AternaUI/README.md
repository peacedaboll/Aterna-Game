# Aterna UI — установленный интерфейс

В существующих сценах установлены общие изображения Aterna_Button и Aterna_Panel:

- Menu: SettingsMenu, ConfirmationPanel и основные кнопки меню.
- Traning и Arama: PauseCanvas/PauseMenuPanel, ConfirmExitPanel и TabCanvasPlayer/PlayerPanel.

Новые сцены не создавались. RU/EN используют одинаковые PNG; надписи отрисовываются отдельно через TMP. SettingsButton в паузе открывает общий SharedSettingsPanel.prefab, используемый также в Menu. Закрытие панели возвращает в паузу.

## Масштабирование и качество

Canvas работают в Screen Space Overlay, CanvasScaler — Scale With Screen Size, reference 1600×900, Expand. AternaPanelFitter сохраняет пропорции всей панели и отступ от краёв при смене разрешения. Image.Type.Sliced сохраняет углы и рамку. Под панелью есть непрозрачная подложка, чтобы текст игрового мира не просвечивал сквозь меню.

AternaUI SDF.asset создан из имеющегося LiberationSans.ttf: SDF, 64 pt, padding 8, atlas 2048, dynamic multi atlas. Все строки RU/EN предварительно добавлены в атлас. Текст не запечён в изображения. Для кнопок используется Color Tint; старые Sprite Swap с русскими надписями удалены из рабочих компонентов.

## Локализация и настройки

Рабочий словарь — Assets/Scripts/Settings/AternaLocalization.cs. LocalizedText хранит ключ и обновляет TMP или старый Text при смене языка. Динамические сведения о здоровье/снаряжении в окне персонажа переводятся PlayerHUD и AternaEquipmentView. Статусы предметов берутся из PlayerEquipment.

В Menu, Traning и Arama НАЗАД/ESC после любого изменения открывает подтверждение, даже при минимальном движении громкости. ДА сохраняет; НЕТ откатывает изменения и закрывает; ОТМЕНА возвращает к редактированию. До подтверждения доступен предпросмотр всех настроек; он не меняет сохранённые GameSettings.Current/PlayerPrefs. В уровне возврат из настроек оставляет игру на паузе.

Рабочая панель — SharedSettingsPanel.prefab, общий диалог — SettingsConfirmation.prefab. AternaPauseSettingsInstaller и AternaLocalizationInstaller подключают контекст возврата и callbacks к существующим сценам. AternaLocalization содержит строки всех текущих экранов и динамических уведомлений; новые строки следует добавлять ключами, а не записывать напрямую в TMP.text. PlayerHUD.ShowLocalizedNotification принимает ключ словаря.

Game Over оформлен общей синей панелью с бронзовой рамкой. Тексты заголовка, описания и двух кнопок переводятся; «Попробовать снова» перезапускает текущую сцену, «Главное меню» загружает Menu. CanvasScaler/подгонка рамки поддерживают разные пропорции окна. GameExit закрывает приложение в сборке и завершает Play Mode в редакторе.

Текущий отчёт: docs/art/ui-confirmation-localization/validation.md. Предыдущие отчёты ui-integration и ui-shared-settings описывают прошлые этапы.
AternaUIReview находится только в Editor и синхронизирует выбранное игровое разрешение с Game View в Play Mode. Проверки и временные локальные команды используют Temp/UIIntegration; в обычную сборку редакторский код не попадает. Текущая проверка подтверждений/локализации — AternaConfirmationChecks: только Editor/Development Build, по явному флагу -aterna-confirmation-checks <output-directory>. В обычной игре она не запускается; release build её не содержит.

## Повторная установка и проверка

Tools > Aterna > Install scene UI повторно применяет оформление к трём сохранённым сценам. Перед запуском нужно сохранить текущую сцену. Скрипт не заменяет геометрию уровней.

Результаты текущей проверки: docs/art/ui-confirmation-localization/validation.md. Старые RU/EN-префабы в Assets/Prefabs/UI/Aterna — визуальные образцы первоначального набора; рабочая локализация выполняется в сценах без переключения префабов. labels.ru.json / labels.en.json также остаются исходными образцами, рабочий источник строк — AternaLocalization.cs.