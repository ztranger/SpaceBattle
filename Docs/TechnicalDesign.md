# Star Draft — Technical Design (Архитектура)

> Версия: 0.1. Дата: 2026-12-12.
> Движок: **Unity 6000.3.21f1 (Unity 6.3)**, рендер — **URP 17.3**, ввод — **Input System 1.20**.
> Платформы: **Android, iOS, WebGL**.

---

## 1. Цели архитектуры

1. **Детерминированное ядро без зависимости от UnityEngine.** Логика боя/драфта/матча —
   чистый C#. Это даёт: модульные тесты, воспроизводимость, переиспользование на сервере
   (будущий серверный PvP), одинаковый результат на всех платформах.
2. **Разделение «логика / данные / представление».** Логика не знает о UI и наоборот;
   данные баланса вынесены в ScriptableObject и правятся дизайнером без кода.
3. **Масштабируемость.** Новые корабли, режимы, экраны добавляются без переписывания ядра.
4. **Готовность к сервисам.** Чёткие точки интеграции рекламы, IAP, аналитики, облачных
   сейвов за интерфейсами (на старте — заглушки).

---

## 2. Слои и сборки (Assembly Definitions)

Каждый слой — отдельная сборка (`.asmdef`). Зависимости идут только «вниз».

```
SpaceBattle.Game   (MonoBehaviour, bootstrap, склейка)      ─┐
      │ depends on                                           │
SpaceBattle.Meta   (профиль, экономика, сейвы)               │  UnityEngine
      │                                                      │
SpaceBattle.Data   (ScriptableObject: корабли, баланс)      ─┘
      │
SpaceBattle.Core   (ЧИСТЫЙ C#: драфт, бой, матч, RNG)  ← без UnityEngine

SpaceBattle.Editor (генераторы ассетов)      → редакторные утилиты
SpaceBattle.Tests  (EditMode-тесты ядра)     → тестирует Core
```

| Сборка | Зависит от | UnityEngine? | Ответственность |
|--------|-----------|:---:|-----------------|
| `SpaceBattle.Core` | — | **Нет** | Детерминированная логика: RNG, модель кораблей, драфт, симуляция боя, конечный автомат матча |
| `SpaceBattle.Data` | Core | Да | `ScriptableObject`-данные: `ShipDefinition`, `ShipDatabase`, `BalanceConfig` |
| `SpaceBattle.Meta` | Core, Data | Да | Профиль игрока, экономика, сохранение/загрузка |
| `SpaceBattle.Game` | Core, Data, Meta | Да | Bootstrap, MonoBehaviour-склейка, демо-прогон матча, (далее) UI/визуализация |
| `SpaceBattle.Editor` | Core, Data, Meta | Да (Editor) | Генерация дефолтного ростера и конфигов в ассеты |
| `SpaceBattle.Tests` | Core, Data, Meta, Game, Editor | Да (Test) | EditMode: симуляция, драфт, сейвы, экономика, матч, генератор |
| `SpaceBattle.PlayTests` | Core, Data, Meta, Game | Да (Test) | PlayMode: путь игрока по кнопкам |

> Правило: `Core` **никогда** не импортирует `UnityEngine`. Если нужна математика —
> используем собственные типы/`System.Math`. Это защищает детерминизм и переносимость.

> Правило: экраны (`Game/UI`) получают только нужные данные и колбэки, не знают о `AppRoot`
> и друг о друге. Переходы — в `ScreenRouter`, правила матча — в `MatchSession`.
>
> Правило: `Core` не хранит ничего ради картинки. Каждый тик `BattleSimulator` отдаёт события
> (`BattleEvent`: выстрел, гибель), а `BattleView`, звук и тряска на них реагируют.

---

## 3. Структура папок

