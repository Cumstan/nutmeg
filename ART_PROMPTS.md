# ART_PROMPTS — спрайты «Кракатука»

Промпты на английском: генераторы точнее понимают английский.

## Порядок работы
1. Сначала генерируем **только A1 (Щелкунчик)**. Это эталон стиля, его утверждаем первым.
2. Остальные ассеты генерируем **с A1 как референсом** (прикрепить картинку и написать «match the style of the reference image»). Блок STYLE вставляем в каждый промпт без изменений.
3. Прозрачный фон включаем опцией генератора (transparent background), а не словами в промпте. После генерации открываем PNG и проверяем, что вместо прозрачности не нарисована серо-белая «шахматка».
4. Размеры приводим в Krita. Стороны делаем кратными 4: так WebGL сожмёт текстуры без проблем.
5. Каждый файл записываем в `CREDITS.md`: имя, генератор, дата, «AI-generated».

## Технические рамки (Unity)
- Экран 1920×1080, ортокамера size 5 → 108 px на 1 юнит. В Unity Pixels Per Unit = 108.
- Фильтрация Bilinear, без mipmaps, сжатие Normal Quality.
- Стиль векторный, не пиксель-арт. Чёткий контур помогает на маленьких экранах.

---

## STYLE — общий блок, вставлять в каждый промпт
```
Style: flat vector game art, clean bold dark-brown outlines of even width, soft cel shading with one highlight and one shadow tone, painted wooden toy look with subtle wood grain, warm Christmas palette: deep red #B3202A, gold #E8B33A, dark pine green #1F4D3A, cream #F3E6C8, dark walnut brown #3B2418. Light from top-left. Simple readable silhouette. No text, no letters, no logo, no watermark, no signature, no frame, no extra objects.
```

---

## A. Персонаж

### A1. Щелкунчик — эталон стиля (генерировать первым)
```
Game sprite of a classic wooden Nutcracker soldier toy, front view, standing straight, full body, symmetrical. Tall black busby hat with gold trim, red uniform jacket with gold buttons and epaulettes, white beard and moustache, big determined eyes, rectangular wide mouth CLOSED, square lower jaw clearly separated by a dark line so it can be cut out. Arms at the sides. Centered, full figure visible with margin around it.
[STYLE]
Output: portrait 1024x1536, transparent background.
```
**Обработка в Krita:** вырезать нижнюю челюсть (часть под линией рта вместе с бородой) в отдельный слой.
- `nutcracker_body.png`: тело, на месте челюсти закрасить тёмную «пасть»
- `nutcracker_jaw.png`: челюсть, pivot — верхний край по центру
В игре челюсть опускается для приёма ореха и поднимается при сжатии.

### A2. Щелкунчик — эмоции (по желанию, для экрана результата)
Тот же A1 как референс:
```
Same Nutcracker character as the reference image, identical proportions, colors and outline. Change only the face: [VARIANT]. Front view, full body.
[STYLE]
Output: 1024x1536, transparent background.
```
VARIANT:
- `triumphant, holding a wooden sabre raised high` → победа
- `sad, one front tooth missing, jaw slightly crooked` → поражение

---

## B. Орехи (каждый: целый + расколотый)
Общий шаблон, A1 — референс стиля:
```
Single game item sprite: [NUT], centered, slight three-quarter view, large and readable, fills 80% of the canvas.
[STYLE]
Output: 512x512, transparent background.
```
Для расколотой версии:
```
The same [NUT] as the reference, now cracked open into two shell halves slightly apart, the kernel visible between them, a few tiny shell fragments. Same size, angle and colors.
[STYLE]
Output: 512x512, transparent background.
```

| Файл | [NUT] |
|---|---|
| `nut_hazel` / `_cracked` | a round hazelnut with a light cap, smooth light-brown shell |
| `nut_walnut` / `_cracked` | a walnut with a wrinkled, ridged brown shell |
| `nut_almond` / `_cracked` | a pointed almond in a pitted beige shell |
| `nut_coconut` / `_cracked` | a small hairy coconut with three dark eyes at the top |
| `nut_krakatuk` / `_cracked` | a legendary giant golden walnut with glowing gold veins and tiny sparkles, looks impossibly hard, a small miner's helmet with a headlamp sits on top of it (easter egg: Karaganda coal-mining city) |

### B2. Раздавленное ядро (перебор), одно на все орехи
```
Game sprite: a crushed nut kernel smashed flat into crumbs and shell dust, sad-looking mess, a few broken shell shards.
[STYLE]
Output: 512x512, transparent background.
```

---

## C. Фон

