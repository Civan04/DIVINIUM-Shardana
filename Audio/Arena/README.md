# La Concordia veglia - Tema completo dell'Arena

Creato il 5 novembre 2026, **approvato all'ascolto dall'autore il 6 novembre**.
Integrato e verificato in Unity il 6 novembre. Sviluppa il motivo angelico di `../Studies/Atlantis`;
l'approvazione riguarda il brano completo, non soltanto lo studio precedente.

Organo quieto, archi sostenuti e arpa rada. Nessun pianoforte, voce, percussione
aggiunta o registrazione dichiarata autentica della tradizione sarda. Una
solennita pubblica inizialmente rassicurante, non un tema di orrore o del Patto.
Le pause lasciano spazio a testo, folla e ambiente; questi SFX non sono prodotti qui.

## Struttura

- 4/4, 90 BPM, colore Do lidio: quattro battute introduttive, poi 32 ripetibili.
- Tema A, sviluppo agli archi, ritorno variato dell'organo e cadenza di rientro;
  otto battute per sezione. Non un semplice allungamento dello studio breve.
- Apertura completa 96 s; ciclo senza introduzione 85,333 s; ascolto di 106,667 s
  con un breve ritorno del tema e fade finale soltanto nell'ascolto.
- Macro di rilascio senza loop, accordatura relativa gia approvata, gate verificati
  entro la durata dei campioni sostenuti. Nessun fade globale per nascondere il salto
  del ciclo: la cadenza termina naturalmente prima del ritorno.

## File e verifiche

- `Arena.fur`: unico master editabile corrente, Furnace formato 127, YMZ280B PCM16.
  Sostituisce soltanto il vecchio candidato non approvato. Otto canali nominati,
  otto strumenti/nove campioni inclusi; sono suonati organo, viole, violoncelli e arpa.
- `Arena_Track.json`: metro, banca, accordatura, provenienza e hash del master.
  Usa `../Studies/Samples/Sources.json` e le licenze VCSL/VSCO-2-CE gia conservate;
  nessun nuovo campione scaricato o WAV sorgente duplicato/modificato.
- `Arena_Reference.wav`: unica copia approvata per l'ascolto, rinominata senza
  cambiare dati audio dal precedente `Arena_Audition.wav`, ora rimosso.
  Non e il file di loop runtime e non e assegnato a scene o prefab.
- `Arena_Verification.json`: misure, hash, confronto fra sezioni e stato esplicito.
- `Approval.json`: data, ambito e hash esatti del master e del riferimento scelti.

Render/rilettura con la vera CLI Furnace 0.6.8.3, profilo isolato. PCM16 stereo
44100 Hz; zero saturazioni, giunzione numerica del loop 0/0, apertura/loop coerenti
con il render continuo. -28,0 LUFS, true peak -16,3 dBFS; escursione RMS fra le
otto frasi del tema 4,76 dB. Nessuna normalizzazione, limiter o riverbero esterno.
Queste misure non certificano assenza percettiva di difetti su ogni impianto.

44 test audio nella suite corrente: regressioni precedenti, forme/modi/note, sviluppo del motivo,
gate entro i campioni, stato/hash del master e ascolto, protezione dei master
manuali dalla sovrascrittura anche con `--replace-generated`. Non una prova Unity.

`Tools/Audio/build_arena_music.py` riusa writer e banca esistenti; il renderer
riceve `--spec Audio/Arena/Arena_Track.json --stem Arena`. I render intermedi
usano `TemporaryDirectory` e vengono cancellati; restano qui soltanto master,
specifica, misure e l'ascolto corrente. Audit senza audio in
`~/.cache/divinium-verification/arena-theme-audit-qrbxvdmw/`.

## Altri incontri

`../Ordeal/Ordeal.fur` contiene il tema completo approvato per lo scontro
scriptato; dettagli e hash nel suo README e `Approval.json`. `../Battle/Battle.fur`
contiene il tema comune approvato e integrato, con introduzione e loop separati.
Gli ascolti temporanei superati sono eliminati; nessun cambio automatico al gioco.

## Integrazione verificata

`SceneMusicController`/`NarrativeMusicPlayer` riproducono Intro/Loop PCM stereo
di `Assets/Audio/Music/Arena`, nel gruppo Music esistente. Inizio al reveal della
scena, fade all'avvicinamento del Guerriero. Se il preavvio e annullato torna
l'ambiente senza ripetere l'introduzione; dopo il vero combattimento non riparte
la cerimonia. L'Ordalia usa l'override separato e i comuni il riferimento generico.

Manifest dei sei export, hash, politiche e prove in `../MusicIntegration.json`.
1322 test Unity Edit Mode; Play Mode musicale dedicato, smoke dei combattimenti
e percorso reale da Nuova partita a Ordalia/Patto/fuga, cura completa e load
nelle Vene. Nessun nuovo collaudo integrale C1 o build esterna. Il runner batch
non espone PCM all'AudioListener: parametri/routing verificati, ascolto fisico
del mix Unity ancora da effettuare. Busti definitivi, folla e impatti restano
asset distinti. Layout, geometrie, collisioni e altri record di scena preservati.