```
Assets/
  SpaceBattle/
    Core/                      # asmdef: SpaceBattle.Core (pure C#)
      Rng/      DeterministicRandom.cs
      Ships/    ShipRole.cs, ShipStats.cs, IShipArchetype.cs
      Model/    Loadout.cs, Fleet.cs
      Draft/    DraftOption.cs, DraftOffer.cs, DraftSolver.cs
      Numerics/ Fixed.cs, StateHash.cs
      Combat/   ShipInstance.cs, BattleEvent.cs, BattleSimulator.cs
      Match/    MatchPhase.cs, MatchConfig.cs, RivalConfig.cs, MatchController.cs, MatchReplay.cs
      AI/       DraftAi.cs, RivalFactory.cs
    Data/                      # asmdef: SpaceBattle.Data (ScriptableObjects)
      ShipDefinition.cs, ShipLook.cs (вид), ShipDatabase.cs, BalanceConfig.cs
      Resources/               # дефолтные ассеты, грузятся по Resources.Load
    Art/Ships/                 # спрайты кораблей: вид сверху, нос вверх, прозрачный фон
    Art/Notifications/         # иконка уведомления Android: белая на прозрачном
    Meta/                      # asmdef: SpaceBattle.Meta
      PlayerProfile.cs, PlayerName.cs (правила имени), Economy.cs, ISaveStore.cs, PlayerPrefsSaveStore.cs, ProfileService.cs
    Game/                      # asmdef: SpaceBattle.Game
      AppRoot.cs               # вход: создаёт сервисы и UI, отдаёт управление ScreenRouter
      GameContent.cs           # ростер, баланс, каталог (только чтение)
      MatchSession.cs          # один матч: соперник, правила, награды (один раз)
      Matchmaking.cs           # поиск соперника: время ожидания, затем создаёт MatchSession; без визуала
      BattleRunner.cs          # время кадра → тики симуляции, пауза, финал; без визуала
      GameBootstrap.cs         # смоук-тест
      Services/  (уведомления; ads/iap/analytics — заглушки, позже)
      UI/        UiRoot.cs (канвас, safe-area, тряска), ScreenRouter.cs (навигация), экраны
      View/      BattleView (бой), FleetArrival (вылет кораблей в драфте), SkyView, Arena; MeshPainter и MeshLayer — рисование фигур
      Resources/ ShipSprite.shader (красная окраска врага, вспышка попадания), Fonts/ (Roboto: в WebGL нет системных шрифтов)
    Editor/                    # asmdef: SpaceBattle.Editor
      ContentGenerator.cs
    Tests/                     # asmdef: SpaceBattle.Tests
      BattleSimulatorTests.cs, DraftTests.cs
  Scenes/      Main.unity (bootstrap-сцена; создаётся в Unity)
  Settings/    (URP-ассеты — из шаблона)
Docs/          GameDesignDocument.md, TechnicalDesign.md, Roadmap.md
```

---

## 4. Модель данных

### 4.1 Архетип корабля

`IShipArchetype` (Core) — контракт данных корабля, независимый от Unity:

```
int Id; string Name; ShipRole Role;
int SquadSize; int BaseHealth; int BaseDamage;
int ReloadTicks; float Range; float Speed;
```

`ShipDefinition : ScriptableObject, IShipArchetype` (Data) — реализация-ассет: дизайнер
правит числа в инспекторе. `ShipDatabase : ScriptableObject` — список всех `ShipDefinition`
+ доступ по Id.

### 4.2 Производные статы

`ShipStats` (Core, struct) — финальные числа корабля **с учётом уровня и бонусов Пути**,
вычисляются перед боем:

```
health = base * (1 + perLevel*(level-1)) * (1 + perLevel*upgrades) * (1 + commanderPathBonus)
damage = base * (1 + perLevel*(level-1)) * (1 + perLevel*upgrades) * (1 + commanderPathBonus)
```

`upgrades` — улучшения, взятые в драфте этого матча; `Fleet` хранит их отдельно от уровня.
Все множители — из `BalanceConfig`. Расчёт целочисленный, поэтому базовые статы держим
крупными: при уроне 5 шаг в 15% пропадал при округлении.

### 4.3 Конфиг баланса

`BalanceConfig : ScriptableObject` — единая точка правды по числам: жизни в матче, лимит
строя, тики/сек, таймаут боя, шаги уровня, формулы наград/цен, порог comeback. Код читает
значения отсюда, а не хардкодит.

