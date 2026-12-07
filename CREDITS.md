# Credits

| Ассет | Файл | Автор / источник | Лицензия |
|---|---|---|---|
| Шрифт Lobster (заголовки, кнопки) | `Krakatuk/Assets/Resources/Fonts/Lobster-Regular.ttf` | The Lobster Project Authors (Pablo Impallari), Google Fonts | SIL OFL 1.1 (`Lobster-OFL.txt` рядом) |
| Иконки клавиш, мыши, тача (Input Prompts 1.5A) | `Krakatuk/Assets/Resources/Sprites/Keys/` | Kenney (kenney.nl), через opengameart.org/content/input-prompts | CC0 (`Kenney-License.txt` рядом) |
| Текстура досок Planks037A | `art_raw/textures/ambientcg_Planks037A.jpg` → `mini_board.png`, `mini_hole.png` (`tools/make_props.py`) | ambientCG (ambientcg.com) | CC0 |
| Шрифт Inter SemiBold | `Krakatuk/Assets/Resources/Fonts/Inter-SemiBold.ttf` | The Inter project authors (rsms.me/inter), копия из поставки Unity 6000.6 | SIL OFL 1.1 (`Inter-LICENSE.txt` рядом) |

## Сгенерировано ИИ
Спрайты: Google Gemini (Nano Banana), промпты в `ART_PROMPTS.md`. Исходники — `art_raw/`, обработка (удаление фона, нарезка) — `tools/process_art.py` → `Krakatuk/Assets/Resources/Sprites/`.

| Файл | Источник |
|---|---|
| nutcracker_A1 (исходник, больше не в игре) | `art_raw/nutcracker_A1.png`, AI-generated (Gemini) |
| nut_hazel, nut_walnut, nut_almond, nut_coconut (+ `_cracked`) | AI-generated (Gemini) |
| mini_cup | нарисован скриптом `tools/make_props.py` (своя работа) |

## Recraft (AI-generated)
Генератор Recraft (recraft.ai), модель V4.1 Vector, свой стиль с референсом `art_raw/nutcracker_A1.png`. Промпты в `ART_PROMPTS.md` (раздел «Итерация 3»). Исходники в `art_raw/recraft/`, обработка в `tools/process_recraft.py`.

| Файл | Источник |
|---|---|
| nutcracker_head / nutcracker_jaw | из `art_raw/recraft/nutcracker_head_B.png`, AI-generated (Recraft) |
| room_tree, room_star, room_garland, room_clock, room_clock_pendulum, room_fireplace, room_fire, room_window, room_gifts, room_rug | AI-generated (Recraft) |
| mini_mouse, mini_soldier | AI-generated (Recraft) |
