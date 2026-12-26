# Проявочная

Откройте [Proyavochnaya.unity](../Assets/Game/Darkroom/Proyavochnaya.unity) в Unity 6000.7.1f1. Геометрия создаётся при запуске. Чтобы видеть её в Scene, выберите **Darkroom → View → Hall**. Четыре ракурса и кнопка обновления доступны вверху Scene. Изменения в объектах временного предпросмотра исчезают после обновления.

## Как проверить

**Показ · 5 скримеров** в Scene или **Darkroom → Watch walkthrough (5 scares)** запускает автоматическое прохождение в Play Mode. Будут резкие звуки и смены освещения. Громкость скримеров в показе снижена. Esc в Game останавливает показ. Обычная кнопка Play запускает ручное прохождение.

Маршрут проходит через витрину, кассу, лабораторию и дверь в архив. Контроллер игрока обходит стойку и возвращается к стеллажу после печати. Автопоказ вызывает действия программно и проверяет доступность цели. Работу клавиш и ощущение от управления проверьте вручную.

1. Переверните табличку у входа. За стеклом появляется птица.
2. Возьмите конверт на стойке. Из-за кассы поднимается Оракул.
3. Включите свет слева в лаборатории. В красном свете появляется Архивариус.
4. Напечатайте три снимка. Сначала на фото стеллаж, затем дверь № 04, затем фигура. Когда уберёте третий снимок, портрет оживёт.
5. Вернитесь за стойку, отодвиньте стеллаж, откройте дверь и подойдите к фигуре до появления финального титра.

WASD и мышь управляют движением и обзором. Shift ускоряет шаг, E активирует цель, F включает фонарь, V переключает эффект плёнки, H скрывает подсказки. Tab открывает отпечатки, A и D листают их. В меню Esc клавиша M меняет громкость испугов.

При успешной проверке консоль выводит `DARKROOM TEST: 7 cues=31 prints=3`. Число 31 означает пять установленных флагов. Четырнадцать контрольных кадров сохраняются в `Builds/EditorReview`. В Windows-плеере для показа используются вместе `-darkroomTest -darkroomWatch`, кадры пишутся рядом с exe. Файлы в Builds локальные.

## Работа с моделями и светом

- В [Marionettes.py](../Tools/Marionettes.py) описана геометрия оригинальных персонажей. Скрипт перегенерирует оба FBX. Сохраните ручные правки отдельно перед перегенерацией. Узлы Skull и Mandible нужны для анимации.
- Для просмотра из корня проекта запустите в новом процессе `blender --background --factory-startup --python Tools/ReviewMarionettes.py`. Откройте `Builds/Marionettes.blend`. Рядом сохраняется рендер Workbench. Финальные материалы применяются в Unity.
- Если менялась неподвижная геометрия, обновите предпросмотр, выберите **Darkroom → Export lighting geometry** и запустите `blender --background --factory-startup --python Tools/BakeNight.py`. Обновите Assets и предпросмотр. Сохраняйте Lighting.bytes вместе с изменениями сцены.

## Источники

Персонажи собраны в Blender. Для концептов использовались предпросмотры Meshy `01a2aa52-15ee-73f4-85b6-181609b592bd` и `01a2aa53-6039-73a5-8c40-dbf5f9fc459e`. Экспорт Meshy в проект не включён. Для афиш и снимков использовался ImageGen, для семи звуковых файлов, включая фоновый дождь, использовался Sound. Референсы из Docs/Horror-Refs остаются вне игры.

IBM Plex Mono и Russo One поставляются с [лицензиями OFL](Licenses/). Для внешних материалов, реквизита и панорамы использованы следующие ресурсы [Poly Haven по лицензии CC0](https://polyhaven.com/license).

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
