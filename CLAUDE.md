# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Что это за проект

Unity-проект для создания **мобильного playable-объявления** (playable ad). Задача из `Assets/Materials/README.txt`: собрать playable по референсу `Assets/Materials/ref.mp4`, комбинируя 3D- и 2D-элементы; сценарий событий допускает изменения.

Текущее состояние: **игровой код ещё не написан**. В `Assets/` лежат только ассеты и плагин DOTween — сборка playable начинается практически с нуля. `SampleScene.unity` — пустая дефолтная сцена и единственная в Build Settings.

- Unity **2022.3.62f2** (LTS), `LangVersion` 9.0, .NET Framework 4.7.1.
- Ориентация и таргет — мобильные (см. `ProjectSettings/ProjectSettings.asset`).

## Работа с Unity через MCP

Доступен сервер **UnityMCP** — основной способ взаимодействия с редактором (создание/правка GameObject, скриптов, сцен, запуск тестов, play mode). Ключевые правила:

- Читай состояние через **resources** (`editor_state`, `project_info`, и т.п.), меняй через **tools** (`manage_gameobject`, `manage_scene`, `manage_script`, `manage_asset`...).
- После создания/правки скриптов вызывай `read_console` и проверяй отсутствие ошибок компиляции **до** использования новых типов/компонентов. Готовность домен-релоада — поле `isCompiling` в `editor_state`.
- Новым сценам всегда добавляй Camera и Directional Light.
- Пути относительны папки `Assets/`, используй прямые слэши `/`.

Есть скилл `unity-mcp-skill` с паттернами и схемами — используй его для нетривиальных операций.

## Тесты

Unity Test Framework (`com.unity.test-framework`). Запуск — через MCP `run_tests` либо Test Runner в редакторе. Своих тестовых ассембли (`.asmdef`) и тестов пока нет — при добавлении создавай тестовую assembly через рабочий процесс Test Framework.

## Анимация

В проекте подключён **DOTween** (`Assets/Plugins/Demigiant/DOTween`) — предпочтительный инструмент для твинов/анимаций UI и объектов в playable. Настройки — `Assets/Resources/DOTweenSettings.asset`.

## Структура ассетов (`Assets/Materials/`)

- `BG_plb_new.psd` / `BG_plb_new.jpg` — локация (фон) в PSD.
- `3D/heroes` — рыцарь (`DF_Knight_*`): FBX-модель + отдельные FBX с анимациями (idle / run / attack / throw / death) + текстуры скинов (blue/gold).
- `3D/mobs` — гоблин (`Goblin_idel.fbx`, `Goblin_Up_1.fbx`).
- `3D/chest` — сундук (`Chest.FBX`).
- `Sequences/` — **морские обитатели как спрайтовые секвенции, 15 кадров/сек** (`shark_01`, `jellyfish_01`, `Stingray`, `Sprut_02`) — 2D-слой.
- `FX/` — VFX-секвенции (взрывы, всплески, электричество, искры).
- `Sound/` — wav-озвучка и музыка (удары, голоса, UI, эмбиент).

При построении playable комбинируй 3D-персонажей (FBX + Animator) и 2D-секвенции (sprite animation, 15 fps) на фоне-локации.

## Замечания

- `Library/`, `Temp/`, `Logs/`, `obj/` и `.csproj`/`.sln` генерируются Unity — не редактируй вручную, не коммить как источник истины.
- Проект не под git (`git init` при необходимости версионирования).
