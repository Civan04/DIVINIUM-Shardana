# Chapter I Finale

Author decision, 2026-12-05: all four candidates are rejected. They share the
same melodic sequence with tempo, register and orchestration variations.
The Veins cue has different melodic phrases, but the same sample bank,
6/8 grid and overlapping harmonic vocabulary. Runtime references are removed;
these native sources are retained for history only. New themes must be
discussed with the author first. See `Approval.json`.

Four original editable Furnace cues, rendered through the existing YMZ280B PCM
workflow. They reuse the licensed CC0 VCSL/VSCO samples and relative tuning in
`Audio/Studies/Samples/Sources.json`. No new sample library, piano, vocals or
authenticated Sardinian recording is introduced.

- Shore, "Oltre le mura": broad strings, distant organ and restrained harp.
- MariErmi, "Le reti senza mani": recorder, cello, isolated harp and sparse pizzicato.
- Shelter, "Un tetto fra le rovine": close cello and harp, without ceremonial organ.
- Credits, "Il primo passo": a quieter, forward-looking reprise of the shared gesture.

Each folder contains the native `.fur`, source/timing manifest and native render
verification. The original runtime used the four `_Loop.wav` files in
`Assets/Audio/Music/ChapterOneFinale`; those are now unassigned and excluded
from the final scenes' dependencies. Preview and unused intro WAVs are removed
by the publishing tool; native masters and provenance are retained.

The original integration was for author audition, never artistic approval.
Technical loop, peak and clipping checks do not replace listening or author
direction. The descriptions below document the rejected proposals.

Authoring: `Tools/Audio/build_chapter_one_finale.py` refuses to overwrite a native
master. Rendering: `Tools/Audio/render_chapter_one_finale.py`, with explicit
Furnace and durable evidence paths.
