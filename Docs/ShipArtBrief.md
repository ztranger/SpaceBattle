# Star Draft: описания кораблей для генерации изображений

Файл самодостаточный: его можно целиком передать агенту, который генерирует картинки.
Промпты на английском, пояснения на русском.

## Задание агенту

Сгенерируй 12 изображений, по одному на корабль. Это игровые спрайты для мобильного
автобаттлера в космосе: один и тот же рисунок стоит на карточке и в бою, где он очень
мелкий (несколько десятков пикселей). Поэтому силуэт важнее деталей.

1. Промпт для корабля = **общий стиль** + **промпт корабля** + **чего не должно быть**.
2. Сначала сделай корабль 0 «Искра». Когда стиль получился, используй эту картинку как
   стилевой референс для остальных, чтобы набор выглядел единым.
3. Формат: PNG, 1024×1024, прозрачный фон. Если модель не умеет прозрачность, попроси
   ровный фон без градиента и вырежи его: `#00FF00` для кораблей 3, 5, 9, 11 и `#FF00FF`
   для остальных.
4. Один корабль на картинке, даже если в игре он летает звеном.
5. Имя файла указано у каждого корабля.

## Общий стиль (добавлять в каждый промпт)

```text
2D mobile game sprite of a single spaceship, strict top-down orthographic view, nose pointing straight up, perfectly symmetrical left to right, centered. The ship fits fully inside the square frame, its longest side fills about 88% of it. Clean flat vector sci-fi style: large simple geometric shapes, crisp edges, 3 to 4 flat tones per color, no outlines, small neon accents. Optimistic space-opera mood, sleek and friendly, not grim. Soft even lighting with no directional shadow. Bold, instantly readable silhouette that still works at 48 pixels. Few large details instead of many small ones. Engine glow is short and tight to the nozzles. Transparent background.
```

## Чего не должно быть (добавлять в каждый промпт)

```text
No text, letters, numbers, logos or flags. No background, stars, planets, ground shadow, frame or UI. No perspective or tilted angle, no photorealism, no 3D render look, no thin noisy panel lines. No weapon fire, long exhaust trails, smoke or explosions. No pilots or characters. Only one ship.
```

## Сводка

| ID | Корабль | Роль | Силуэт в двух словах | Основной | Блик | Тень |
|---:|---------|------|----------------------|----------|------|------|
| 0 | Искра / Spark | Рой | маленький ромб | `#5AEDD3` | `#BAF7ED` | `#307578` |
| 1 | Стриж / Swift | Перехватчик | птица-серп | `#8DBCFF` | `#CFE3FF` | `#45608A` |
| 2 | Бастион / Bastion | Броненосец | широкий щит | `#FBC168` | `#FDE5C0` | `#73624B` |
| 3 | Копьё / Lance | Снайпер | тонкая игла | `#C2A2FF` | `#E5D8FF` | `#5B558A` |
| 4 | Вектор / Vector | Эскорт | стрелка с двумя гондолами | `#D8E46B` | `#EFF4C1` | `#65714C` |
| 5 | Пульсар / Pulsar | Дредноут | молот с круглым ядром | `#FF8EAF` | `#FFD0DD` | `#754D69` |
| 6 | Оса / Wasp | Рой | насекомое, 4 крыла | `#78DCAA` | `#C6F0DB` | `#3C6E67` |
| 7 | Фантом / Phantom | Перехватчик | гранёный бумеранг | `#78A0E6` | `#C6D7F5` | `#3C5580` |
| 8 | Цитадель / Citadel | Броненосец | восьмиугольная крепость | `#F0AA6E` | `#F9DBC2` | `#6F594E` |
| 9 | Разлом / Rift | Снайпер | камертон | `#A88CF0` | `#DACFF9` | `#504C84` |
| 10 | Эгида / Aegis | Эскорт | корпус между двумя дугами | `#C6E082` | `#E7F2CB` | `#5D6F56` |
| 11 | Левиафан / Leviathan | Дредноут | кит | `#F07896` | `#F9C6D3` | `#6F445E` |

Корабли 6–11 — старшие версии той же роли, что и 0–5. Цвета в парах похожи, поэтому
различать их должен силуэт.

---

## 0. Искра (Spark)

Файл: `Ship_00_Spark.png`

Лёгкий беспилотный дрон, летает по три. Слабый, быстрый, берёт числом. Должен выглядеть
дешёвым, юрким и симпатичным.

```text
Spark, a tiny unmanned swarm drone. Compact rhombus body, about as wide as it is long, with a short pointed nose and two stubby triangular fins on the sides. One large round glowing core in the center takes up a third of the body. A single small engine at the tail, one tiny gun under the nose. No cockpit. Very simple: no more than six big shapes. Light, nimble and cheap-looking. Main hull color mint turquoise #5AEDD3, highlights #BAF7ED, shaded parts #307578, core and engine glow white-mint.
```

