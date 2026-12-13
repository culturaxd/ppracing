# PPRacing

Сим-гонка на Unity (физика в духе Assetto Corsa, тюнинг, ИИ-соперники).

- Unity **6000.3.26f1**, **URP**, C#
- Ввод: **Input System** (`com.unity.inputsystem`)

## Первая настройка

Проект (URP-шаблон, `Packages/`, `ProjectSettings/`) уже в репозитории, Input System 1.20 установлен, Active Input Handling = Input System.

1. Клонируй репо, в Unity Hub → **Add project from disk** → папка клона.
2. Меню **PPRacing → Apply Recommended Time Settings** и закоммить `ProjectSettings/TimeManager.asset` (сейчас там дефолтные 0.02).

`Library/`, `Logs/`, `UserSettings/`, `*.csproj`, `*.slnx` не коммитим — они в `.gitignore`.

## Настройки физики

**Edit → Project Settings → Time**:

| Параметр | Значение |
|---|---|
| Fixed Timestep | **0.002 – 0.005** (рекомендуется 0.004 = 250 Гц) |
| Maximum Allowed Timestep | 0.1 |

Модель — своя raycast-подвеска и шина Pacejka (не `WheelCollider`); на крупном шаге она нестабильна.

## Структура

```
Assets/
  Scripts/                 PPRacing.Runtime.asmdef (ссылается на Unity.InputSystem)
    Vehicle/   PPRacing.Vehicle   — сборка машины, двигатель, КПП, трансмиссия
    Physics/   PPRacing.Physics   — подвеска, шины (Pacejka)
    Tuning/    PPRacing.Tuning    — ScriptableObject-конфиги и тюнинг
    AI/        PPRacing.AI
    UI/        PPRacing.UI        — HUD, дебаг-оверлеи
    Camera/    PPRacing.Camera
    Audio/     PPRacing.Audio
    Controls/  PPRacing.Controls  — ввод (клавиатура / геймпад / руль)
  Editor/                  PPRacing.Editor.asmdef — меню PPRacing/...
  Generated/               материалы, созданные меню (генерирует Unity)
  Scenes/                  сцены, созданные меню
```

> ⚠️ Пространства имён `PPRacing.Physics` и `PPRacing.Camera` перекрывают `UnityEngine.Physics` / `UnityEngine.Camera`
> внутри `namespace PPRacing...`. Пиши полностью: `UnityEngine.Physics.Raycast(...)`, `UnityEngine.Camera.main`.

## Меню PPRacing

| Пункт | Что делает |
|---|---|
| Create Test Track | Добавляет в текущую сцену `PPRacing_TestTrack`: земля 1×1 км, овал (2×300 м прямые, R=70 м, ширина 14 м), отбойники, старт/финиш, `SpawnPoint`, скидпад из конусов (R=30 м), «лежачие полицейские» на северной прямой |
| New Test Scene | Новая сцена с трассой, светом, камерой и `InputTester`, сохраняется в `Assets/Scenes/TestTrack.unity` |
| Create Input Tester | Объект `InputTester` (`VehicleInput` + `InputDebugOverlay`) для проверки ввода |
| Apply Recommended Time Settings | Fixed Timestep = 0.004 |

## Управление

| Действие | Клавиатура | Геймпад | Руль (по умолчанию, настраивается) |
|---|---|---|---|
| Руль | A/D, ←/→ | левый стик X | `<Joystick>/stick/x` |
| Газ | W, ↑ | RT | `<Joystick>/stick/y` |
| Тормоз | S, ↓ | LT | `<Joystick>/rz` |
| Сцепление | C | X (West) | `<Joystick>/slider` |
| Ручник | Space | A (South) | — |
| Передача вверх | E, Left Shift | RB | `<Joystick>/button5` |
| Передача вниз | Q, Left Ctrl | LB | `<Joystick>/button6` |

Оси руля у разных моделей разные: открой **Window → Analysis → Input Debugger**, найди свой руль, посмотри имена осей
и впиши пути в ассет **Create → PPRacing → Input Config** (назначь его в `VehicleInput.config`).
F1 — показать/скрыть оверлей ввода.

### API для кода машины

```csharp
using PPRacing.Controls;
// в FixedUpdate:
float steer = input.Steer;        // -1..1
float throttle = input.Throttle;  // 0..1
float brake = input.Brake;        // 0..1
float clutch = input.Clutch;      // 0..1 (1 = выжато)
bool hb = input.Handbrake;
if (input.ConsumeShiftUp()) gear++;
if (input.ConsumeShiftDown()) gear--;
```
