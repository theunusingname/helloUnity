# GravJump 2D — контекст проекта

Дата: 2026-11-20
Проект: `C:\repos\helloUnity\gravjump2d`
Unity: **6000.6.9f1** (Windows, URP 2D, Input System package only)

---

## 1. Что это

2D-игра в космосе с гравитацией: звезда в центре, пять планет на орбитах, игрок управляет кораблём,
летает между планетами и может выходить на орбиты вокруг них. Масштаб и ощущение — как в **Outer Wilds**:
планеты большие, расстояния небольшие, гравитация сильная, корабль шустрый.

Основная сцена: **`Assets/Scenes/SolarSystem.unity`** (добавлена в Build Settings).

---

## 2. Как запустить

1. Открыть проект в Unity 6000.6.9f1.
2. Открыть `Assets/Scenes/SolarSystem.unity`.
3. Play.

Управление:

| Клавиша | Действие |
|---|---|
| W / ↑ | тяга (50 u/s²) |
| S / ↓ | торможение (30 u/s²) |
| A / D | поворот (200 °/с) |
| R | респавн на стартовую орбиту |
| Левый стик геймпада | направление (корабль доворачивается к стику) |
| Левый курок (LT) | тяга (аналоговая 0..1) |
| Start | респавн |

Корабль стартует на низкой орбите вокруг **Terra** (256 единиц от центра планеты).

---

## 3. Структура сцены

```
SolarSystem
├── Starfield              SpriteRenderer (tiled, 9500×9500, sortingOrder -10)
├── Star                   SpriteRenderer + Glow(child) + Rigidbody2D(Kinematic)
│   │                      + CircleCollider2D + GravityBody(isStatic, M=12 000 000)
│   └── Glow               SpriteRenderer (мягкий ореол, scale 1.9)
├── Vulcan / Aurora / Terra / Rust / Nimbus
│                          SpriteRenderer + CircleCollider2D
│                          + Rigidbody2D(Kinematic) + GravityBody(isStatic)
│                          + OrbitBody + TrailRenderer
├── Ship                   SpriteRenderer + CircleCollider2D
│   │                      + Rigidbody2D(Dynamic, mass 1, drag 0)
│   │                      + GravityBody(M=0.5) + CircularOrbit + ShipController
│   └── Engine Glow        SpriteRenderer (включается при тяге)
├── Main Camera            Camera(ortho, 4600) + CameraFollow(динамич. зум base 120 / max 300)
├── Minimap Camera         Camera(ortho, 4600) → RenderTexture 256×256, cullingMask без UI
└── HUD                    Canvas(ScreenSpaceOverlay, 1920×1080) + CanvasScaler + GraphicRaycaster
    └── Minimap            Image(фон) + RectMask2D, 220×220, отступ 24 px от верхнего левого угла
        └── Map            RawImage(MinimapRT)
            ├── Ship Marker    Image(спрайт Ship, голубой, 16 px, поворачивается по курсу)
            └── <Планета> Blip × 5   Image(круг, цвет планеты, 7 px)
```

`HUD` содержит компонент `Minimap` (скрипт), который в `LateUpdate` раскладывает маркеры.

---

## 4. Скрипты (`Assets/Scripts/`)

### `GravityBody.cs`
Н-тельная гравитация для динамических тел. `F = G·m₁·m₂/r²`, сила считается в **середине шага**
(сдвиг на `v·dt/2`) — так орбиты динамических тел держатся заметно стабильнее.

```csharp
public static float G = 1f;
public float gravityMass;   // 40 000 у планет, 2 000 000 у звезды, 0.5 у корабля
public bool isStatic;       // звезда и планеты: притягивают, но не двигаются физикой
public float minDistance;   // 0.3, защита от деления на ноль
public Rigidbody2D Body;    // кешируется в Awake
public static float CircularSpeed(float centralMass, float radius);
public static Vector2 CircularVelocity(Vector2 center, float centralMass, Vector2 position, float direction);
```
`Awake` принудительно ставит `rb.gravityScale = 0` (мировая гравитация Unity выключена).

### `OrbitBody.cs`
Точные кеплеровские орбиты планет (планеты **кинематические**, на рельсах). Угол идёт со скоростью
`ω = √(G·M/r³)`. Есть свойства `Speed` и `Period`.

Поля: `center` (Transform), `radius`, `startAngle` (градусы), `direction` (±1), `centralMass`.

