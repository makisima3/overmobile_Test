# Playable Ad — рабочая документация

> Полное состояние проекта на конец сессии. Цель файла — чтобы можно было очистить
> контекст и продолжить работу, ничего не переисследуя заново.

Unity **2022.3.62f2**, .NET 4.7.1, C# 9. Сцена: `Assets/Scenes/SampleScene.unity`.
Анимации — DOTween (`Assets/Plugins/Demigiant/DOTween/DOTween.dll`, авто-доступен в Assembly-CSharp).
Взаимодействие с редактором — через UnityMCP.

---

## 1. Идея и сценарий

Playable про рыцаря на пиратской локации. Управление — **клики строго по цели**
(моб/сундук), свободного хода по пустоте НЕТ. Рыцарь идёт по чекпоинтам `Waypoints`
(4 шт): сначала к ближайшему к цели, потом к точке подхода у цели. Idle в покое,
Walk при движении.

**Уровни** (бейдж `Canvas → Image → Text(TMP)` внутри каждого объекта):
- Старт: игрок **2**, сундук **3**, гоблин **3**.
- Сундук: подходим → бросок → сундук открывается (`BoneTop` −110° X + баунс) → игроку **+3**. Сундук не атакует.
- Моб: если `уровень игрока ≥ уровня моба` → игрок бьёт, моб умирает, игрок получает уровень моба (складываются). Иначе → моб бьёт, игрок умирает.

**Два прогона:**
1. Клик сундук (+3, стал 5) → клик моб (5≥3) → моб гибнет, игрок 5+3=**8**. Победа.
2. Клик моб первым на lvl 2 (2<3) → игрок **гибнет**.

**Hover/выделение** (рефы `Assets/Ref/Aim_1/2.png`): наведение увеличивает цель;
**зелёный** глоу = по зубам, **красный** = опаснее. Клик → короткий bounce scale.

Другие мобы — позже. Морские 2D-секвенции — пока НЕ делаем. Экран CTA/поражения — позже.

---

## 2. Анализ ассетов (ключевое)

### Риги — все **Generic** (НЕ Humanoid!)
`animationType: 2` в .meta = Generic (Humanoid был бы 3). Ретаргетинга между разными
скелетами нет — клип играет только на совпадающем по путям костей скелете. Поэтому
берём клипы из того FBX, чей скелет совпадает с моделью в сцене.

### Где какие клипы (всё embedded в FBX, отдельно резать не надо)
- **Рыцарь** `Assets/Materials/3D/heroes/DF_Knight_2_attack_02.fbx` (стоит в сцене,
  меш `KnightUp01`, 48 костей) содержит ВЕСЬ боевой набор на своём скелете:
  `Knight_Shop_Idle` (idle), `Knight_Run`/`Knight_Orc_Run` (ходьба),
  `Knight_AttackPVP_1..3` / `Knight_Attack_Blend_F_*` (атака), `Knight_Death`,
  `Knight_Hit`, `Knight_Win`, `Knight_Engage`, `Knight_SuperAttack`.
- **Бросок по сундуку:** `Assets/Materials/3D/heroes/DF_Knight_throw.fbx`, клип
  `…|mixamo.com.001` (2.33с). Другой файл, но тот же персонаж — пути костей совпали,
  играет на модели сцены (проверено).
- **Гоблин:** модель сцены `Goblin_idel.fbx` = 48 костей, только idle. Боевые клипы —
  в `Goblin_Up_1.fbx` (ДРУГОЙ скелет, 30 костей): `Goblin_Idle`, `Goblin_Death_1/2/3`,
  `Goblin_Hit`, `Goblin_Knockback`, `Goblin_swordsman_1hand_Attack_1/2`, бег и т.д.
  → **Решение принято:** в сцене используем модель `Goblin_Up_1.fbx` (всё на одном риге).
