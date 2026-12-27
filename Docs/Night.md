# Проявочная

Откройте [Proyavochnaya.unity](../Assets/Game/Darkroom/Proyavochnaya.unity) в Unity 6000.7.1f1. Геометрия создаётся при запуске. Чтобы видеть её в Scene, выберите **Darkroom → View → Hall**. Вверху Scene доступны шесть ракурсов и кнопка обновления. «Фасад» и «Диван» показывают отделку мебели крупно. Изменения в объектах временного предпросмотра исчезают после обновления.

## Как проверить

**Обычная игра (Play)**. Архивариус выглядывает из лаборатории, отступает под взглядом, может пересечь проём после печати и уходит в конце коридора. Момент встречи зависит от движения и направления взгляда. Чтобы проверить этот маршрут в отдельной сборке Windows, запустите `Darkroom.exe -darkroomTest -darkroomVisitorTest`. Тест сохраняет кадры рядом с exe и проверяет три отпечатка и выход из коридора.

### Автопоказ Матвея

**Показ · 5 скримеров** в Scene или **Darkroom → Watch walkthrough (5 scares)** запускает автоматическое прохождение в Play Mode. Будут резкие звуки и смены освещения. Громкость скримеров в показе снижена. Esc в Game останавливает показ. Обычная кнопка Play запускает ручное прохождение.

Маршрут проходит через витрину, кассу, лабораторию и дверь в архив. Контроллер игрока обходит стойку и возвращается к стеллажу после печати. Автопоказ вызывает действия программно и проверяет доступность цели. Работу клавиш и ощущение от управления проверьте вручную.

1. Переверните табличку у входа. За стеклом появляется птица.
2. Возьмите конверт на стойке. Из-за кассы поднимается Оракул.
3. Включите свет слева в лаборатории. В красном свете появляется Архивариус.
4. Напечатайте три снимка. Сначала на фото стеллаж, затем дверь № 04, затем фигура. Когда уберёте третий снимок, портрет оживёт.
5. Вернитесь за стойку, отодвиньте стеллаж, откройте дверь и подойдите к фигуре до появления финального титра.

WASD и мышь управляют движением и обзором. Shift ускоряет шаг, E активирует цель, F включает фонарь, V переключает эффект плёнки, H скрывает подсказки. Tab открывает отпечатки, A и D листают их. В меню Esc клавиша M меняет громкость испугов.

При успешной проверке консоль выводит `DARKROOM TEST: 7 cues=31 prints=3`. Число 31 означает пять установленных флагов. Шестнадцать контрольных кадров, включая counter и settee, сохраняются в `Builds/EditorReview`. В Windows-плеере для показа используются вместе `-darkroomTest -darkroomWatch`, кадры пишутся рядом с exe. Файлы в Builds локальные.

## Работа с моделями и светом

- В [Marionettes.py](../Tools/Marionettes.py) описана геометрия оригинальных персонажей. Скрипт перегенерирует оба FBX. Сохраните ручные правки отдельно перед перегенерацией. Для обоих персонажей сохраните Skull, Mandible и OpticL/R. Архивариусу также нужны ArmL/R, WristL/R и LegL/R, Оракулу нужны RingL/R. В локальных координатах Unity положительная ось X направлена к деталям с суффиксом L.
- Для просмотра из корня проекта запустите в новом процессе `blender --background --factory-startup --python Tools/ReviewMarionettes.py`. Откройте `Builds/PuppetStudy.blend` и нажмите пробел для проверки шарниров. В этом файле записан отдельный цикл из 120 кадров. В игре позы зависят от позиции игрока и текущего события. Рядом сохраняется рендер Workbench. Финальные материалы применяются в Unity.
- Для кассы, светильника и вентилятора запустите в отдельном процессе Blender 4.5 команду `blender --factory-startup --python Tools/Salon.py`. Скрипт последовательно показывает изготовление деталей, перезаписывает Ledger.fbx, Opaline.fbx и Rotor.fbx, затем сохраняет локальный файл Builds/Salon.blend.
- Для корпусной мебели запустите в отдельном процессе `blender --factory-startup --python Tools/Joinery.py`. Скрипт создаёт Counter.fbx, ArchiveCase.fbx и локальный Builds/Casework.blend. Команда `blender --factory-startup --python Tools/Joinery.py -- --chairs` создаёт Settee.fbx, ThrowPillows.fbx, FlowerStand.fbx и Builds/Furniture.blend. Команды перезаписывают сгенерированные файлы. Сохраняйте ручные изменения отдельно.
- Если менялась неподвижная геометрия, обновите предпросмотр, выберите **Darkroom → Export lighting geometry** и запустите `blender --background --factory-startup --python Tools/BakeNight.py`. Обновите Assets и предпросмотр. Экспорт формирует Room.bin и Reflectance.bin в Builds. Повторите экспорт перед расчётом, если менялись материалы. Сохраняйте Lighting.bytes, Contact.bytes и Bounce.bytes вместе с изменениями сцены.