**Почему рельсы:** проверено экспериментально — динамические планеты в Box2D при таких ускорениях
систематически накачивают орбиту энергией (за 45 с радиус уходил на 20–40 %), уменьшение
`Time.fixedDeltaTime` не помогало. Кинематические орбиты дают неизменный радиус на любой длительности,
а гравитация для корабля при этом остаётся настоящей.

### `CircularOrbit.cs`
На `Start` выдаёт динамическому телу скорость круговой орбиты вокруг `center`.

```csharp
public GravityBody center;
public float direction = 1f;
public Vector2 frameVelocity;  // скорость самой планеты, если стартуем на орбите вокруг неё
```
Используется кораблём: `center = GravityBody Terra`, `frameVelocity` = орбитальная скорость Terra.

### `ShipController.cs`
Аркада-полёт. Публичные настройки (значения выставлены в сцене через билдер, не только дефолты скрипта):

```csharp
thrust = 80f;  reverseThrust = 40f;  maxSpeed = 150f;
turnSpeed = 200f;  turnAcceleration = 1200f;
maxDistanceFromOrigin = 8000f;   // дальше — авто-респавн
public GameObject engineGlow;    // включается на время тяги
public void Respawn();
```
Ввод: `#if ENABLE_INPUT_SYSTEM` → `Keyboard.current`, иначе legacy `Input` (проект на новом Input System).

### `CameraFollow.cs`
Плавное слежение с экспоненциальным сглаживанием + **динамический зум**: в открытом космосе
`baseViewSize = 120` (корабль читается), при подлёте к телу отъезжает, чтобы кадрировать
планету/звезду — `needed = (расстояние + радиус) × 0.55`, но не дальше `maxViewSize = 300`.
Поля: `target`, `baseViewSize`, `maxViewSize`, `bodies[]` (звезда + планеты), `damping`, `zoomDamping`.

### `Minimap.cs`
Пересчёт мировых координат в позицию маркера: `uv = p / (2·worldRadius) + 0.5`, клампится в [0,1],
маркер корабля дополнительно поворачивается на `eulerAngles.z`. Поля: `worldRadius = 4600`,
`mapSize = 212`, `target`, `marker`, `blips[]`, `blipRects[]`.

Также рисует прогноз траектории корабля (свободный полёт под гравитацией, без тяги) через
`MinimapTrajectory` (UI-полилиния, дочерний объект `Map/Trajectory`). Настройки:
`predictionSeconds = 30` (сколько секунд просчитывать), `predictionStep = 0.1`,
`maxPredictionPoints = 512`, `trajectoryColor`, `trajectoryWidth`, `trajectory`.
Планеты в прогнозе движутся по своим кеплеровским орбитам, шаг — velocity Verlet.

---

## 5. Баланс (текущие значения)

`G = 1`, звезда: масса 12 000 000, радиус 500 (sprite scale 390.6 при спрайте 2.56 ед.).

| Планета | Радиус | Орбита | Масса | g пов. | v орб. | Период |
|---|---|---|---|---|---|---|
| Vulcan | 90 | 1100 | 202 500 | 25.0 | 104.4 | 66 с |
| Aurora | 120 | 1700 | 331 200 | 23.0 | 84.0 | 127 с |
| Terra | 160 | 2400 | 563 200 | 22.0 | 70.7 | 213 с |
| Rust | 110 | 3200 | 290 400 | 24.0 | 61.2 | 328 с |
| Nimbus | 260 | 4200 | 1 216 800 | 18.0 | 53.5 | 494 с |

- Радиус Хилла Terra ≈ 600, Nimbus ≈ 1350.
- Корабль: размер 10 ед. (scale 7.8), масса 1, тяга 80, макс 150 u/s.
- Старт: 256 ед. от Terra (1.6 R), скорость 118 u/s (70.7 от Terra + 46.9 вокруг неё).
  Проверено в Play 32 с — расстояние держится 232–277.
- Камера: обзор 4600, слежение динамическое (base 120, max 300).
- Миникарта: R = 4600.

Пропорции сознательно «овеловские»: планета : орбита ≈ 1:15, звезда в 2–4 раза больше планет,
корабль : планета ≈ 1:30.

---

## 6. Ассеты (`Assets/Art/`)

Всё сгенерировано кодом (никаких внешних ассетов):

| Файл | Что это |
|---|---|
| `Circle.png` 256² | белый круг, используется для блипов миникарты |
| `Glow.png` 256² | радиальный градиент (свечение звезды, выхлоп двигателя) |
| `Ship.png` 128² | треугольник, 3×3 суперсэмплинг |
| `Planet_<Name>.png` 1024² | шум Перлина в двух октавах + limb darkening; у Nimbus — полосы |
| `Starfield.png` 2048² | 400 звёзд на тайл 400 ед., используется как **tiled** sprite 5600×5600 |
| `OrbitTrail.mat` | Sprites/Default, материал следов планет |
| `MinimapRT.renderTexture` 256² | цель рендера Minimap Camera |