- **Сундук** `Assets/Materials/3D/chest/Chest.FBX` (меш `MeshChest03`, 11 костей):
  кость крышки = **`BoneTop`** (стартовый localEuler X≈310°). Открытие — DOTween:
  баунс корпуса + поворот `BoneTop` −110° по local X. Альтернатива — запечённая `Take 001` (4.67с).

### Прочие ассеты
- Фон: `BG_plb_new` + `BG` (SpriteRenderer) — уже в сцене.
- 2D-секвенции 15fps (`Assets/Materials/Sequences/`): shark_01, jellyfish_01, Stingray, Sprut_02 — НЕ используем пока.
- VFX-секвенции `Assets/Materials/FX/`: Sparks 012 Explosion, Hit 013 Explosion,
  Elements Liquid Splash/Explosion, Energy Hit Explosion, Particles_Continue и др.
- Звук `Assets/Materials/Sound/`: удары (Kick, Metal Can Hit, Sledgehammer), боль/голоса
  (man male grunt, Hurt Male_death, Gasp), победа (Male Yelling Victorious), UI
  (Click_Selection, UI Bubble Pop), апгрейд (Cinematic Upgrade), музыка (io-music-*), вода/пузыри.
- Подсветка выделения: `Assets/for-dev/Ellipse _0.png` (синий) и `_1.png` (красный) —
  мягкие эллипсы. Сейчас используется `Ellipse _0` как глоу с тинтом зелёный/красный.

---

## 3. Структура сцены (итоговая)

| Объект | Позиция | Содержимое / компоненты |
|---|---|---|
| `Main Camera` | — | 16:9 landscape (нужно перевести в портрет — TODO) |
| `BG_plb_new`, `BG` | — | SpriteRenderer (фон) |
| `DF_Knight_2_attack_02` (игрок) | (-3.27, 1.79, 0) | `Animator`(Knight.controller) + `KnightController`; дети: `Armature`, `KnightUp01`(меш), `Canvas`(бейдж «2», +`Billboard`) |
| `Chest` | (0.63, 1.63, …) | `SphereCollider` + `Targetable`(Chest, lvl 3) + дочерний `Glow`; кость `…/Root/.../BoneTop`; `Canvas` бейдж «3» +`Billboard` |
| `Goblin` | (1.64, 0.38, …) | модель `Goblin_Up_1.fbx`; `Animator`(Goblin.controller) + `SphereCollider` + `Targetable`(Mob, lvl 3) + `Glow`; `Canvas` бейдж «3» +`Billboard` |
| `Waypoints` | 4 × `Waypoint` | пустышки-Transform (путевые точки) |
| `GameController` | — | `GameController` (ссылки: knight, targets[Goblin,Chest]) |
| `Directional Light`, `EventSystem` | — | — |

`Goblin_idel.fbx` из сцены **удалён** (заменён на `Goblin_Up_1`).

---

## 4. Что построено

### Animator Controllers — `Assets/Animators/`
Клипы скопированы из FBX в редактируемые `.anim` (`Assets/Animators/Clips/`) с нужным
флагом loop (idle/walk — loop=true, остальное — once). Копирование сохраняет привязки
костей по путям, поэтому играет на модели того же персонажа.

- **`Knight.controller`**: параметры `Moving`(bool), `Attack`/`Throw`/`Death`(trigger).
  Стейты: `Idle`(default, loop) ↔ `Walk`(loop, по `Moving`); AnyState→`Attack1`/`Throw`/`Death`
  по триггерам; Death терминальный.
  **Атака — одиночный удар** `Attack1` (speed **3.0**, exitTime 0.70 → Idle). Клип — ссылка на
  embedded FBX `Armature|Knight_Attack_Blend_F_1` (1.13с, скелет модели сцены). Состояния
  `Attack2`/`Attack3` удалены (раньше было комбо из 3). **И сундук, и гоблин бьются этим же `Attack`.**
  Стейт `Throw` (`Knight_Throw`, speed 1.6) остался в контроллере, но больше не используется кодом.
  ⚠️ Когда-то `Knight_Throw.anim` имел пути костей `Armature.001/Root/...` вместо `Armature/Root/...`
  (бросок не играл) — все 620 кривых перепривязаны `Armature.001`→`Armature` (на будущее, если вернём бросок).
  Прочие клипы: Knight_Idle, Knight_Walk, Knight_Death.
