# 세븐벨즈 장비·장신구·펫 배경 제작

기본 내장 이미지 생성 도구를 사용했다. 세 장 모두 아래 공통 지시문과 각 시안별 지시문을 이어서 적용했다. 입력한 참고 화면은 장비 소환, 장신구 소환, 펫 소환, [광장](../../audit/plaza.png) 순이다. [비교 페이지](../index.html)에서 같은 구성의 소환창을 확인할 수 있다. 각 배경의 위부터 장비, 장신구, 펫 순이다. 버튼과 아이콘, 글자는 Unity에서 별도로 표시했다.

## 공통

```text
Create a background asset sheet for this exact original game SevenBells. Use these local images as style and continuity references only: references 1,2,3 are in-game lighting, linework, proportions and material finish, blue slate stones, walnut beams, teal sail pennant, honey lanterns. Reference 4 is this same village in daylight, flowers, bridges, blue river, slate blue and orange tile. Paint with the same restrained, softly shaded, clean 2D stylized fantasy game art, warm bounce light, big simple forms, painted edges, softly defocused middle distance.
FORMAT STRICT: one vertical 2:3 sprite sheet, exactly THREE WIDE 2:1 landscape images stacked vertically as three equal horizontal strips. Each strip extends full width to both edges. Hard cut EXACTLY at 1/3 and 2/3 of height. No space between strips, absolutely no margin, no panels, no frames, no UI, no HUD, no labels, no letters or text. We will slice along the two horizontal boundaries. Each of the three strips is a separate complete background scene. NO PEOPLE, NO ANIMALS, NO CREATURES, NO BLACKSMITH, no actual featured items or products, never paint a hero prop, no books, no sparkles, no stars. The UI and interactive item sprite will be added later in Unity. Leave a quiet area to make the item legible. Looks seamlessly part of these exact reference scenes at the same scale, no photorealism, no rendered 3D, no fine texture clutter.
```

## [공방 진열대](Scene1.png)

```text
Each strip shows the SAME guild workshop storefront in the interior of the reference images, camera slightly down and straight on. A waist-level timber display counter, with a SINGLE SMALL LOW ROUND EMPTY display plinth at EXACT horizontal center of each strip, oval top surface at y=73% of the strip and its base visible, width about 34% of image. The plinth should be seen FROM THE FRONT with just a little of the upper ellipse visible. Same composition in all 3. Soft amber light falls on the plinth. Above it, a quiet softly shaded deep muted blue slate arch free of objects and highlights to let us superimpose our own item over it. Suggest depth. Architecture and accent props ONLY AT FAR EDGES.
TOP strip: guild armory, flanking dark walnut beams, lantern left, hints of a softly glowing hearth and the same little teal ship pennant right, low round plinth of richly carved walnut bound with forged steel and brass rivets. No tools on plinth.
MIDDLE strip: jeweler's back counter, little spice drawers left, jar of tiny raw stones and a brass articulated task lamp right, low plum-velvet round cushion with a narrow gilded braid, flat on top, empty.
BOTTOM strip: pet nursery alcove with hay at the edges, warm lantern, wooden beams and teal pennant, a round wicker pedestal topped with teal cloth with narrow gold piping, flat on top, no nest or egg. Keep the CENTER of all three wide images clear and softly backlit.
```

## [강변 광장](Scene2.png)

```text
Connect these settings to image 4. Show THREE matching lovely illustrated midday views from the near bank looking across the same bright little turquoise river toward the same guild village, red tiled rooftops, white stucco, bell tower, timber and lush deciduous trees. Hand painted story art. Use a calmer, slightly softened version of the village vista for background. Broad sunlit atmospheric value groups. Each landscape strip is a close view from a different corner of the same foreground stone terrace, identical low horizon, gorgeous daylight, beautiful touches of petals. Move the little architectural details AWAY from the middle of the image. Keep a smooth muted field of water and sky in the middle for overlay. Empty foreground in ALL strips is a natural honey tan limestone ledge about the bottom 22 percent, grasses and little daisies at outer corners only. NO platform or podium. No vertical framing in center.
Top strip, just the corner of the guild stone parapet, teal sail banner far left in the near foreground and a tall tree far right, soft water reflections. Middle strip, in the little garden overlooking this same river, flecks of pink cherry blossom clusters frame left and right edges, a stone bridge at the side. Bottom strip, on the grassy bank itself, low stone ledge, near corners with soft leaf greens, daisies and yellow wildflowers, looking toward the red-roofed houses on the opposite bank. Same camera height and linework. All three cuts need a natural clear central area.
```

## [준비대](Scene3.png)

```text
Paint three still life backgrounds with the SAME orthographic overhead close-up art direction in the workshop from the first 3 references. Each scene fills its strip, an overhead view looking straight down at a craftsman's clutter-free workbench in warm angled daylight, large solid shapes, lusciously finished with a few painted material highlights like the reference. Main feature: the LEFT half of EACH workbench contains a single EMPTY rectangular dark petrol teal hide work mat with rounded corners, thin ochre double seam and four small flat brass studs. The mat is viewed perfectly straight down and lies on the table at a slight playful tilt. Center of mat is at x=30% y=50% of its strip. Its width is 40% of the whole view. Mat stays entirely inside the strip. Absolutely empty, nothing on the mat. The right half is quiet horizontal walnut planks, leaving space for UI.
TOP strip: gear bench, one tidy roll of brown leather straps at the outermost top left, spool of red cloth and little round brass rivets near the corners.
MIDDLE strip: jewelry bench, same large empty mat in muted peacock blue with brass seam. A few tiny pieces of raw turquoise and small delicate pair of brass pliers at outer bottom left edge.
BOTTOM strip: companion keeper's bench, same mat but green and quilted, daisy heads in the corners and a tiny brass bell on a red cord at the outer left. No windows, no furniture outside the desk, no books, no case lids, no graphics on mat. No big items, no items whatsoever in the central 80% of each mat. No weapons, jewelry or animals. All three are calm functional background plates for play, no UI.
```