---

## 5. Поток выполнения матча

```
AppRoot → ScreenRouter → MatchSession / BattleRunner (Game)
   └─ грузит ShipDatabase + BalanceConfig (Resources)
   └─ грузит PlayerProfile (Meta → ISaveStore)
   └─ RivalFactory: (seed, трофеи, кривая сложности) → соперник   [Core]
   └─ создаёт MatchController(seed, loadout, config)   [Core]
         ├─ DraftSolver   — формирует предложения из колоды
         ├─ DraftAi       — выбор бота (сила предложения + контры к видимому флоту)
         ├─ BattleSimulator — тик-симуляция боя
         └─ MatchPhase: Draft → Battle → Debrief → Finished
   └─ (далее) UI отображает фазы, View анимирует BattleState
   └─ по завершении: Economy начисляет награды → ProfileService.Save()
```

`MatchController` — чистый конечный автомат: отдаёт наружу текущую фазу, предложения,
состояние боя; наружу вызываются `Pick(slot)` и `Tick()`. Никакого UnityEngine.
Стороны драфтят по очереди: `Pick` применяет выбор игрока и сразу же ответный выбор бота. Паузу между
ними показывает только `FleetArrival` (`PlayerTurn` меньше нуля — идёт ход противника).

---

## 6. Детерминизм

- Единый `DeterministicRandom` (xorshift128) с явным seed. **Никаких `UnityEngine.Random`** в ядре.
- Симуляция и ИИ драфта считают только в целых числах: позиции, дальность и скорость —
  fixed-point 16.16 (`Core/Numerics/Fixed`), корень — целочисленный. `float` допустим лишь в
  данных кораблей и переводится в fixed-point на входе в бой.
- Порядок обхода кораблей фиксирован (по индексу), урон применяется батчем в конце тика.
- `MatchController.ComputeStateHash()` — отпечаток состояния; снимается после каждого раунда.
- `MatchReplay` — завершённый матч как данные (JSON): seed, флоты, правила, выборы и хеши
  раундов. `Play()` пересчитывает матч и сообщает, если изменились правила
  (`CurrentRules`), статы кораблей (`contentHash`) или результат (`Diverged`).
- Реплей доказывает только то, что исход следует из входных данных. Сервер обязан отдельно
  проверить, что флот и правила игроку доступны.
- Контрольный хеш 20 матчей — в `DeterminismTests`. Если правила меняются намеренно,
  увеличить `MatchReplay.CurrentRules` и обновить хеш. Тест проверен на Mono (редактор) и
  .NET; **перед онлайном прогнать его в сборках IL2CPP (Android, iOS) и WebGL**.

---

## 7. Сохранения

- Интерфейс `ISaveStore` (get/set/has/delete + flush). Старт — `PlayerPrefsSaveStore`
  (JSON через `JsonUtility`), работает на Android/iOS/WebGL.
- `PlayerProfile` сериализуется целиком одним ключом. Версия формата — поле `version`;
  при смене формата добавляется шаг в `ProfileMigrations`.
- Каждое сохранение оставляет предыдущий сейв в ключе `.bak`; если основной не читается,
  профиль поднимается из него. Исходный текст нечитаемого сейва (или сейва из более новой
  версии игры) остаётся в ключе `.rescue`. Все ключи лежат в одном хранилище, поэтому от
  удаления данных приложения защитят только облачные сейвы.
- Позже — облачные сейвы (Unity Cloud Save / сервер) за тем же интерфейсом.

### Ежедневное состояние

- `PlayerProfile.daily` (`DailyState`) хранит всё, что относится к текущему дню; правила — в
  `DailyService` (`ProfileService.Daily`). День сменяется только в `Refresh()`, который зовёт
  `ScreenRouter`: матч, начатый до полуночи, засчитывается дню, когда он начат.
- Время берётся с устройства и передаётся в `ProfileService` функцией, поэтому тесты
  подставляют своё. Перевод часов вперёд не отслеживается: до таблиц лидеров
  понадобится серверное время.

### Сезоны и событие выходных

