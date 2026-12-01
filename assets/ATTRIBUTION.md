# Asset attribution

Every art and sound file committed under `assets/` is CC0 (decision D-game-5). A font is CC0 or SIL Open Font License 1.1, committed unmodified
with its licence file beside it (D-game-5 as amended by D-game-39, 2026-11-30). Each file is listed here with its source, author, licence and the
date it was fetched. Placeholder art drawn in code (the tiles and the
player in `src/Vocaterra.MonoGame`) is part of the source and is not a file asset.

| File | Source | Author | Licence | Fetched |
| --- | --- | --- | --- | --- |
| `fonts/pixel-operator/PixelOperator.ttf` | Pixel Operator 2018.10.04-1, the `PixelOperator.ttf` of the family's download at https://www.dafont.com/pixel-operator.font (zip: https://dl.dafont.com/dl/?f=pixel_operator) | Jayvee Enaguas (HarvettFox96) | CC0 1.0 Universal, https://creativecommons.org/licenses/zero/1.0/ | 2026-10-21 |
| `fonts/pixel-operator/LICENSE.txt` | the `LICENSE.txt` in the same zip (the CC0 1.0 legal code) | Creative Commons | CC0 1.0 Universal | 2026-10-21 |
| `fonts/lexend/Lexend-Regular.ttf` | Lexend 1.008, the static `fonts/lexend/ttf/Lexend-Regular.ttf` of https://github.com/googlefonts/lexend (commit cd26b9c2, 2022-09-22) | Bonnie Shaver-Troup, Thomas Jockin (The Lexend Project Authors) | SIL Open Font License 1.1, https://openfontlicense.org | 2026-11-30 |
| `fonts/lexend/OFL.txt` | the repository's `OFL.txt` (copyright notice and the licence text) | The Lexend Project Authors | SIL Open Font License 1.1 | 2026-11-30 |
| `fonts/atkinson-hyperlegible/AtkinsonHyperlegible-Regular.ttf` | Atkinson Hyperlegible 1.006, `ofl/atkinsonhyperlegible/AtkinsonHyperlegible-Regular.ttf` of https://github.com/google/fonts (commit 1b22086d, 2021-05-07) | Braille Institute of America (Elliott Scott, Megan Eiswerth, Linus Boman, Theodore Petrosky) | SIL Open Font License 1.1, https://openfontlicense.org | 2026-11-30 |
| `fonts/atkinson-hyperlegible/OFL.txt` | the `OFL.txt` in the same folder of google/fonts | Braille Institute of America, Inc. | SIL Open Font License 1.1 | 2026-11-30 |

## Pixel Operator

- **Licence check (2026-10-21).** The dafont page lists "Public domain / GPL / OFL" as its licence group and quotes the author's note
  "Changed licence to Creative Commons Zero (CC0) 1.0" and "This typeface is made by Jayvee Enaguas (HarvettFox96), licensed under a
  Creative Commons Zero (CC0) 1.0. (c) 2009-2018". The font file's own name table says the same: "Released by Jayvee Enaguas (HarvettFox96)
  ... licensed under a Creative Commons Zero (CC0) 1.0 ... (c) 2009-2018", with licence URL https://creativecommons.org/licenses/zero/1.0/.
  The zip contains `LICENSE.txt`, the CC0 1.0 legal code, which is committed beside the font.
- **Coverage.** Latin-1 and more (241 glyphs per the dafont page). `tests/Vocaterra.MonoGame.Tests/FontTests.cs` parses the TTF's cmap and
  fails if any of `á é í ó ú ü ñ Á É Í Ó Ú Ü Ñ ¿ ¡` has no glyph.
- **Use.** Loaded at run time by FontStashSharp (no content pipeline). A 16 px bitmap-style face: draw it at 16 px or a multiple of 16. Since
  2026-11-30 (D-game-39) it is one of the three faces of the Interface tab's Font row, no longer the default.
- Only the regular weight is committed; the zip also holds bold, small-caps, mono, 8 px and "HB" variants (not needed yet).

## Lexend and Atkinson Hyperlegible (D-game-39)

- **Licence check (2026-11-30).** Both files' name tables say "This Font Software is licensed under the SIL Open Font License, Version 1.1",
  with the licence URL https://scripts.sil.org/OFL; each `OFL.txt` is the upstream copy (Lexend's names the Reserved Font Name "RevReading
  Lexend", which binds only a modified version: the file is committed unmodified). The OFL allows bundling the fonts with software, sold or not,
  as long as the font is not sold alone and the licence travels with it.
- **Coverage.** Latin-1 and Latin Extended-A, so every Spanish letter and the locale's glyphs (`content/locale/locales.json`); `FontTests` checks
  each committed face against every shipped string.
- **Use.** Lexend is the interface's default face; Atkinson Hyperlegible (made by the Braille Institute so that easily confused letters stay
  apart) is the other smooth choice. Both are drawn at the canvas sizes of the pixel font (16 px and its multiples, the height from ascent to
  descent), rasterised at the window's density (`FontProvider`). Only the regular weights are committed.

## Sounds (S24)

The sound files are under `audio/` and are listed, with source, pack, author, licence and edit, in [audio/SOURCES.md](audio/SOURCES.md) (Kenney's Impact Sounds, RPG Audio
and Interface Sounds, all CC0). A test (`AudioProvenanceTests`) fails on a file that is not listed there and on a total over the budget. The cues made in code
(`SoundSynth`) are not files.