### C1. Гостиная — основной фон (без прозрачности)
```
Game background, side view, cozy 19th-century living room on Christmas Eve at night. A large decorated Christmas tree on the right with warm glowing candles and ornaments, wrapped presents under it, a fireplace with soft orange glow on the left, a tall grandfather clock in the background showing almost midnight, frosted window with falling snow. The center and lower-middle area is calm, darker and less detailed (gameplay happens there). Slightly desaturated so foreground sprites stand out.
[STYLE]
Output: 1920x1080, landscape, no characters.
```

### C2. Фон для босса (вариант C1)
C1 как референс:
```
Same living room as the reference, but at midnight: clock strikes twelve, room bathed in cold blue moonlight, the Christmas tree has grown huge, ominous shadows of mice on the walls. Same composition and style.
[STYLE]
Output: 1920x1080.
```

---

## D. UI и мелочи

### D1. Зуб — иконка жизни (целый + сломанный)
```
Small game UI icon: a single white cartoon tooth, simple shape, thick outline. [второй вариант: the same tooth cracked in half with a zigzag break]
[STYLE]
Output: 256x256, transparent background.
```

### D2. Осколки скорлупы для частиц
```
Sprite sheet of 4 small separate brown nutshell shards of different shapes, evenly spaced in a single row, not touching.
[STYLE]
Output: 1024x256, transparent background.
```
Нарезать на 4 картинки 256×256 в Krita (генератор не выдерживает ровную сетку).

### D3. Панель для меню и результатов
```
Empty decorative game UI panel: rectangle of dark polished wood with a thin gold ornamental border and small holly leaves in the corners, plain empty center.
[STYLE]
Output: 1024x768, transparent background outside the panel.
```
В Unity настроить как 9-slice: углы с остролистом не тянутся.

### D4. Мышиный король — заставка поражения (по желанию)
```
Game illustration of the seven-headed Mouse King: a grey mouse in a tiny golden crown on each of seven heads, red royal cloak, wooden sabre, menacing but cartoonish and funny, full body, front view.
[STYLE]
Output: 1024x1024, transparent background.
```

---

## Делаем кодом, не генерируем
- **Название игры и все надписи:** TMP-текст, потому что генераторы коверкают буквы, а надписи нужны на трёх языках.
- **Шкала силы и зелёная зона:** прямоугольники UI, чтобы управлять ими из кода.
- **Кнопки:** панель D3 или однотонные с обводкой.

## Пасхалки — где спрятать
- Шахтёрская каска на Кракатуке (B, есть в промпте).
- Надпись «Қарағанды» на коробке с подарком под ёлкой: накладываем TMP-текстом поверх фона, не генерируем.
- В подсказке о Кракатуке: «Твёрдый, как карагандинский уголь».

---

# Итерация 3: Recraft

**Генератор: Recraft** (recraft.ai). Стиль выбираем «Vector art» или «Digital illustration», в каждый промпт вставляем блок STYLE.
- Прозрачный фон: после генерации нажимаем **Remove background**, скачиваем **PNG**. Шахматки быть не должно.
- Референс стиля: `art_raw/nutcracker_A1.png`, загрузить в «Style / Image reference».
- Сохранять в `art_raw/recraft/<имя>.png`. Имена файлов указаны в заголовках ниже.

**Анимация кадрами не нужна.** Всё двигаем кодом, поэтому подвижные части генерируем отдельными картинками:
| Вещь | Что двигается | Отдельные слои |
|---|---|---|
| Часы | маятник качается, стрелка крутится | `room_clock` (корпус без маятника и стрелок) + `room_clock_pendulum` |
| Камин | огонь мерцает | `room_fireplace` (пустой очаг) + `room_fire` |
| Гирлянда | лампочки мигают | `room_garland`: лампочки мигают свечением поверх, его рисует код |
| Окно | снег падает | `room_window` (без снежинок, снег рисует код) |
| Ёлка, звезда | лампочки мигают, звезда покачивается | `room_tree` без звезды + `room_star` |
| Мышь, солдатик | выскакивают из норки | статичные картинки, «выскок» делает код масштабом |

---

## A3. Щелкунчик: только голова и челюсть, без тела → `nutcracker_head_B`
```
Game sprite: the HEAD ONLY of a classic wooden Nutcracker soldier toy, front view, symmetrical, no body, no neck, no shoulders. Tall black busby hat with gold trim and a gold plume, big determined eyes, red cheeks, white bushy moustache. The mouth is a wide rectangular opening, CLOSED, with a row of upper teeth and a row of lower teeth. Below the mouth a square wooden lower jaw block with a white beard, separated from the upper head by a perfectly straight horizontal dark gap across the whole face width, so the jaw can be cut off as a separate piece. Centered, generous empty margin around.
[STYLE]
Output: portrait 1024x1536, transparent background.
```
Нарезка скриптом по линии зазора: верх → `nutcracker_head`, низ (челюсть с бородой) → `nutcracker_jaw`.

---