- `PlayerProfile.season` (`SeasonState`) хранит текущий сезон, выигранные окраски и победы недели.
  Правила — в `SeasonService` и `WeekendService` (`ProfileService.Season` и `Weekend`).
- Сезон и неделя выводятся из `DailyState.day` и сменяются в `ProfileService.Refresh()` сразу
  после дня. Итоги прошлого сезона начисляются там же, а `SeasonReport` лежит в сейве, пока игрок
  его не прочтёт. Возврат часов назад начинает сезон заново без выплат.
- Окраска сезона — `Cosmetic.season`: порядковый номер в чередовании. Она же даёт сезону имя.
- `WeekendRule` меняет только поля `MatchConfig`. Ядро о событии не знает, поэтому реплеи работают
  без изменений. Нужны строки `weekend.<key>` и `weekend.<key>.desc`.
- Вид матча — `MatchMode` (`Ranked`, `DailyDuel`, `Weekend`).

### Напоминания

- `ReminderService` (`ProfileService.Reminders`) решает, кого спросить, и строит план: `Reminder` — время
  и тема. Ответ игрока — `PlayerProfile.reminders`. Правила проверяют `ReminderServiceTests`.
- `Game/Services/Reminders` передаёт план устройству через `INotificationService`. `AppRoot` вызывает
  `Update()` при запуске и при каждом сворачивании и возврате: старый план снимается целиком, новый
  начинается с завтрашнего дня.
- Реализации: `MobileNotificationService` (Android и iOS, пакет `com.unity.mobile.notifications`) и
  `LogNotificationService` (редактор, пишет план в лог). В WebGL сервиса нет.
- `ProjectSettings/NotificationsSettings.asset`: запрос при запуске на iOS выключен, спрашиваем сами;
  на Android план переживает перезагрузку; маленькая иконка `reminder`. Точное время не запрашиваем:
  оно требует особого разрешения, а сдвиг на несколько минут не важен.
- Класс для телефонов в редакторе не компилируется. Проверить его без сборки можно через
  `PlayerBuildInterface.CompilePlayerScripts` для Android и iOS.

### Настройки

- `GameOption` — что можно выключить, `PlayerProfile.optionsOff` — битовая маска выключенного, поэтому
  новая опция в старых сейвах включена. Язык хранится отдельно, в `lang`.
- «Экономия заряда» — это выключенный `GameOption.Smooth`: маска хранит только выключенное.
- `Options.Apply` раздаёт значения `Sfx`, `Haptics`, `Juice` и частоте кадров: при запуске и при каждом изменении.
- `Haptics`: на Android — `VibrationEffect` через JNI, на iOS — `UIImpactFeedbackGenerator`
  (`Game/Plugins/iOS/Haptics.mm`), в вебе и на ПК ничего. Разрешение `VIBRATE` добавляет в сборку
  `Editor/VibrationPermission`.
- `ScreenRouter.ShowSettings` возвращает на тот экран, с которого открыт. Бой при этом стоит сам: `BattleRunner`
  двигает только экран боя.

### Системная «Назад»

- Unity передаёт кнопку и жест Android как клавишу Escape, в том числе с `predictiveBackSupport`. Жест
  шлёт нажатие и отпускание сразу, поэтому `UiRoot` слушает `InputAction`, а не опрашивает клавишу раз в кадр.
- `ScreenRouter.Show(build, back)`: каждый экран обязан сказать, куда ведёт «Назад». Открытая подсказка
  закрывается первой.
- `AppExit.Minimize` сворачивает игру (`moveTaskToBack`), а не закрывает: случайное нажатие ничего не стоит.

### Мастерство и облик

- `PlayerProfile.ships` (`ShipProgress` по id корабля) хранит опыт, купленное и надетое; правила
  — в `MasteryService` (`ProfileService.Mastery`). То, что даёт мастерство, не хранится, а
  выводится из уровня.
- Каталог — `BalanceConfig.cosmetics`. Сейв ссылается на предмет по месту в массиве, поэтому
  новые добавляются только в конец (не больше 31). Нужна ещё строка `cosmetic.<key>` в `LocData`.