- **`Goblin.controller`**: параметры `Attack`/`Death`(trigger). Стейты `Idle`(default, loop),
  AnyState→`Attack`/`Death`; Attack→Idle по exitTime; Death терминальный.
  Клипы: Goblin_Idle, Goblin_Attack(`Goblin_swordsman_1hand_Attack_1`), Goblin_Death(`Goblin_Death_1`).

### Скрипты — `Assets/Scripts/`

**`Targetable.cs`** — кликабельная цель.
Поля: `TargetKind kind`(Mob/Chest), `int level`, `float approachDistance`,
`Transform approachPoint` (явная точка подхода — `ChestPoint`/`GoblinPoint`; если задана,
`ApproachPoint()` возвращает её, иначе считает со стороны рыцаря в XY),
`Animator animator`(моб), `Transform chestLid`(BoneTop), `SpriteRenderer glow`.
Методы: `SetHover(on, beatable)` (DOScale 1.12 + glow зелёный/красный),
`ClickBounce()` (DOPunchScale), `ApproachPoint(from)` (точка подхода со стороны игрока),
`BadgeRoot` (Canvas бейджа — «улетает» к игроку при поражении),
`Defeat()` → сундук: `OpenChest()` (**DOJump-подскок** 0.6 + punch + `BoneTop` DOLocalRotate −110 X);
моб: `DieMob()` (Animator trigger Death). Бейдж берётся `GetComponentInChildren<TextMeshProUGUI>`.

**`KnightController.cs`** — игрок. `[RequireComponent(Animator)]`.
Поля: `int level=2`, **`float moveSpeed=8.33`** (×5 от 2.5, затем ÷1.5), `float rotSpeed=12`,
`Transform[] waypoints`, флаги `busy`/`dead`.
⚠️ `moveSpeed` сериализован на компоненте в сцене — менять надо на объекте (SetDirty+Save),
правка дефолта в скрипте на существующий инстанс НЕ влияет. `EngageTarget(t, gc)` → корутина
`EngageRoutine`: `BuildPath` собирает путь (вейпоинты, лежащие по X между рыцарём и точкой подхода,
в порядке хода) → проходит их `MoveTo` → к точке подхода `t.ApproachPoint` → разворот к
цели → ветки: сундук(Attack, ~0.3с, +3), моб-победа(Attack, ранний добив ~0.3с, +level), моб-поражение
(моб Attack, игрок Death). **Движение — в плоскости экрана XY** (ортокамера смотрит вдоль +Z;
`MoveTo` держит Z, двигает X и Y — рыцарь спускается на высоту цели). Разворот — `FaceHorizontal`:
рывок вокруг Y на ±90° по знаку горизонтального хода. `BadgeRoot` — Canvas бейджа игрока;
`AddLevel(amount)` — прибавляет уровень с DOPunchScale-подскоком цифры (вызывается, когда
бейдж цели долетел). Хуки `gc.OnLevelGained(k,t,gain)`/`OnPlayerDied`.

**`GameController.cs`** — ввод и оркестрация. Поля: `KnightController knight`,
`Targetable[] targets`, `LayerMask clickMask=~0`. В `Update`: `Physics.Raycast` от камеры
по курсору → `GetComponentInParent<Targetable>()`; hover-подсветка (beatable = сундук ||
`knight.level ≥ t.level`); клик ЛКМ (если не `busy`) → `ClickBounce` + `EngageTarget`.
`OnLevelGained(k, t, gain)` — **прилёт уровня:** бейдж цели отвязывается, летит DOMove+DOScale
в `knight.BadgeRoot`, по завершении `knight.AddLevel(gain)` (цифра растёт) и бейдж уничтожается.

**`Billboard.cs`** — `LateUpdate`: `transform.rotation = camera.rotation` (бейджи к камере).

