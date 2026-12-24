# Git для Unity на Windows

В каждом новом клоне установите Git for Windows с Git LFS и ту же версию редактора через Unity Hub. Из корня репозитория в PowerShell выполните

```powershell
.\Tools\Setup-UnityGit.ps1
```

Скрипт настраивает LFS и Smart Merge только в текущем клоне. Версию берёт из `ProjectSettings/ProjectVersion.txt` в корне проекта. До создания проекта использует установленную у Матвея `6000.7.1f1`. При смене версии повторите настройку. Для вложенного проекта передайте версию явно через `-EditorVersion 6000.7.1f1`. Ожидается стандартный путь установки Unity Hub.

В Unity проверьте в Project Settings режимы **Force Text** для Asset Serialization и **Visible Meta Files** для Version Control. Храните в Git `Assets` вместе с файлами `.meta`, `Packages` и `ProjectSettings`. Перемещайте ассеты в редакторе, чтобы Unity сохранила ссылки. Перед коммитом проверьте `git status` и `git lfs status`. LFS применяется по расширению независимо от размера файла. Учитывайте квоты хранилища и трафика.

Smart Merge обрабатывает сцены и префабы при согласованном слиянии. Если возник конфликт, файл на диске может содержать исходное значение без маркеров конфликта. Проверьте `git status`, сравните обе версии через `git show :2:Assets/Level.unity` и `git show :3:Assets/Level.unity`, подставив свой путь. Согласуйте спорные правки и проверьте результат в Unity до добавления файла в индекс.