## Визуальная проверка

В зале проверьте блики на стекле при движении камеры, тени вентилятора на потолке, положение напечатанных карточек на столе и доступ к двери при обходе штатива. В лаборатории проследите за листом между валами. После открытия архива следите за взглядом Архивариуса и движением рук при броске. Через H можно убрать интерфейс. V переключает обработку плёнки.

Для проекта с собственными шейдерами Emulsion и Tape используются карты глубины восьми источников, объём затенения 128 × 50 × 160, поле отражённого света 64 × 25 × 80 и рассеивание яркого света в камере. Для проверки использовались руководства Unity `craft-game-floors.md`, `scene-lighting.md`, `character-motion.md`, `visual-scorecard.md`, `unity-cli.md`, `integration-advanced.md`, локальная справка Input System `Actions.md` и [введение в постобработку URP](https://docs.unity3d.com/6000.0/Documentation/Manual/urp/integration-with-post-processing.html).

При пересчёте освещения проверьте, что цветовые данные для отскока хранятся в линейном пространстве. Для обивки и ковра в Unity карты Diffuse читаются как sRGB, а nor_gl и arm как линейные данные. Свет от подвижных объектов в статическое поле не попадает.

## Источники

Персонажи собраны в Blender. Для концептов использовались предпросмотры Meshy `01a2aa52-15ee-73f4-85b6-181609b592bd` и `01a2aa53-6039-73a5-8c40-dbf5f9fc459e`. Экспорт Meshy в проект не включён. Для афиш и снимков использовался ImageGen, для семи звуковых файлов, включая фоновый дождь, использовался Sound. Референсы из Docs/Horror-Refs остаются вне игры.

IBM Plex Mono и Russo One поставляются с [лицензиями OFL](Licenses/). Для внешних материалов, реквизита и панорамы использованы следующие ресурсы [Poly Haven по лицензии CC0](https://polyhaven.com/license).

- [brown_leather](https://polyhaven.com/a/brown_leather)
- [dirty_carpet](https://polyhaven.com/a/dirty_carpet)
- [decrepit_wallpaper](https://polyhaven.com/a/decrepit_wallpaper)
- [old_linoleum_flooring_01](https://polyhaven.com/a/old_linoleum_flooring_01)
- [american_walnut_veneer](https://polyhaven.com/a/american_walnut_veneer)
- [grey_plaster_02](https://polyhaven.com/a/grey_plaster_02)
- [desk_lamp_arm_01](https://polyhaven.com/a/desk_lamp_arm_01)
- [television_02](https://polyhaven.com/a/television_02)
- [portable_cassette_player](https://polyhaven.com/a/portable_cassette_player)
- [vintage_video_camera](https://polyhaven.com/a/vintage_video_camera)
- [potted_plant_02](https://polyhaven.com/a/potted_plant_02)
- [mid_century_lounge_chair](https://polyhaven.com/a/mid_century_lounge_chair)
- [wall_clock](https://polyhaven.com/a/wall_clock)
- [vintage_wooden_drawer_01](https://polyhaven.com/a/vintage_wooden_drawer_01)
- [industrial_wall_lamp](https://polyhaven.com/a/industrial_wall_lamp)
- [security_camera_01](https://polyhaven.com/a/security_camera_01)
- [cobblestone_street_night](https://polyhaven.com/a/cobblestone_street_night)