### Прочее
- Коллайдеры: `SphereCollider` на Goblin и Chest (radius от bounds меша; sphere — устойчив к повороту рутов; root scale = 1).
- Глоу: дочерний `Glow` (SpriteRenderer, спрайт `Ellipse _0`, лежит плашмя rot X=90, scale 2.2, sortingOrder −1, выключен; цвет тинтится в `SetHover`). Текстура `Ellipse _0.png` переимпортирована в `TextureImporterType.Sprite`.
- `PlayerSettings.runInBackground = true`.

---

## 5. Проверенные результаты (Play Mode)

- **Сценарий 1:** сундук → lvl 2→**5**, `chestDefeated=true`, крышка откинута; гоблин (5≥3)
  → `goblinDefeated=true`, стейт Death (loop=false), рыцарь lvl **8**.
- **Сценарий 2:** гоблин первым на lvl 2 (2<3) → рыцарь дошёл, `dead=true`, гоблин жив.

---

## 6. Как тестировать через MCP (важные гочи)

- **Play Mode не тикает кадры без фокуса Game View** (`Time.deltaTime==0`,
  `frameCount` стоит), даже при `runInBackground`. При входе в Play — короткий всплеск
  (~3-4с), потом замирание; скриншоты без фокуса — устаревший кадр.
- **Решение — пампинг плеер-лупа** через editor-тик (работает в фоне), `execute_code`:
  ```csharp
  double end = UnityEditor.EditorApplication.timeSinceStartup + 30.0;
  UnityEditor.EditorApplication.CallbackFunction cb = null;
  cb = () => { UnityEditor.EditorApplication.QueuePlayerLoopUpdate();
    if (UnityEditor.EditorApplication.timeSinceStartup > end) UnityEditor.EditorApplication.update -= cb; };
  UnityEditor.EditorApplication.update += cb;
  ```
  Состояние проверять числами через `execute_code`, не по скриншоту.
- Запуск геймплея в тесте — рефлексией:
  `kc.GetType().GetMethod("EngageTarget").Invoke(kc, new object[]{ targetable, gc });`
- `execute_code` (codedom, C# 6): **`using`-директивы запрещены** — только полные имена
  типов (`UnityEditor.AssetDatabase`, `UnityEditor.Animations.AnimatorController` …).
  `AssetDatabase.DeleteAsset` блокируется safety_checks.
- На реальный геймплей (редактор в фокусе / билд) эти гочи не влияют.

---

## 7. TODO — осталось (полировка)

1. **VFX** на удар/смерть/открытие/апгрейд — секвенции из `Assets/Materials/FX/`
   (нужен компонент для проигрывания sprite-секвенций или ParticleSystem с flipbook).
   Подключить в хуках `GameController.OnLevelGained` и в `Targetable.Defeat`.
2. **Звук** — AudioSource + клипы из `Assets/Materials/Sound/` (удар, смерть, победа,
   UI-клик при выделении, апгрейд уровня, эмбиент-музыка).
3. **Камера → портрет** (сейчас 16:9). Реф вертикальный — перекадрировать, проверить
   композицию и Game-view aspect.
4. **Тюнинг**: точная позиция/высота `ChestPoint`/`GoblinPoint`, скорость хода, при желании —
   доп. вейпоинты для более «дорожного» пути. Разворот `FaceHorizontal` ±90° — проверить, что
   модель не показывает спину под нужным ракурсом.
5. **CTA / Try again** экран (по просьбе — позже).
6. (Опц.) Чистка `Assets/Screenshots/` — тестовые скриншоты.
7. (Опц.) Глоу честно зелёный/красный — сейчас тинт синего эллипса; можно завести 2 спрайта
   (`Ellipse _0` синий / `_1` красный) и свапать вместо тинта.

---

## 8. Память Claude (для справки)

`anim-rig-architecture`, `playable-scenario`, `playmode-frame-pump` — продублировано в
индексе памяти проекта.
