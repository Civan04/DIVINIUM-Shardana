# Chapter I Finale

Four original editable Furnace cues, rendered through the existing YMZ280B PCM
workflow. They reuse the licensed CC0 VCSL/VSCO samples and relative tuning in
`Audio/Studies/Samples/Sources.json`. No new sample library, piano, vocals or
authenticated Sardinian recording is introduced.

- Shore, "Oltre le mura": broad strings, distant organ and restrained harp.
- MariErmi, "Le reti senza mani": recorder, cello, isolated harp and sparse pizzicato.
- Shelter, "Un tetto fra le rovine": close cello and harp, without ceremonial organ.
- Credits, "Il primo passo": a quieter, forward-looking reprise of the shared gesture.

Each folder contains the native `.fur`, source/timing manifest and native render
verification. Runtime uses only the four `_Loop.wav` files in
`Assets/Audio/Music/ChapterOneFinale`. Preview and unused intro WAVs are removed
by the publishing tool; native masters and provenance are retained.

These cues are integrated for the author's next playtest, not declared
artistically approved. Technical loop, peak and clipping checks do not replace
listening to the mix in the game.

Authoring: `Tools/Audio/build_chapter_one_finale.py` refuses to overwrite a native
master. Rendering: `Tools/Audio/render_chapter_one_finale.py`, with explicit
Furnace and durable evidence paths.