- Награды Пути Командора: `CommanderPath.RewardAt` и `Cosmetic.commanderLevel`. До какого
  уровня они выплачены, помнит `PlayerProfile.commanderPaid`.
- `ShipSkin` — облик корабля для отрисовки, `ShipMaterials` держит по материалу на окраску
  (`_Paint` в `ShipSprite.shader`), `ShipPreview` рисует летящий корабль в меню тем же
  `EngineTrail`, что и бой. Ядро боя о косметике не знает.

### Статистика и достижения

- `BattleTally` (Core) считает урон, сбитых и потери по событиям боя после каждого тика. Он только
  наблюдает, поэтому не влияет ни на бой, ни на хеш. `MatchSession` передаёт его в `MatchStats`.
- Правила — в `AchievementService` (`ProfileService.Achievements`). Статистика кораблей лежит в
  `ShipProgress`, общая — в `PlayerProfile.career` (`CareerState`).
- Сейв помнит, сколько ступеней выплачено, по месту достижения в массиве `BalanceConfig`, поэтому
  новые добавляются только в конец. Нужны ещё строки `achievement.<key>` и `achievement.<key>.goal`.

---

## 8. Платформенная специфика

| Тема | Android | iOS | WebGL |
|------|---------|-----|-------|
| Рендер | URP Mobile renderer | URP Mobile renderer | URP (облегчённый) |
| Ввод | Input System (touch) | Input System (touch) | Input System (pointer) |
| Сейв | PlayerPrefs/Cloud | PlayerPrefs/Cloud | IndexedDB (PlayerPrefs) |
| Напоминания | Mobile Notifications | Mobile Notifications | нет |
| Реклама | AdMob/Unity Ads | AdMob/Unity Ads | нет/веб-аналог |
| IAP | Google Play Billing | StoreKit | нет (или веб-платёж) |

- **WebGL:** без многопоточности по умолчанию, ограничения памяти — ядро лёгкое и
  синхронное, это удобно. Сжатие Brotli, контроль размера билда.
- **Безопасная зона.** `UiRoot` вписывает базовый макет в `Screen.safeArea` через
  `CanvasScaler.scaleFactor`. Ширина макета фиксирована, а высота `Host` равна высоте
  безопасной зоны в единицах интерфейса. Дополнительное место занимают коллекция,
  карточки и арена. Фон заполняет весь экран.
- **Драфт на поле боя.** Драфт и бой рисуют одно поле (`Battlefield.Build`). Драфт показывает `MatchController.Lineup()`: оба флота
  такими, какими они вышли бы в бой сейчас. `FleetArrival` хранит, кто ещё летит на место, и живёт от начала
  драфта до боя, поэтому поворот экрана не обрывает вылет. Пока открыты карточки, флоты стоят выше них, а перед боем
  плавно занимают всё поле (`HandRoom`). На симуляцию это не влияет: бой просто ждёт `Done`.
- **Две ориентации.** Базовые размеры макетов составляют 1080×1920 и 1920×1080.
  `UiRoot` выбирает раскладку по форме безопасной зоны. При смене раскладки или
  доступной высоты `ScreenRouter` заново строит текущий экран. Метод `Build(...)`
  только показывает состояние игры. В альбомной ориентации бой идёт слева направо. `BattleView` поворачивает
  лишь картинку, симуляция и хеш те же.
- **Поворот кораблей** есть только в `BattleView`, симуляция направления не знает. Скорость задаёт
  `ShipLook.turnSpeed`, она не входит в `contentHash`. Если корабль не успевает довернуться к следующему выстрелу,
  `TurnShare` ускоряет поворот ровно настолько, чтобы успеть.
- **Энергетические щиты** показывают первые 45% потери прочности корабля. Если
  в начале тика у цели больше 55% прочности, `BattleView` направляет выстрел к краю
  поля. При контакте `ShieldField.shader` рисует волны от точки удара. Когда после
  залпа остаётся 55% прочности или меньше, `ShieldEffects` один раз показывает распад
  поля. Последующие попадания выбивают осколки брони. Симуляция по-прежнему вычитает
  весь урон из одного запаса прочности.
