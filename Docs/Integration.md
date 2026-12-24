# Подключение рабочего места на Windows

Откройте в Unity Hub корень репозитория в версии из `ProjectSettings/ProjectVersion.txt`. Сцена для проверки — `Assets/Scenes/SampleScene.unity`. Дождитесь импорта и компиляции. Пакет Unity Pipeline уже входит в проект.

Для работы через Codex на другом компьютере установите [официальный плагин Unity](https://github.com/Unity-Technologies/unity-agent-plugin) и зарегистрируйте встроенный MCP. Выполните в PowerShell один раз, если эти записи ещё не созданы.

```powershell
codex plugin marketplace add Unity-Technologies/unity-agent-plugin
codex plugin add unity@unity-agent-plugin
$unity = "$env:LOCALAPPDATA\Unity\bin\unity.exe"
codex mcp add unity -- $unity mcp --cli-tools
& $unity pipeline editors
```

Для управления сценой проверьте, что у нужного проекта `serverReachable` равно `true`. Если открыто несколько проектов, указывайте путь к нужному проекту при вызове Unity CLI.

## Blender для работы с моделями

На компьютере Матвея установлены Blender 4.5 LTS и [MCP for Blender](https://github.com/ahujasid/mcp-for-blender). Для повторения этой настройки на другом ПК с Blender 4.5 и uv выполните следующие команды.

```powershell
$env:PYTHONUTF8 = '1'
uv python install 3.12
uv tool install --python 3.12 mcp-for-blender==2.7.0
$bridge = Join-Path (uv tool dir --bin) 'mcp-for-blender.exe'
& $bridge install-addon --addons-dir "$env:APPDATA\Blender Foundation\Blender\4.5\scripts\addons"
codex mcp add blender --env PYTHONUTF8=1 --env DISABLE_TELEMETRY=true -- $bridge
```

В Blender включите Blender MCP в Preferences → Add-ons. Оставьте привязку к localhost. Дополнение позволяет выполнять Python в Blender, поэтому используйте его только с доверенными клиентами. Для проверки откройте Blender и попросите Codex перечислить объекты сцены.

Проверьте регистрации командой `codex mcp list`. После подключения откройте новый диалог Codex. Если инструменты не появились, перезапустите приложение. Настройки Codex и Blender локальны для каждого участника.
