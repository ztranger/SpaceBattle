# Графика меню Star Draft

В [папке Menu](../Assets/SpaceBattle/Game/Resources/Menu) лежат отдельные PNG со своими настройками импорта. Фон заполняет экран с сохранением пропорций. Для кнопок и панелей используется Unity UI Image в режиме Sliced. При замене спрайтов сохраните имена файлов и проверьте границы в Sprite Editor. Подписи и значения игра берёт из локализации и профиля игрока.

| Файлы | Где используются |
| --- | --- |
| Orbit, Wordmark | Космический фон и логотип |
| Launch, Confirm | Золотая и бирюзовая кнопки |
| Active, Panel | Активная и обычная карточки |
| Trophy, Credits, Lock | Трофеи, кредиты и закрытые корабли |
| Cores | Ядра в ангаре и в наградах; нарисованы кодом под стиль Credits |
| Commander, Duel, Upgrade | Знак командора, дуэль и доступное улучшение |
| Hull, Damage, Range | Характеристики корабля |
| Settings | Вход в настройки; нарисована кодом под стиль Lock |

## Исходные запросы для встроенного ImageGen

### Фон

Use case: stylized-concept. A finished borderless 16:9 landscape background painting for Star Draft, an optimistic, vibrant, premium 2D mobile space strategy game with colorful cel shaded ship sprites. Only the environment. Vast deep midnight navy starfield with an elegant sweeping ultramarine and teal nebula and wisps of luminous purple. A large shadowed blue planet with a razor-thin glowing ice cyan atmosphere and a few scattered golden city lights on its dark side curves up diagonally from bottom left occupying the lower third, a small brilliant warm apricot sunrise just peeks over the horizon near the LEFT edge. Several small faraway drifting faceted asteroid silhouettes frame the far edges. A tiny pale lavender crescent moon in the upper middle distance. Fine pinpoints of stars and a few delicate four-point sparkle stars. Rich hand painted animation background art, bold graphic value shapes, gentle gradients, detailed highlights and atmospheric depth. Keep most of the picture dark for overlaying game sprites: in particular the middle and upper-left are calm deep inky blue negative space with sparse stars. Have the brightest details around the edges. No ships, no text, no interface, no lettering, no logo, no frame.

### Лист иконок

Use case: stylized-concept. A square transparent PNG GAME ICON SPRITE SHEET. Exactly NINE individual icons on evenly spaced strict 3 columns by 3 rows grid, identical visual scale with generous transparent padding between all items. Each icon fits the middle 75 percent of its own square cell. Transparent negative spaces. No background, no outer frame, no dividing grid, no glow outside icons, no text, no numbers. Premium casual mobile game space fleet command icon art. Very clean bold chunky cel shaded, glossy bevels, crisp dark navy outlines, bright colored rim highlights, simple symmetrical silhouettes that read at tiny size. Coordinated palette. Row one left: shiny yellow gold trophy cup with a star. Row one middle: short stack of shiny gold hexagonal sci-fi currency coins with a diamond imprint. Row one right: a steel blue closed padlock. Row two left: lavish winged gold and blue admiral rank medal with a central golden star and royal blue ribbons. Row two middle: a teal blue sci-fi plated shield. Row two right: bright red missile with a golden flame tilted up to the right. Row three left: futuristic cyan targeting crosshair scope. Row three middle: a chunky green double upwards chevron arrow upgrade icon. Row three right: two crossed white futuristic energy swords with blue handles. All nine icons centered separately in cells, evenly spaced, do not overlap.

### Лист кнопок и панелей

Use case: stylized-concept. A TRANSPARENT PNG game UI sprite sheet for a polished colorful space strategy mobile game. Square canvas. EXACTLY FOUR blank, long horizontal rectangular button bases with clipped corners, stacked vertically, perfectly aligned, equal width and equal height. Front view, orthographic, no perspective. Each is about 88% of the image width and 17% of the image height. Large fully transparent gaps between all four assets and transparent padding around edges. No words, no decoration in center, each has a completely blank spacious center area for adding text later. Clean crisp 2D vector-like cel shaded sci-fi game art, elegant bevel highlights and strong deep navy outer outlines, mirrored accents ONLY on the left and right ends.
Top button: luminous rich golden yellow to tangerine gradient glossy button with golden highlights, chunky beveled lower lip and small angled bright dash accents near both ends.
Second button: same design but luminous turquoise mint cyan gradient and darker teal lower lip.
Third button: a dark deep ocean blue subtle gradient panel with a thin vivid cyan rim, restrained highlights, minimalist, very small angled corner cuts.
Bottom button: a very dark midnight navy panel, thin desaturated steel blue border, simple and sleek.
Very important: full, solid, opaque button faces, absolutely no text, no icons, no symbols, no logos, no external glow or cast shadows. Four distinct separate assets.

### Логотип

Use case: logo-brand. Design the finished, eye-catching horizontal game title wordmark "STAR DRAFT" on genuine transparent background, for a colorful 2D fleet strategy game. Exact text: STAR DRAFT in a SINGLE horizontal line, not stacked. Wide landscape canvas. Bold very legible custom angular slightly forward slanted arcade sci-fi block letters. The word STAR is icy white metallic with pale blue highlights, DRAFT is brilliant warm yellow gold with orange bevels, navy blue chunky beveled outlines and narrow cyan rim. A subtle starburst glint, an elegant thin orbital swoosh sweeping under the letters with a tiny four pointed star, simple, streamlined and memorable. The lettering is the star of this design, wordmark fills canvas width. Straight-on front view, clean sharp vector-like cel shading that works at mobile scale. No taglines, no extra words, no emblem above or below, no background or background decoration.
