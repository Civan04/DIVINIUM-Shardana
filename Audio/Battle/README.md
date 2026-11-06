# Contro la corrente - Combattimenti comuni

6 novembre 2026. **Approvata all'ascolto dall'autore, integrata e verificata
in Unity.** Sostituisce solo la vecchia bozza pianistica non approvata, dopo
verifica del suo hash. Non sostituisce il tema rituale gia approvato dell'Ordalia.

Melodia al flauto e alle viole, basso pizzicato mobile, risposte d'arpa,
violoncelli e tamburi a cornice. Niente pianoforte, organo o voce. Ritmo piu
presente e accenti variati, senza aumentare soltanto il volume dell'Ordalia.
Il colore Re dorico cerca slancio e tensione, non una fanfara di vittoria.
Le pelli e i pizzicati sono timbri della banca comune, non registrazioni
autentiche di strumenti o di un brano tradizionale sardo.

## Struttura

- 4/4 a 128,571 BPM; quattro battute introduttive e 32 cicliche.
- Intro 7,467 s; apertura con primo ciclo 67,2 s; loop 59,733 s.
- Ascolto 74,667 s, con breve ritorno del tema e fade negli ultimi quattro secondi.
- Tema di otto battute, risposta agli archi, ripresa variata e rientro sospeso.
- Basso su fondamentali/quinte, alternando pulsazione regolare e accenti spostati;
  tamburi distribuiti lungo le frasi, non brevissime raffiche sulla stessa nota.
- Almeno due righe fra rilascio e nuovo attacco su ogni canale, anche al ritorno
  del ciclo: 14 tick disponibili contro i nove della coda. Nessun fade nel loop.

## File e fonti

- `Battle.fur`: unico master corrente editabile in Furnace, formato 127,
  YMZ280B PCM16, otto canali e la banca esistente di otto strumenti/nove campioni.
  L'organo e incluso nella banca condivisa ma non viene suonato.
- `Battle_Track.json`: tempo, griglia, banca, accordatura relativa e hash del master.
- `Battle_Reference.wav`: unico ascolto approvato, rinominato senza alterare
  i campioni del precedente `Battle_Audition.wav`, ora rimosso; non un asset runtime.
- `Battle_Verification.json`: misure native, hash e stato corrente.
- `Approval.json`: data, ambito e hash esatti approvati dall'autore.

Fonti e licenze in `../Studies/Samples`: VCSL/VSCO-2-CE, CC0, Versilian Studios /
Sam Gossner e Simon Dalzell per VSCO. Stessa accordatura relativa approvata nei
soli header dei campioni incorporati; nessun nuovo download o WAV sorgente
modificato/duplicato. Composizione assistita da Codex sotto la direzione dell'autore.

## Verifiche e conservazione

Rilettura/render con Furnace 0.6.8.3 (232), profilo isolato. PCM16 stereo
44100 Hz; zero saturazioni, giunzione numerica del loop 0/0 e apertura/loop
coerenti con il render continuo. -24,6 LUFS, true peak -11,2 dBFS; escursione RMS
fra le otto frasi 5,74 dB, sotto il limite tecnico di 8 dB. Nessun limiter,
normalizzazione o riverbero esterno. Le misure non sostituiscono l'ascolto.

44 test audio: forma/modo, motivo e ripresa, strumenti, movimento del basso,
percussioni piu attive, code prima dei riattacchi, durata dei campioni,
formato/hash dell'ascolto e degli export runtime, protezione dei master manuali
e conservazione esatta dei tre brani approvati. Approvazione artistica dell'autore
e verifiche Unity sono registrate separatamente dalle misure native.

Riusati `build_arena_music.py Battle` e il renderer con `--stem Battle` e
`--spec Audio/Battle/Battle_Track.json`. Tutti i WAV nativi e i derivati Intro/Loop
eliminati con `TemporaryDirectory`; resta un solo riferimento approvato. Audit
senza audio in `~/.cache/divinium-verification/common-battle-audit-eyqlp6l4/`.

## Integrazione verificata

Intro/Loop PCM stereo in `Assets/Audio/Music/Battle`, riferimento generico di
`CombatMusicPlayer` nel prefab esistente. Scheduling DSP fra le due sorgenti,
clock congelato insieme su mute focus; nessun reset all'ingresso dopo un preavvio.
Stop di entrambe le sorgenti su esito/Fuga/disable; override e Silent preservati.
L'Ordalia usa un brano distinto, non questo tema.

1322 test Edit Mode; Play Mode con intera apertura reale e ritorno al loop,
annullamento preavvio, focus, duck/ripresa, fallback/silenzio, retry e disable;
smoke dei combattimenti e percorso naturale C1 fino alle Vene con save/load.
Parametri Music/Master verificati, ma l'output PCM finale non e osservabile nel
runner batch: ascolto fisico del mix Unity ancora da fare. Nessun nuovo integrale
C1 o build esterna. Manifest e hash in `../MusicIntegration.json`; nessun cambio
a regole, tutorial, cura completa post-Ordalia o dati dei salvataggi.