## E. Комната Щелкунчика (все с прозрачным фоном, кроме E0)

### E0. Пустая комната — фон → `room_bg` (без прозрачности)
```
Game background, cozy Victorian living room at night, straight-on view of one wall: deep red striped wallpaper, dark wooden wainscoting along the bottom third, dark polished wooden floor, warm dim lighting. EMPTY room: no furniture, no tree, no windows, no decorations, no people. Lower center slightly darker so characters stand out.
[STYLE]
Output: landscape 1920x1080, no transparency.
```

### E1. Гирлянда → `room_garland`
```
Game sprite: a long horizontal Christmas string of lights hanging in three gentle swags, dark green wire, round glowing bulbs in red, gold, green and blue, evenly spaced. Wide and thin, isolated.
[STYLE]
Output: 2048x256, transparent background.
```

### E2. Ковёр → `room_rug`
```
Game sprite: an oval Persian-style rug seen from a low front angle (flattened ellipse), deep red with a gold border and simple cream ornament, slight soft shadow. Isolated.
[STYLE]
Output: 1536x384, transparent background.
```

### E3. Окно → `room_window`
```
Game sprite: a tall wooden window with a cross-shaped frame and a wide sill, outside a dark blue winter night sky with a full moon and snowy rooftops far away. NO falling snowflakes. Isolated window only.
[STYLE]
Output: 768x1024, transparent background.
```

### E4. Подарки → `room_gifts`
```
Game sprite: a small pile of three wrapped Christmas presents: a big blue box, a medium red box, a small green box on top, each with a gold ribbon and bow. Isolated.
[STYLE]
Output: 768x640, transparent background.
```

### E5. Часы → `room_clock` + `room_clock_pendulum`
```
Game sprite: a tall wooden grandfather clock, front view, cream clock face with Roman numerals and NO hands, a glass window in the lower case showing an EMPTY dark interior (no pendulum). Isolated.
[STYLE]
Output: 512x1280, transparent background.
```
```
Game sprite: a single brass clock pendulum: a thin vertical gold rod with a round shiny gold disc at the bottom, front view. Isolated.
[STYLE]
Output: 256x768, transparent background.
```

### E6. Камин → `room_fireplace` + `room_fire`
```
Game sprite: a classic stone fireplace with a dark wooden mantel shelf, front view, the hearth opening is EMPTY and dark (no fire, no logs). Isolated.
[STYLE]
Output: 1024x896, transparent background.
```
```
Game sprite: a cozy fire on two crossed logs, bright orange and yellow flames, front view. Isolated.
[STYLE]
Output: 512x512, transparent background.
```

### E7. Ёлка → `room_tree`
```
Game sprite: a full decorated Christmas tree in a red pot, front view, symmetrical cone shape, dark green layered branches, red and gold glass balls, small warm lights. NO star or topper on the top — the top is a bare tip. Isolated.
[STYLE]
Output: 1024x1536, transparent background.
```

### E8. Звезда → `room_star`
```
Game sprite: a five-pointed gold Christmas tree star with a soft glow, front view. Isolated.
[STYLE]
Output: 512x512, transparent background.
```

---

## F. Мини-игры

### F1. Мышь из норки → `mini_mouse`
```
Game sprite: a mischievous grey mouse from the Mouse King's army peeking out, head and front paws only, front view, big round ears with pink inside, black beady eyes, pink nose, a tiny gold crown tilted on its head, sly grin. Isolated.
[STYLE]
Output: 512x512, transparent background.
```

### F2. Оловянный солдатик → `mini_soldier`
```
Game sprite: a friendly tin toy soldier, upper body only (from the waist up), front view, red coat with white crossed belts and gold buttons, tall black shako hat with a gold badge, rosy cheeks, holding a small drum. Cute and clearly friendly. Isolated.
[STYLE]
Output: 512x640, transparent background.
```

### F3. Подарок-буст, 4 цвета → `mini_gift_pink`, `mini_gift_blue`, `mini_gift_green`, `mini_gift_gold`
```
Game sprite: a single square wrapped Christmas present, front view, solid {pink | light blue | green | gold} wrapping paper, cream ribbon cross and a big bow on top, the center of the front face is plain and empty (an icon will be drawn there). Isolated.
[STYLE]
Output: 512x512, transparent background.
```

### F4. Норка → `mini_hole`
```
Game sprite: a mouse hole cut into a wooden board seen from a low front angle: a dark oval opening with a rough splintered wooden rim. Isolated.
[STYLE]
Output: 512x256, transparent background.
```

### F5. Доска для мини-игр → `mini_board`
```
Game sprite: a large horizontal wooden plank board made of five warm brown planks, framed with a thin gold rim and small gold nails in the corners, front view, flat, a little worn. Isolated.
[STYLE]
Output: 1920x1024, transparent background.
```
