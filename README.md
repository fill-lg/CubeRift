# CubeRift

Воксельный экшен-рогалик от третьего лица на Unity и C#. Выберите воина, лучника или мага, зачистите комнату и соберите улучшение. Дальше решайте, рискнуть ли ради элитной награды или восстановить здоровье перед боссом.

[**Смотреть забег · 37 с**](Screenshots/run.mp4) · [Скачать v0.15.0](https://github.com/fill-lg/CubeRift/releases/tag/v0.15.0) · [Управление и механики](docs/player-guide.md) · [Как проверяли](docs/verification.md)

<p align="center">
  <a href="Screenshots/run.mp4"><img src="Screenshots/warrior.gif" width="640" alt="Воин сближается с орками и атакует обоих вихрем"></a>
</p>

*GIF показывают бой в ветке `main`. [Видео забега](Screenshots/run.mp4) и архивы ниже относятся к опубликованной v0.15.0.*

## Как запустить

| Сборка | Проверка и запуск |
| --- | --- |
| [macOS · Apple Silicon · ZIP](https://github.com/fill-lg/CubeRift/releases/download/v0.15.0/CubeRift-Checkpoint-macOS.zip) | **Забег и продолжение проверены на macOS 27.3 arm64.** В приложении указан минимум macOS 12. Распакуйте и откройте `CubeRift-Checkpoint.app`. Подпись локальная, нотариализации Apple нет. |
| [Windows x64 · ZIP](https://github.com/fill-lg/CubeRift/releases/download/v0.15.0/CubeRift-Windows-v0.15.0.zip) | **Запуск на Windows не проверен.** Проверена целостность ZIP. Распакуйте целиком и запустите `Play CubeRift.cmd` или `Builds/Windows/CubeRift.exe`. |

**Системные требования готовых сборок.** macOS: процессор Apple Silicon, в приложении объявлен минимум macOS 12.0. Фактическая проверка выполнена на macOS 27.3 с Apple M4 Pro (Metal); распакованное приложение занимает около 114 МиБ. Windows: сборка для x64. Минимальная версия Windows, совместимые видеокарты и объём памяти не определены тестами. Минимум ОЗУ для Mac тоже не измеряли. Для запуска ZIP редактор Unity не нужен.

Выберите **1** (воин), **4** (рывок щитом) и нажмите **Начать**. Двигайтесь на WASD, выберите противника через Q, сблизьтесь на E и атакуйте ЛКМ. ПКМ запускает круговой удар, пробел — уклонение. После выбора маршрута можно выйти и вернуться через **Продолжить**.

## Бой в текущей ветке

Белая точка отмечает выбранную цель. Если удар задел нескольких врагов, их здоровье видно 2,5 секунды. Шкала поднимается над короной элитного бойца. Стрелки на полу показывают направление выстрелов Стража и становятся золотыми, когда он закончил целиться.

[Лучник, маг и бой со Стражем](docs/player-guide.md#бой-в-движении) · [Проверка боевых изменений](docs/verification.md#боевые-изменения)

## Что я реализовал

- [Буфер боевого ввода](Assets/Scripts/WarriorController.cs) запоминает следующее действие на 140 мс. Уклонение сбрасывает очередь. [Участок кода в v0.15.0](https://github.com/fill-lg/CubeRift/blob/v0.15.0/Assets/Scripts/WarriorController.cs#L269-L309).
- [Контроллер забега](Assets/Scripts/RiftRunController.cs) определяет маршрут и seed комнаты. [Построитель арены](Assets/Scripts/ArenaTemplateBuilder.cs) размещает пол, укрытия и декорации. [Регрессия с фиксированным seed](QA/arena_seed_test.py) сравнивает три комнаты.
- [Контрольная точка](Assets/Scripts/Save/RunSaveSystem.cs) и [профиль героя](Assets/Scripts/HeroMetaProgression.cs) хранятся отдельно. [Тест сундука](QA/chest_test.py) запускает игру дважды и проверяет, что повторная загрузка не приносит золото.

Улучшения [восстановления из резервной копии](docs/verification.md#восстановление-сохранений) входят в исходный код этой ветки. Опубликованные ZIP остаются на версии v0.15.0.

## Unity

```bash
git clone https://github.com/fill-lg/CubeRift.git
```

В Unity Hub выберите **Add → Add project from disk**, откройте `CubeRift` в **6000.6.12f1**, дождитесь импорта и нажмите **Play** в [Assets/Scenes/Main.unity](Assets/Scenes/Main.unity). Для сборки откройте **File → Build Profiles** и оставьте сцену Main. Для Windows нужен модуль Windows Build Support.

Проверить запись сохранений без Unity можно командой `dotnet run --project QA/SaveSmoke.csproj` с SDK 10. [Команды сборки и проверок Player](docs/verification.md#тесты-исходного-кода).

[Изменения](CHANGELOG.md) · [План](ROADMAP.md) · [Источники ресурсов](CREDITS.md) · [MIT](LICENSE)