## 1. Стриж (Swift)

Файл: `Ship_01_Swift.png`

Быстрый перехватчик, летает парой, охотится на лёгкие цели. Образ — птица стриж в пике.

```text
Swift, a fast interceptor fighter inspired by a swift bird in a dive. Slim teardrop fuselage with a sharp nose, long thin crescent wings curving strongly backward like a sickle, short forked tail. Small narrow canopy near the nose. Two light guns at the wing roots, two slim engines side by side at the tail. Smooth curved lines, elegant and quick. Main hull color sky blue #8DBCFF, highlights #CFE3FF, shaded parts #45608A, canopy dark navy, engine glow icy white-blue.
```

## 2. Бастион (Bastion)

Файл: `Ship_02_Bastion.png`

Броненосец ближнего боя, держит линию и принимает урон. Медленный и очень прочный.

```text
Bastion, a heavy armored ship built to hold the line. Broad shield-shaped hull, wider than it is long, like a knight's shield seen from above. The front is a thick blunt armored prow made of two large angled plates meeting in the middle. Massive shoulder plates on both sides, short stubby rear. Two short thick close-range cannons between the front plates, two wide engines at the back. Heavy, solid, dependable. Main hull color warm sand gold #FBC168, highlights #FDE5C0, shaded parts #73624B, small amber lights between the plates, amber engine glow.
```

## 3. Копьё (Lance)

Файл: `Ship_03_Lance.png`

Дальний снайпер по одиночной цели: один мощный выстрел, хрупкий корпус, низкая скорость.

```text
Lance, a long-range sniper ship built around a single gun. Extremely long and narrow, about four times longer than wide, like a spear or a needle. One very long thin barrel forms the front half of the ship and ends in a small spearhead-shaped muzzle. Slender hull behind it, two small swept-back fins at the very rear, one small engine. A thin glowing energy line runs along the barrel. Precise, fragile, elegant. Main hull color light lavender #C2A2FF, highlights #E5D8FF, shaded parts #5B558A, energy line and engine glow pale violet-white.
```

## 4. Вектор (Vector)

Файл: `Ship_04_Vector.png`

Универсальный эскорт, летает парой и прикрывает фланги. Сбалансированный, без крайностей.

```text
Vector, a versatile escort ship that covers the flanks. Balanced medium hull shaped like a clean upward chevron arrow, with straight moderately swept wings. At each wingtip sits a long capsule-shaped gun pod pointing forward, giving the ship a three-pronged outline: a central nose and two side pods. Small hexagonal canopy in the middle, two engines at the tail. Reliable, military, well proportioned. Main hull color lime yellow #D8E46B, highlights #EFF4C1, shaded parts #65714C, canopy dark olive, engine glow pale yellow.
```

## 5. Пульсар (Pulsar)

Файл: `Ship_05_Pulsar.png`

Тяжёлый дредноут: редкие, но очень мощные залпы. Первый корабль, который игрок
открывает, поэтому он должен выглядеть как награда.

```text
Pulsar, a heavy dreadnought with one devastating main cannon. Long thick hull shaped like a war hammer: a wide heavy block in the rear half and one massive short-barreled cannon extending forward from it. In the middle of the rear block sits a large round reactor core surrounded by one bold ring, like a pulsing star. Angular swept-back armor plates on the sides, three engines at the back. Powerful, charged, impressive. Main hull color coral pink #FF8EAF, highlights #FFD0DD, shaded parts #754D69, reactor core white with a violet #B98CFF glow, violet engine glow.
```

## 6. Оса (Wasp)

Файл: `Ship_06_Wasp.png`

Старшая версия роя: летает по четыре, каждый дрон ещё слабее, но стреляет чаще. Образ —
механическая оса. От «Искры» отличается талией и четырьмя крыльями.

```text
Wasp, an aggressive unmanned swarm drone inspired by a mechanical wasp. Small segmented body in three parts: a wedge head, a round middle and a pointed teardrop abdomen, with very narrow waists between them. Two pairs of thin blade-like wings, four in total, spread in a clear X shape. One sharp needle gun on the nose like a stinger. Two small glowing eye sensors on the head, one tiny engine at the tail. Two dark bands across the abdomen. No cockpit. Main hull color fresh green #78DCAA, highlights #C6F0DB, shaded parts and bands #3C6E67, eyes and engine glow bright white-green.
```

## 7. Фантом (Phantom)

Файл: `Ship_07_Phantom.png`

Самый быстрый корабль в игре, бьёт больно, но очень хрупкий. Образ — стелс-истребитель.
От «Стрижа» отличается прямыми гранями вместо плавных дуг.

