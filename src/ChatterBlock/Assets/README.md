# Cat animations

Copyright (c) 2026 Adamslab (project owner). Both animations are MIT licensed;
keep the root ASSET-NOTICES.md and LICENSE.txt when redistributing them.

The owner supplied both files on 2026-11-15 and confirmed the MIT grant that day.
The original GIFs are embedded unchanged:

- `SleepingCat.gif` came from "Breathing Pixel Cat Animation.gif". It has eight
  frames at 250 ms each and plays when Block Chatter is off.
- `ActiveCat.gif` came from "Pixel Cat Chases a Fly.gif". Its 32 frames use their
  original delays and play when Block Chatter is on.

`SleepingCat` removes the blue background during rendering and caches small,
transparent frames. The sleeping cat is scaled to match the visible cat in the
active animation. No external image file or network access is needed at runtime.
