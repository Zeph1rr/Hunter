# Hunter

[![Unity](https://img.shields.io/badge/Unity-6000.6.8f1-000000?logo=unity&logoColor=white)](https://unity.com/releases/editor/archive)
[![Тесты](https://img.shields.io/github/actions/workflow/status/Zeph1rr/Hunter/tests.yml?branch=master&label=%D1%82%D0%B5%D1%81%D1%82%D1%8B)](https://github.com/Zeph1rr/Hunter/actions/workflows/tests.yml)
[![Релиз](https://img.shields.io/github/v/release/Zeph1rr/Hunter?label=%D1%80%D0%B5%D0%BB%D0%B8%D0%B7)](https://github.com/Zeph1rr/Hunter/releases/latest)
[![Лицензия](https://img.shields.io/github/license/Zeph1rr/Hunter?label=%D0%BB%D0%B8%D1%86%D0%B5%D0%BD%D0%B7%D0%B8%D1%8F)](LICENSE)

**Hunter** (Orc Hunters of the White North) — 2D top-down roguelite об орках-охотниках в белой пустыне Крайнего Севера. Игрок уходит на охоты, отбивается от волн врагов и боссов, добывает Припасы и Реликвии и развивает поселение между вылазками.

## Статус

MVP завершён (этапы M0–M6.10): бой, волны, босс, улучшения, главное меню, локализация, настройки, сохранения и Windows-сборка. Сейчас развиваются хаб «Племя» и меню (M7.1–M7.12): здания и постройки, улучшения жрицы, задания вождя, события костра, «Позор племени», загрузочный экран, звук, выбор персонажа перед новой игрой и ресурсы в углу племени. Релизы собираются из `master`, разработка идёт в `Develop`; этапы и результаты проверок ведутся в [журнале реализации](docs/Ru/Implementation/Milestones.md).

## Возможности

- **Охота.** Пять волн врагов — снежный зверь, северный стрелок и спринтер; на пятой волне выходит босс с двумя фазами. Перед каждой волной игра предлагает одно из трёх улучшений.
- **Персонажи.** Перед новой игрой можно выбрать охотника: открыт Берсерк, остальные трое — Охотник с копьём, Охотник с луком и Шаман-охотник — показаны с портретами-заглушками, притушенными и с подписью «Скоро». На карточках перечислены конкретные бонусы персонажа, а не абстрактные роли.
- **Ресурсы.** Припасы падают с обычных врагов, Реликвии — с босса. В конце волны оставшийся дроп собирается автоматически, а с шансом 5% враг оставляет лечебный предмет.
- **Племя.** Сцена между охотами: Ворота поселения, Ворота в скале, Большой костёр и Шатёр охотника, а после постройки — Шатёр вождя, Шатёр жрицы, Шатёр шамана и Псарни. Постоянные улучшения, сюжетные задания с наградами и случайные события костра; припасы и реликвии видны в углу сцены.
- **Забег.** До четырёх слотов сохранений; племя сохраняется после каждой покупки, постройки и ответа на событие. Побег из боя по Esc даёт «Позор племени» — половину добычи в следующей охоте, а повторный побег заканчивается изгнанием.
- **Оформление.** Локализация `ru`/`en` с живым переключением, настройки в `Saves/settings.json`, музыка сцен и эмбиент костра.

## Быстрый старт

Нужен Unity **6000.6.8f1** с поддержкой Windows Build Support. Точная версия закреплена в `ProjectSettings/ProjectVersion.txt`; пакеты, включая `com.zeph1rr.zeph1rrgamebase`, подтягиваются UPM при первом открытии проекта.

1. Открыть корень репозитория в Unity 6000.6.8f1.
2. Открыть `Assets/Hunter/Scenes/MainMenu.unity`.
3. Нажать Play, выбрать «Новая игра», охотника и имя.

Сцены идут в порядке `MainMenu` → `Gameplay` → `Tribe` и уже прописаны в Build Settings.

### Управление

| Действие | Клавиша |
|---|---|
| Движение | WASD |
| Прицел | Мышь |
| Обычная атака | ЛКМ (удержание) |
| Способность «раскрутка» | 1 |
| Заклинание шамана (зарезервировано) | 2 |
| Способность питомца (зарезервировано) | 3 |
| Отладочные круги радиусов | F1 (редактор и development-сборка) |
| Решение между волнами / побег из боя | Esc |

В настройках есть «Автоматическая атака»: персонаж сам бьёт ближайшего врага без удержания ЛКМ.

## Сборка

- **Hunter > Build > Windows** — релизная сборка в `Builds/Windows/Hunter.exe`.
- **Hunter > Build > Windows (Development)** — development-сборка в `Builds/WindowsDev/Hunter.exe`: отладочная строка старта с выбранной волны, аргумент `-hunter-start-wave N` и круги радиусов по F1.

`Builds/` не входит в репозиторий. Готовые Windows-, Linux- и Web-сборки прикладываются к GitHub Releases, а DevBuild можно скачать из артефактов Actions.

## Тесты

- **EditMode** — 131 проверка: формулы, волны, каталоги, сохранения, локализация, правила племени и звук.
- **PlayMode** — 36 проверок: бой, дроп, волны, босс, побег и «Позор племени», рестарт и переключение языка.

Запуск: **Window > General > Test Runner**. PlayMode через CLI нужно запускать асинхронно (`unity command test run --mode PlayMode --async-tests`), иначе вход в Play Mode теряет запрос.

## CI

- [`tests.yml`](.github/workflows/tests.yml) — EditMode и PlayMode на каждый пуш в любую ветку, кроме `Develop`; результаты уходят в артефакт `test-results`.
- [`develop.yml`](.github/workflows/develop.yml) — на пуш в `Develop`: тесты, затем development-сборка Windows в артефакте `Hunter-DevBuild-Windows`.
- [`release.yml`](.github/workflows/release.yml) — на пуш тега (теги ставятся на `master`): тесты, сборки Windows/Linux/Web и GitHub Release с архивами и описанием из [`Changelog.md`](Changelog.md).

Всем трём нужны секреты репозитория `UNITY_LICENSE`, `UNITY_EMAIL` и `UNITY_PASSWORD`.

## Документация

- [Дизайн игры](docs/Ru/Design/GameDesignDocument.md) — правила, прогрессия и баланс: [здания](docs/Ru/Design/Building.md), [персонаж](docs/Ru/Design/Character.md), [бой](docs/Ru/Design/Combat.md), [враги](docs/Ru/Design/Enemy.md), [особые враги](docs/Ru/Design/SpecialEnemy.md).
- [Реализация](docs/Ru/Implementation/README.md) — [архитектура](docs/Ru/Implementation/Architecture.md), [ECS](docs/Ru/Implementation/ECS.md), [представление](docs/Ru/Implementation/Presentation.md), [этапы](docs/Ru/Implementation/Milestones.md).
- Планы: [MVP](docs/Ru/plans/mvp.md), [хаб «Племя»](docs/Ru/plans/hub.md).
- [AGENTS.md](AGENTS.md) — правила проекта, структура и инженерные заметки.
- [Changelog.md](Changelog.md) — что изменилось для игрока; из него собирается описание релиза.

## Структура

| Путь | Назначение |
|---|---|
| `Assets/Hunter/Scenes` | `MainMenu.unity`, `Gameplay.unity`, `Tribe.unity` |
| `Assets/Hunter/Scripts/Core` | `Hunter.Core`: правила, прогрессия, сохранения, локализация |
| `Assets/Hunter/Scripts/Gameplay` | `Hunter.Gameplay`: ECS-компоненты, системы, конвейер боя |
| `Assets/Hunter/Scripts/Presentation` | `Hunter.Presentation`: ввод, UI, звук, сцены, настройки |
| `Assets/Hunter/Scripts/Editor` | `Hunter.Editor`: сборка, фильтр логов |
| `Assets/Hunter/Tests` | `Hunter.Tests.EditMode` и `Hunter.Tests.PlayMode` |
| `Assets/Hunter/Prefabs`, `Resources`, `Images`, `Input` | UI-префабы, переводы, звук, арт и действия ввода |
| `docs/Ru` | дизайн, планы и документация реализации |
| `.github/workflows` | CI: тесты, DevBuild и релиз |

## Лицензия

MIT — см. [LICENSE](LICENSE).
