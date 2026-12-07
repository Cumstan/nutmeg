# Audio slots

Drop files here with exactly these names (any of .wav / .ogg / .mp3). A missing file is silent.

| File | When |
|---|---|
| music_menu | title + lose screen (loop) |
| music_game | waves 1–3 (loop) |
| music_boss | Krakatuk boss (loop) |
| music_win | win screen (loop) |
| sfx_click | UI buttons |
| sfx_crack | nut cracked |
| sfx_partial | coconut / boss partial hit |
| sfx_under | released too early |
| sfx_crush | crushed kernel, tooth lost |
| sfx_timeout | nut rolled away |
| sfx_wave | new wave banner |
| sfx_win | win sting |
| sfx_lose | lose sting |

Import: SFX → Decompress On Load; music → Compressed In Memory, Vorbis quality ~60.
Record every file's source and licence in /CREDITS.md.
