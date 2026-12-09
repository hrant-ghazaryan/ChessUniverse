# Տիգրան պապ — ձեռքերը խաչած (Grandpa Tigran, arms crossed)

The guide character of the app, waist-up, arms crossed. Approved in the Chess Universe design canvas.

**This is the one and only picture of Grandpa Tigran.** Use it everywhere he appears in the app
(Study tab, lesson pages, hints, praise, greetings, waiting for a move, and any future screen) for every state;
there are no other poses for now. Only his speech-bubble text changes from place to place.

| File | What it is |
| --- | --- |
| `tigran_crossed_arms.svg` | Vector source, transparent background, viewBox `34 74 132 226` (about 0.58 : 1, width : height). |
| `tigran_crossed_arms.png` | 528 × 904 PNG, transparent background. |
| `tigran_crossed_arms_2x.png` | 1056 × 1808 PNG, transparent background. |

Notes for adding it to the MAUI app (`ChessUniverse.Mobile`):

- MAUI image names must be lowercase letters, digits and underscores, so these names can be used as they are
  (e.g. copy into `ChessUniverse.Mobile/Resources/Images/` and use `Source="tigran_crossed_arms.png"`).
- The jacket uses an SVG `<pattern>` fill (tweed texture). If the SVG-to-PNG conversion at build time
  draws the jacket flat or blank, use the PNG files instead of the SVG.
- The figure is cut at the waist (bottom edge), so place it standing on the bottom of its container.