```text
Phantom, a stealth strike interceptor, extremely fast and fragile. Flat faceted flying-wing hull shaped like a sharp boomerang, only straight edges and hard angles, no tail and almost no fuselage. A narrow wedge-shaped gap is cut into the hull on each side of the center, so the ship looks thin and light. Two long slim cannons stick out forward past the front edge, one on each side of the nose. Saw-tooth trailing edge with two flat slit engines. Narrow visor-like canopy. Predatory and sleek. Main hull color steel blue #78A0E6, highlights #C6D7F5, large dark facets #3C5580, thin cold blue-white glow in the engine slits.
```

## 8. Цитадель (Citadel)

Файл: `Ship_08_Citadel.png`

Самый прочный корабль в игре, медленная стена. Образ — летающая крепость.
От «Бастиона» отличается восьмиугольной формой и башнями по углам.

```text
Citadel, a super-heavy flying fortress. Massive octagonal hull, almost as wide as it is long, built from two stacked layers of thick armor: a big outer octagon and a smaller raised octagon keep in the center. Four round gun turrets with short barrels pointing forward sit on the four diagonal corners like castle towers. A thick straight armored wall across the front, four engines in a row at the back. Immovable, monumental, impregnable. Main hull color warm copper orange #F0AA6E, highlights #F9DBC2, shaded parts #6F594E, small warm yellow light in the center keep, orange engine glow.
```

## 9. Разлом (Rift)

Файл: `Ship_09_Rift.png`

Орудие экстремальной дальности: стреляет дальше всех, самый медленный. Образ — рельсотрон.
От «Копья» отличается раздвоенным стволом и массивной кормой.

```text
Rift, an extreme-range railgun platform. Shaped like a giant tuning fork: two long parallel rails extend forward with a clear empty gap between them, taking up two thirds of the ship's length. A bright strip of contained energy glows at the base of the gap. The rear is a heavy compact reactor block with two pairs of flat radiator fins spreading out to the sides. Two small weak engines at the back. More of a cannon than a ship: slow, ominous, high-tech. Main hull color deep violet #A88CF0, highlights #DACFF9, shaded parts #504C84, energy strip bright white-violet.
```

## 10. Эгида (Aegis)

Файл: `Ship_10_Aegis.png`

Прочный эскорт поддержки, летает парой. Образ — щит-защитник. От «Вектора» отличается
округлыми дугами вместо стрелки. Щиты — только образ, такой способности в игре нет.

```text
Aegis, a sturdy support escort and protector. Compact rounded oval central hull with a short blunt nose. On each side a large thick curved armor arc, like a pair of round brackets, is attached to the hull by two short struts, leaving a visible gap between arc and hull. The arcs embrace the ship and form an almost circular outline. One double-barreled turret in the center, two round engines at the back. Calm, protective, solid. Main hull color soft pistachio green #C6E082, highlights #E7F2CB, shaded parts #5D6F56, thin pale glowing line along the inner edge of each arc, soft green-white engine glow.
```

## 11. Левиафан (Leviathan)

Файл: `Ship_11_Leviathan.png`

Флагман и последний открываемый корабль, вершина огневой мощи. Образ — космический кит.
Должен выглядеть самым большим и дорогим в наборе.

```text
Leviathan, a colossal flagship capital ship inspired by a giant whale. Long massive hull with a broad rounded head, widest in the front third and tapering smoothly toward the rear, ending in a wide whale-fluke-shaped tail with six engines along it. Overlapping curved armor plates run down the back like ribs. Two big triple-barreled turrets on the centerline, a short side fin with a gun battery on each flank. A small raised command bridge near the rear. Majestic, ancient, overwhelming, the most detailed ship of the set but still made of large clear shapes. Main hull color deep rose #F07896, highlights #F9C6D3, shaded parts #6F445E, warm gold #FFD27A trim on the plate edges and gold engine glow.
```

---

## Проверка результата

- Нос смотрит строго вверх, вид строго сверху, левая и правая половины симметричны.
- Фон прозрачный, по краям нет цветной каймы, корабль не обрезан рамкой.
- Уменьши каждую картинку до 48×48: корабль узнаётся.
- Залей все 12 чёрным и поставь рядом: силуэты не путаются, особенно в парах
  0–6, 1–7, 2–8, 3–9, 4–10, 5–11.
- Стиль, толщина деталей и освещение одинаковы во всём наборе.

## Дополнительно: вражеские версии

В игре корабли противника красные и развёрнуты носом вниз. Разворот делает игра, рисовать
его не нужно. Если нужны отдельные красные спрайты, отредактируй готовую картинку, а не
генерируй новую, и сохрани её с окончанием `_Enemy`:

```text
Recolor this spaceship only. Keep the shape, details, position and transparent background exactly the same. Change the main hull color to enemy red #FF6E6E, highlights to #FFC2C2, shaded parts to #75404E, all glows and trim to bright warm orange-red.
```