- **Страница WebGL:** `Assets/WebGLTemplates/StarDraft`, холст занимает всё окно.
- Целевой FPS 60, с «Экономией заряда» — 30 (`Options`, `Application.targetFrameRate`). В WebGL частоту
  задаёт браузер. Симуляция на фикс-тиках не зависит от FPS.

---

## 9. Сервисы (точки интеграции, пока заглушки)

За интерфейсами в `Game/Services`: `IAdsService`, `IIapService`, `IAnalyticsService`,
`IRemoteConfig`. Уже есть `IAnalyticsService`: события `day_start`, `gift_claimed`,
`match_start`, `match_end`, `ship_unlocked`, `quest_completed`, `quest_chest_opened`, `mastery_level`,
`commander_level`, `cosmetic_bought`, `achievement_unlocked`, `season_start`, `season_level`,
`weekend_goal`, `reminders_choice`, `option`, `language`. У `match_start` и `match_end` есть параметр `mode` — вид матча.
`LogAnalyticsService` пишет их в лог редактора и Development-сборок; чтобы подключить SDK,
замените реализацию в `AppRoot`. На старте — no-op/лог-реализации. Это позволяет писать игровую логику,
не завися от конкретных SDK, и подменить их позже.

---

## 10. Тестирование

- **EditMode-тесты** (`SpaceBattle.Tests`) на ядро: детерминизм боя (один seed → один
  исход), корректность драфта (лимиты строя, типы предложений), конечный автомат матча
  (жизни, завершение).
- Ядро без Unity-зависимостей → тесты быстрые и стабильные.
- Цель: при любом изменении баланса/логики — зелёный прогон перед коммитом.

---

## 11. Сборка и процессы

- **Версия Unity фиксирована** (`ProjectVersion.txt`): 6000.3.21f1.
- Git: `.gitignore` для Unity (Library/, Temp/, Build/, obj/, Logs/ и т.п.).
- Ветки: `main` (стабильная), фичи — в отдельных ветках.
- (Позже) CI-билды Android/iOS/WebGL, автопрогон тестов.

---

## 12. Конвенции кода

- Идентификаторы и комментарии — **English**. Пользовательские тексты — через слой
  локализации (RU и EN, `Meta/LocData`). Числа из баланса подставляются в тексты
  параметрами. Корабль без ключей `ship.{id}.name/desc` показывает тексты из своего ассета.
- Namespace: `SpaceBattle.<Layer>` (например `SpaceBattle.Core.Combat`).
- Один публичный тип — один файл; имя файла = имя типа.
- Ядро — `struct` для «плоских» данных (`ShipStats`, `DraftOffer`), `class` для сущностей
  с состоянием (`ShipInstance`, `MatchController`).
- Без `static` изменяемого состояния в ядре (мешает детерминизму и тестам).

---

## 13. Опциональная оснастка: Unity MCP

В окружении доступен навык `unity-mcp-orchestrator`. Если в проект добавить MCP-мост
Unity, агент сможет управлять редактором (создавать ассеты/сцены, запускать тесты)
напрямую. Сейчас проект ведётся через файлы; MCP — опциональное ускорение, не зависимость.
Пакет в `manifest.json` закреплён на конкретном коммите; обновлять его — сменой хеша в URL.

## 14. Идея отдельного веб-клиента с общим ядром

**Статус — предложение для прототипа.** Сейчас браузерную версию собирает Unity WebGL.
Предлагается добавить рядом подпроект `Web/` и сравнить два клиента на одном бою.
Правила игры остаются в одном месте, в `Assets/SpaceBattle/Core`.

| Часть игры | Unity | Предлагаемый веб-клиент |
|---|---|---|
| Бой, драфт, ИИ и матч | Сборка `SpaceBattle.Core` | Те же исходники C# через .NET WebAssembly |
| Баланс | `ShipDatabase` и `BalanceConfig` | Версионированный экспорт в JSON и реализация `IShipArchetype` |
| Представление | Unity UI и шейдеры | TypeScript, Three.js для сцены 2.5D, HTML/CSS для меню |
| Профиль | `PlayerPrefsSaveStore` | Браузерное хранилище через `ISaveStore` |

