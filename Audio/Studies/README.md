# Studi di direzione musicale

5 novembre 2026. **Human e Demonic approvati all'ascolto dall'autore nella
versione con accordatura relativa corretta.** Atlantis conserva il riferimento
precedente: atmosfera giudicata positivamente e difetto non piu avvertito.
Sono studi di direzione, non le colonne sonore definitive delle scene;
nessuno e importato in Unity. Nessuna equivalenza fra natura e valore morale.

| Studio | Proposta | Strumenti in uso | Ritmo | Riferimento |
|---|---|---|---|---|
| Atlantis / Ordine di luce | Ordine sacrale, bellezza pubblica e regolarita | Organo quieto, viole, violoncelli, arpa rada | 4/4, 90 BPM | 26,67 s |
| Human / Passi sulla terra | Movimento quotidiano e calore della comunita | Flauto dolce, arpa, basso pizzicato, due tamburi a cornice | 6/8, semiminima puntata 75 BPM | 32 s |
| Demonic / Sotto la stessa volta | Grandezza affine al divino, ma meno stabile e piu materiale | Viole in primo piano, violoncelli, organo discreto, pizzicato, pelli e arpa | 7/8, accenti 3+2+2 | 32,67 s |

Nessun pianoforte, voce, campanaccio, drone sintetico o distorsione aggiunta.
Il 7/8 e una possibilita per questo studio, non una regola da imporre a tutte
le citta demoniache. I futuri temi delle comunita possono essere accoglienti;
dominatori, esperimenti e combattimenti hanno funzioni narrative distinte.

## Sorgenti e consegna

- `<studio>/<studio>.fur`: master editabile Furnace, formato 127, YMZ280B PCM16.
  I nove campioni sono inclusi. Otto canali nominati per funzione; evidenziazione
  delle battute coerente con il metro. Un pattern introduttivo e otto di tema,
  piu il subsong di ciclo. Non rigenerare sopra modifiche manuali.
- `<studio>/<studio>_Study.json`: tempo, metro, palette e hash del master e delle
  fonti. Il renderer rifiuta specifiche non corrispondenti al master.
- `<studio>/<studio>_Verification.json`: misure e hash degli export effettivi;
  `Comparison_Verification.json`: confronto dei livelli, non giudizio artistico.
- `<studio>/<studio>_Reference.wav`: unica copia audio conservata per studio,
  identica al file ascoltato. Intro/loop e render nativi si rigenerano dal master;
  non si conservano copie temporanee dopo approvazione e verifica.
- `Approval.json`: ambito, data, accordatura e hash esatti dei master/riferimenti.
  Una modifica successiva non eredita automaticamente questa approvazione.
- `Samples/Sources.json`: otto nuovi PCM e un riferimento all'arpa gia approvata,
  senza duplicarne il WAV. Commit, URL, autori, trasformazioni e hash per fonte;
  licenze complete accanto ai campioni.

