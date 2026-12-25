# Миша, начни отсюда

## «Проявочная»

- [Скачать сборку Windows](../Preview/Darkroom/Darkroom-Windows.zip) · [Запуск и управление](../Preview/Darkroom/README.md)
- [Сцена Unity](../Assets/Game/Darkroom/Proyavochnaya.unity) · [Исходники и ресурсы](../Assets/Game/Darkroom/) · [Настройки графики](../Assets/Settings/)
- [Скриншоты прохождения](../Preview/Darkroom/Screenshots/) · [Референсы](../Docs/Horror-Refs/) · [Обзорная картинка](../Docs/Horror-Refs/Overview.jpg)

## Настройка проекта

Рабочая ветка — `Misha`. Проект уже создан в корне репозитория. Второй проект в Unity Hub создавать не нужно. Ниже команды для PowerShell на Windows. Если какой-то шаг закончился ошибкой, остановись и проверь причину.

## 1. Подготовь компьютер

- Установи Git for Windows с Git LFS и Unity Hub. В Hub установи **Unity 6000.7.1f1** в стандартный каталог. Для сборки под конкретную платформу добавь её модуль через Hub. Точная версия всегда указана в [ProjectVersion.txt](../ProjectSettings/ProjectVersion.txt).
- Проверь `git --version` и `git lfs version`. У Матвея Git 2.56.0 и LFS 3.8.1. Совпадение патча Git необязательно.
- Проверь доступ к GitHub под своей учётной записью. Используй собственные имя и email для коммитов. Проверь их через `git config user.name` и `git config user.email`.

## 2. Получи общую основу один раз

Если клона ещё нет, из родительской папки выполни

```powershell
git clone --branch Misha https://github.com/MatveevGPT/game.git
cd game
```

Для существующего клона сразу открой терминал в корне. Закрой Unity, проверь `git status -sb`. При незавершённых изменениях сначала сохрани их в своей ветке. Для этой ручной синхронизации выполни

```powershell
git switch Misha
git lfs install --local
git fetch origin
git status -sb
git log --oneline HEAD..origin/Matvey
git diff --stat HEAD...origin/Matvey
```

Если локальная ветка расходится с `origin/Misha`, сначала согласуйте, как сохранить обе версии. Если проект и эти инструкции уже есть в твоей ветке, переходи к шагу 3.

**Только для согласованного первого переноса проекта** проверьте с Матвеем список коммитов и выберите общую исходную версию. Если согласовали всю показанную историю до `origin/Matvey`, выполни в чистой `Misha` команду `git merge --no-commit --no-ff origin/Matvey`. Если согласовали более ранний коммит, используй его хеш вместо имени ветки. Агенту для слияния требуется отдельное явное разрешение.

В старой версии `Misha` автор был указан прямо в `AGENTS.md`. При конфликте сохрани общие правила из версии Матвея с определением автора по ветке и перенеси свои уникальные дополнения. Проверь, что fetch выполняется только по запросу или перед одобренным push. После исправления выполни `git add AGENTS.md`. Другие конфликты разбирайте по файлам. Проверь `git status` и `git diff --cached --stat`. Если слияние в процессе и всё проверено, заверши его командой `git commit -m "Принять общий Unity-проект и правила разработки в Misha"`. Для отмены незавершённого слияния, начатого с чистой копии, используй `git merge --abort`.

## 3. Настрой клон и открой игру

```powershell
.\Tools\Setup-UnityGit.ps1
git lfs fetch origin HEAD
git lfs checkout
git lfs fsck
git config --local --get merge.unityyaml.driver
git check-attr merge -- Assets/Scenes/SampleScene.unity
```

Ожидай `Git LFS fsck OK`, путь к UnityYAMLMerge и `merge: unityyaml`. Повтори скрипт при смене редактора или клона. При нестандартном пути проверь [скрипт](../Tools/Setup-UnityGit.ps1) и [настройки Git](../Docs/Git.md).

В Unity Hub добавь с диска **корень** с папками Assets, Packages и ProjectSettings. Дождись восстановления пакетов. Версии прямых зависимостей берутся из [manifest.json](../Packages/manifest.json), вложенных — из [packages-lock.json](../Packages/packages-lock.json). Не обновляй их в одиночку и не копируй чужую Library.

Открой `Assets/Scenes/SampleScene.unity`. Проверь Console, запусти и останови Play Mode. В Project Settings должны быть включены Force Text и Visible Meta Files. Проверь `git status -sb`. Если редактор переписал настройки или пакеты, изучи разницу до коммита.

## 4. Подключи инструменты и договорись о работе

- [Настройка Codex, Unity MCP и Blender](Инструменты.md) нужна для агентной работы. Для запуска проекта достаточно первых трёх шагов.
- [Общие правила](../AGENTS.md) и [порядок работы над сценами и выпуском](../Docs/Workflow.md) действуют для обоих авторов. В начале задачи договоритесь, кто меняет каждую общую сцену. Переноси ассеты вместе с метаданными, проверяй `git lfs status`.
- Перед передачей задачи сообщи ветку, хеш, сцену, способ проверки и известные проблемы. Git выполняй через терминал. У агента нет разрешения на автоматические pull, merge или push. Перед каждой одобренной отправкой выполняется fetch.
- Дальнейшую совместную проверку проводите в `beta`. Оба тестируют один коммит. После двух одобрений оформляйте выпуск из `beta` через запрос на слияние. Прямые коммиты и push в `release` запрещены.
