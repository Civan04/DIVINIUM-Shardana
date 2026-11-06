# Il tributo e la pietra - Tema dell'Ordalia

6 novembre 2026. **Approvata all'ascolto dall'autore per il rito dell'Ordalia,
integrata e verificata in Unity.** Master e audio approvati conservati senza alterazioni.
Accompagna il confronto scriptato con il Guerriero, non certifica
una vittoria e non sostituisce i tempi di lettura o gli eventi del Patto.

Archi in primo piano, basso che alterna arco e pizzicato, percussioni a cornice,
organo discreto e arpa rara. Niente pianoforte o voce. Il motivo dell'Arena viene
trasformato in Mi minore e citato nella sezione centrale all'organo: tensione
all'interno della stessa cerimonia, non rivelazione della presenza anonima.

## Struttura

- 4/4 a 112,5 BPM, quattro battute introduttive e 32 cicliche.
- Introduzione 8,533 s; apertura con primo tema 76,8 s; ciclo 68,267 s.
- Ascolto 85,333 s, con breve ritorno del tema e fade negli ultimi quattro secondi.
- Tema agli archi, ponte all'organo, ripresa e rientro sospeso, otto battute ciascuno.
- Due righe di spazio fra rilascio e nuova nota della melodia a questo tempo,
  per lasciare finire l'inviluppo. Macro senza loop della coda; nessun fade
  globale del ciclo. Basso ad arco e pizzicato non raddoppiano lo stesso attacco.

## File e fonti

- `Ordeal.fur`: unico master corrente editabile in Furnace, formato 127,
  YMZ280B PCM16, otto canali, otto strumenti e nove campioni inclusi.
  Sostituisce solo il vecchio candidato non approvato, verificato tramite hash.
- `Ordeal_Track.json`: tempo, griglia, banca, accordatura relativa e hash del master.
- `Ordeal_Reference.wav`: unico riferimento approvato, rinominato dal precedente
  ascolto senza copiarlo o alterarne i campioni; non un asset runtime.
- `Ordeal_Verification.json`: misure native e hash degli export.
- `Approval.json`: data, ambito e hash esatti del master e del riferimento.

Stessa banca degli studi gia approvati, con le correzioni relative di flauto,
archi, pizzicato e arpa nei soli header dei campioni incorporati. Organo e pelli
non riaccordati. Fonti/PCM e licenze in `../Studies/Samples`: VCSL e VSCO-2-CE,
CC0, Versilian Studios / Sam Gossner e Simon Dalzell per VSCO. Nessun nuovo WAV
sorgente scaricato, modificato o duplicato, nessuna registrazione sarda autentica
dichiarata. Composizione assistita da Codex sotto la direzione dell'autore.

## Verifiche e conservazione

Rilettura e render reali con Furnace 0.6.8.3 (232), profilo isolato. PCM16 stereo
44100 Hz, zero campioni saturati, giunzione numerica 0/0 e apertura/loop coerenti
con il render continuo. -27,5 LUFS, true peak -13,2 dBFS; escursione RMS fra le
otto frasi 1,38 dB, entro il gate di 8 dB. Nessun limiter, normalizzazione o
riverbero esterno. Non e una certificazione percettiva su ogni impianto.

44 test nella suite audio corrente: regressioni, forme/modi, trasformazione e citazione del motivo,
spazi delle code, durate compatibili con i campioni, formato/hash dell'ascolto,
master manuali protetti e tema approvato dell'Arena immutato. Sono controlli
tecnici distinti dall'approvazione successiva dell'autore, non prove Unity.

Generatori e renderer esistenti riusati. `build_arena_music.py Ordeal` produce
master/specifica; il render riceve `--stem Ordeal --spec Audio/Ordeal/Ordeal_Track.json`.
I WAV nativi e i derivati Intro/Loop sono generati in `TemporaryDirectory` e gia
eliminati. Resta una sola copia audio approvata; audit senza audio in
`~/.cache/divinium-verification/ordeal-theme-audit-t0mw5ep_/`.

## Passaggio successivo

Intro/Loop PCM in `Assets/Audio/Music/Ordeal`, override del solo incontro esistente,
gruppo Music. Il preavvio sul Guerriero prosegue senza restart all'ingresso in
battaglia. Il Patto con sfondo silenzia entrambe le sorgenti; il ciclo continua
internamente e torna udibile senza ripartire dopo il dialogo. Stop all'esito
scriptato, senza replay della cerimonia; corte/fuga non ricevono una fanfara nuova.

1322 test Edit Mode e prove Play Mode dedicate/passaggio naturale da Nuova partita,
Patto, fallimento controllato del commit e retry, cura completa e save/load nelle
Vene. Mixer e clock verificati; PCM finale non osservabile nel runner batch,
ascolto fisico del mix Unity ancora da fare. Non una build esterna o nuovo
integrale C1. Hash e politiche in `../MusicIntegration.json`; regole, tutorial,
statistiche, cura completa e dati dei salvataggi preservati.