Проект `Web/Bridge` подключает файлы ядра по относительному пути. Через
[интерфейс .NET и JavaScript](https://learn.microsoft.com/en-us/aspnet/core/client-side/dotnet-interop/)
клиент передаёт команды и получает снимки состояния с событиями каждого тика.
Время отрисовки влияет только на интерполяцию. Огонь, крен, повреждения и параллакс
рисует каждый клиент по общим данным. Исходные PNG кораблей и арен можно брать из проекта Unity.

Для общей прогрессии нужно отделить правила `Meta` и `MatchSession` от
`ScriptableObject`, `JsonUtility` и логирования Unity. Совместимость форматов
профиля и миграций проверяется отдельно. Автоматическая синхронизация между устройствами
потребует отдельного сервиса.

**Первый эксперимент.** Воспроизвести один `MatchReplay` в обоих клиентах
с одинаковыми версиями правил, характеристиками, начальным числом генератора и выборами игрока.
Сравнить `contentHash`, все `roundHashes` и исход. Для обмена через JSON передавать
64-битные хеши десятичными строками, чтобы JavaScript сохранял точность.
На одном устройстве замерить объём загрузки вместе со средой .NET, время до первого
игрового кадра, память и плавность при массовом бое. По результатам решить,
стоит ли переносить остальные экраны.

## 15. Идея асинхронного PvP

**Статус — отложено (28.12.2026).** Сервер пока не делаем, соперником остаётся бот. Здесь записано,
с чего начать, когда вернёмся.

**Суть.** Игрок сражается с флотом другого игрока, а тому не нужно быть в сети. Сервер хранит снимки
флотов, бой целиком считается на устройстве. Из оставшихся идей эта, по нашей оценке, сильнее всего
держит игроков: у соперника есть имя, ему хочется ответить.

**Как это выглядит для игрока**
- В дуэли за трофеи соперник — чужой флот с именем, лигой и окрасками. Драфт за него ведёт бот.
- Владелец флота видит, кто и как с ним сразился, смотрит реплей и может взять реванш.
- Трофеи меняются только у того, кто начал дуэль: проигрыш, пока тебя нет, обиден.
- Если подходящего снимка или связи нет, соперника даёт `rivalCurve`, как сейчас.

**Что хранит сервер**

| Данные | Содержимое |
|---|---|
| Снимок флота | Колода, уровни кораблей, бонус Командора, облик, трофеи, имя, версия правил и `contentHash` |
| Результат дуэли | `MatchReplay` и ссылка на снимок |
| Время | Серверная дата для сезонов и таблиц лидеров |

**Что уже готово:** бой повторяется по seed, `MatchReplay` хранит матч и проверяется по хешам, соперник
приходит в матч через `RivalSetup`. Снимок можно превратить в `RivalSetup`, не меняя ядро.

**Порядок работ**
1. Проверить контрольный хеш в сборках IL2CPP и WebGL: без этого реплеи нельзя сверять.
2. Интерфейс источника соперников: сначала локальная реализация на `rivalCurve`, затем сетевая.
3. Просмотр реплея в игре. Сервер для него не нужен.
4. Вход без регистрации, отправка снимка, подбор по близким трофеям.
5. Журнал атак, реванш, таблица лидеров сезона.
6. Проверка на сервере: прогнать `MatchReplay` тем же ядром на .NET и сверить, что флот и
   правила игроку доступны. Сам реплей доказывает лишь то, что исход следует из входных данных.

**Что решить перед началом**
- Готовый сервис (например, Unity Gaming Services) или свой сервер на .NET с тем же ядром.
- Правила имён и модерация, согласие на обработку данных, удаление аккаунта.
- Как подбирать соперника на старте, пока игроков мало: какую долю дуэлей оставить боту.
- Что делать со снимками после смены баланса: пересчитать на новые правила или выбросить.

См. также: [GameDesignDocument.md](GameDesignDocument.md), [Roadmap.md](Roadmap.md).