Импорт спрайтов: PPU 200 (круг/свечение/корабль), PPU 400 (планеты), PPU 5.12 (звёздное поле,
`size / worldWidth`), wrap Repeat + FullRect для тайлинга.

---

## 7. Как пересобрать сцену

Сцена целиком строится editor-скриптом (CLI-сниппетом), лежит в репозитории:
**`Docs/Tools/build_solar.cs`**.

Запуск (Unity должна быть открыта, проект — `C:\repos\helloUnity\gravjump2d`):

```powershell
unity-mcp-cli exec -f "C:\repos\helloUnity\gravjump2d\Docs\Tools\build_solar.cs"
```

Скрипт: создаёт `Assets/Art/*`, генерирует спрайты, собирает сцену с нуля, сохраняет в
`Assets/Scenes/SolarSystem.unity`, добавляет её в Build Settings, печатает таблицу орбит.
**Внимание:** пересборка перезаписывает сцену (ручные правки в ней пропадут).

Вспомогательные сниппеты лежат в **`Docs/Tools/`** и запускаются так же через `exec -f`:
`render_preview.cs` (обзор через главную камеру), `render_gameview.cs` (вид от корабля),
`render_terra.cs` (планета крупным планом), `orbit_test_setup.cs` (ставит корабль на орбиту планеты).

---

## 8. Как агент управляет Unity

MCP-сервер Unity-MCP (`com.ivanmurzak.unity.mcp` 1.13.0) в режиме **Custom/local**:

- плагин в `Packages/manifest.json`, сервер скачан в `Library/mcp-server/win-x64/`
- сервер слушает `http://localhost:26484`, auth `none`
- настройки: `UserSettings/AI-Game-Developer-Config.json`
- в OpenCode: `~/.config/opencode/opencode.json`, сервер `unity`, stdio → exe с параметрами
  `port=26484 plugin-timeout=10000 client-transport=stdio authorization=none project=44dda681`
- резервный способ (работает всегда, в том числе когда MCP-инструменты не подхватились):
  `unity-mcp-cli` из папки проекта — `rql '...'`, `exec '...'`, `exec -f file.cs`, `compile`, `status`

Важные грабли:
- OpenUPM иногда отдаёт `ECONNRESET` при первом импорте пакета — помогает **Retry** в диалоге Unity.
- **Run In Background = true** в Player Settings обязателен: без него Play-режим замирает, когда окно
  Unity не в фокусе, и автоматические замеры врут (`Time.frameCount` не растёт).
- Пересборка сцены из сниппета падает с `InvalidOperationException: This cannot be used during play mode`,
  если редактор остался в Play — сначала `EditorApplication.isPlaying = false`.

---

## 9. Известные ограничения

- Планеты кинематические: корабль и обломки на них не влияют, столкновение их не двигает.
- Гравитация у поверхности не «вертикальная» для стоящего персонажа — пешеходного режима нет.
- Ограничения на скорость корабля жёсткое (кламп 120), нет режима «match velocity»/автопилота.
- Орбита динамического корабля вокруг звезды медленно прецессирует (интегратор Box2D);
  для игрока это незаметно, для долгих авто-тестов — учитывать.
- Миникарта статичная (north-up, вся система), не вращается и не центрируется на корабле.

---

## 10. Идеи / следующий шаг

1. HUD: скорость, высота над планетой, «relative velocity» к цели, таймер цикла (как в OW).
2. Автопилот / match velocity (удержание позиции относительно цели).
3. Посадка: гравитация по нормали к поверхности планеты + пешеходный режим.
4. Урон при столкновении, топливо, ремонт.
5. Вращение миникарты за кораблём + радар дальности.
6. Звук: гул двигателя, эмбиент.
7. Второстепенные объекты: астероиды, спутники, обломки (динамические, с `GravityBody`).

---

## 11. Артефакты проверки

Превью-скриншоты (вне проекта, `C:\Users\theun\AppData\Local\Temp\opencode\`):
`solar_preview.png` — вся система, `hud.png` — игра с миникартой, `terra_view.png` — планета крупным планом.

Компиляция на момент паузы: **0 ошибок, 0 предупреждений**. Сцена сохранена, `isDirty = false`.