Campioni da [VCSL](https://github.com/sgossner/VCSL) e
[VSCO-2-CE](https://github.com/sgossner/VSCO-2-CE), CC0, Versilian Studios / Sam
Gossner e Simon Dalzell per VSCO. Sono registrazioni di strumenti generici,
non esecuzioni sarde autenticate, canti tradizionali o brani preesistenti.
Composizioni assistite da Codex sotto la direzione dell'autore.

## Verifiche e riproduzione

Rendering e rilettura effettuati con la vera CLI Furnace 0.6.8.3, in profili
isolati. Nessun sintetizzatore esterno. Loop PCM16 stereo 44100 Hz senza
normalizzazione, compressore o fade applicato al WAV; breve rilascio scritto
nella partitura prima del salto. Solo l'anteprima sfuma negli ultimi 4 s.
I livelli del tema umano sono stati ridotti nella partitura per evitare un
confronto falsato dal volume, non tramite mastering dell'export.

34 test audio: formato, fonti, radici intonate senza errore di ottava,
note/rilasci, metri e palette distinti, protezione dei master, accordatura e
integrita dei riferimenti approvati. Il generatore
comune corregge soltanto tre byte di loop delle macro rispetto al vecchio
prologo; il suo master e i WAV approvati non sono stati sostituiti.
Rilettura e nuovo render dei tre master canonici riproducono i riferimenti
byte per byte. Le misure restano distinte dall'approvazione autoriale;
nessuna nuova integrazione o prova Unity viene dichiarata.

## Correzione della coda ripetuta

Segnalazione dell'autore: brevi suoni ripetuti, presenti nei tre estratti,
simili a un file corrotto. Individuata una causa tecnica comune: loop e
rilascio della macro volume puntavano alla stessa posizione. In Furnace
questo fa ripartire la coda dopo che raggiunge lo zero; non e un colpo scritto
nella partitura. Verificato sul
[codice della versione 0.6.8.3](https://github.com/tildearrow/furnace/blob/v0.6.8.3/src/engine/macroInt.cpp).

Disabilitato il loop della macro, mantenendo attacco, sustain e una sola
coda. In quel primo passaggio i tre master cambiarono **solo otto byte ciascuno**, uno per strumento;
note, ritmi, campioni e livelli restano identici. `Release_Verification.json`
registra la prova nativa con una sola nota di organo, senza percussioni:
rilascio a 0,667 s; tra 1 e 3 s il vecchio render aveva picco 2640 PCM,
il nuovo e a zero. Nuova regressione su tutti gli undici strumenti dei due
generatori. Non un'affermazione di ascolto diretto da parte di Codex.

Il residuo non era percepito nei gruppi isolati, ma nel mix. Il confronto PCM
ha escluso modifiche dell'export nei tratti segnalati. Una prova di accordatura
relativa ha poi eliminato il problema all'ascolto dell'autore, che l'ha approvata.
Non dichiarare per questo una diagnosi fisica definitiva dei battimenti.

Le correzioni approvate, espresse in cent, sono flauto -5, violoncello -16,
viole +2, basso pizzicato -9 e arpa +4. Valgono nei soli Human/Demonic:
organo, percussioni e Atlantis invariati. Cambia il center rate dei campioni
incorporati, non i WAV sorgenti, le note, i ritmi o i volumi. Parametri in
`build_sound_studies.py` e nelle specifiche JSON, non uno script temporaneo.

Riferimenti attuali: zero saturazioni, giunzioni numeriche 0/0 e livelli
-26,5/-26,2/-26,4 LUFS. Le musiche gia nel gioco restano invariate; gli export
precedenti richiederanno una revisione controllata nel proprio pacchetto.

```bash
python3 -B -m unittest discover -s Tools/Audio -p 'test_*.py' -v
python3 -B Tools/Audio/render_prologue.py Audio/Studies/Atlantis/Atlantis.fur \
  --spec Audio/Studies/Atlantis/Atlantis_Study.json --stem Atlantis \
  --furnace /mnt/01DA36695086D2D0/Download/furnace/furnace \
  --cache /home/ivan-pc/.cache/divinium-verification/study-atlantis-new \
  --export-dir /home/ivan-pc/.cache/divinium-verification/study-atlantis-new-exports
```

`prepare_sound_study_samples.py` e `build_sound_studies.py` producono soltanto
cartelle nuove e rifiutano sovrascritture. Le estensioni del writer/renderer
esistenti conservano i brani precedenti salvo la correzione del loop gia descritta.
Stato operativo e prossimo passo nell'unica `Docs/Production/Nota_Operativa.md`:
sviluppare le musiche C1 secondo la direzione scelta e verificarle nelle scene.

## Pulizia dopo approvazione

Su richiesta dell'autore eliminate fisicamente le anteprime superate, gli
isolamenti e i render duplicati di questi studi e delle prove musicali precedenti:
151 file audio, 534 file temporanei complessivi, circa 2,27 GB. Nessuna copia
nel cestino o nuova cartella di backup audio. Restano sorgenti musicali,
campioni/licenze, riferimenti scelti, asset runtime e piccoli rapporti di verifica.

I vecchi percorsi cache citati nella cronologia non sono piu disponibili.
Audit leggero in `~/.cache/divinium-verification/study-approval-audit-d7rah6q3/`.
Per i prossimi brani: verificare e promuovere i file approvati, quindi cancellare
gli export temporanei; i render di verifica usano cartelle temporanee ripulite.
