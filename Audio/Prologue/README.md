# Memorie nella pietra

**Revisione del 6 novembre 2026 approvata all'ascolto dall'autore e integrata
nel prologo Unity.** Stessa melodia, arpa e archi radi al posto
dell'accompagnamento pianistico e della marimba. Master esattamente uguale
alla proposta ascoltata; un solo riferimento di 96 s, nessuna cartella
Proposal o variante duplicata. `Approval.json` registra approvazione e hash.
La revisione sostituisce l'edizione del 21 ottobre, non la melodia del piano.

## Direzione

Colonna sonora mitologica mediterranea, melodica e solenne, con radici sarde. Da NieR si prende il riferimento all'emozione e alla centralita del tema, non una melodia, registrazione o trascrizione. Per le dodici tavole rimane un solo brano continuo, indipendente dal ritmo di lettura. Nessuna voce recitata o cantata in questo pilota.

Tema originale in Re minore modale, **6/8**, pulsazione di semiminima puntata 50 BPM (semiminima 75). Quattro battute introduttive, trentadue di tema. Il pianoforte principale mantiene note, tempi, volumi, panning e i tre campioni approvati: hash degli eventi e dei WAV fissati nei test. Il piano porta soltanto la melodia; arpa leggera, violoncello e viole entrano a respiri distanziati. Niente marimba, organo, percussioni, voce o drone continuo. Tutti gli inviluppi rilasciano una sola volta senza riavviare la coda, anche al ritorno del ciclo.

La componente sarda rimane da approfondire: questi sono campioni acustici generici, non strumenti sardi dichiarati autentici. Non presenti launeddas o canto a tenore. Approvazione artistica dell'autore distinta dalle misure tecniche e dalla verifica d'integrazione.

## File E Fonti

- `Prologue.fur`: master modificabile in Furnace, sei campioni inclusi e quattro strumenti; formato compatibile 127 caricato/renderizzato da Furnace 0.6.8.3 (232), YMZ280B PCM16 a otto canali (sei con note, due di riserva). Subsong **Introduzione e tema** ritorna all'ordine 01; **Tema continuo** all'ordine 00.
- `../../Assets/Audio/Music/Prologue/Prologue_Intro.wav`: **86.4 secondi**, apertura completa (introduzione di 9.6s e primo tema di 76.8s). Includere il primo passaggio conserva le code native del piano al raccordo: nessun crossfade correttivo o taglio sull'accordo introduttivo.
- `../../Assets/Audio/Music/Prologue/Prologue_Loop.wav`: ciclo di **76.8 secondi**, senza dissolvenza globale; estratto dal secondo passaggio nativo. Il raccordo apertura/loop conserva esattamente la discontinuita naturale fra due campioni consecutivi del render continuo.
- `Prologue_Reference.wav`: unico ascolto approvato di 96 s; fade solo negli ultimi quattro secondi, non usato dal gioco.
- `Prologue_Track.json`, `Prologue_Verification.json` e `Approval.json`: specifica, provenienza, misure, approvazione e hash degli export runtime.
- `Samples/`: fonti del piano approvato; `../Studies/Samples/`: arpa, violoncello e viole dalla banca condivisa gia verificata. Manifest con commit immutabile, URL, autori, trasformazioni, hash e licenze complete nelle cartelle originali; nessun nuovo download o copia dei WAV sorgente. Campioni CC0 VCSL / VSCO-2-CE, Versilian Studios / Sam Gossner. Vecchia marimba conservata come fonte condivisa per la riproducibilita dei brani precedenti, non suonata in questo master.

Composizione/arrangiamento assistiti da Codex sulla direzione di Ivan Carnassale / Divano Studios; campioni di terzi distinti dalla partitura originale. Stesse accordature approvate degli studi: arpa +4, violoncello -16, viola +2 cent. I campioni del piano e i loro rapporti di livello restano identici. Gate, code e durata disponibile dei campioni verificati per tutti gli eventi, incluso il ritorno del ciclo.

## Riproduzione E Verifica

Sintesi/render effettuati dalla CLI reale di Furnace, non con il controllo grafico dell'editor o un sintetizzatore Python. Gli script in `Tools/Audio` preparano i dati e verificano gli export; non sono dipendenze del gioco. Configurazione separata dall'app aperta. Nessun riverbero esterno, limiter o normalizzazione del master WAV; fade di rilascio degli strumenti dentro il modulo.

```bash
python3 -B -m unittest discover -s Tools/Audio -p 'test_*.py' -v
python3 -B Tools/Audio/render_prologue.py Audio/Prologue/Prologue.fur \
  --furnace /mnt/01DA36695086D2D0/Download/furnace/furnace \
  --spec Audio/Prologue/Prologue_Track.json \
  --cache /home/ivan-pc/.cache/divinium-verification/prologue-runtime \
  --export-dir /home/ivan-pc/.cache/divinium-verification/prologue-exports
```

Generatore e renderer rifiutano sovrascritture implicite. `build_prologue.py --proposal` genera una revisione in un percorso separato: **non rigenerare sopra il master approvato o modificato manualmente in Furnace**. Le protezioni mantengono entrambi anche con `--replace-generated`. Dopo il lavoro manuale, il `.fur` rimane il sorgente canonico; per il render della nuova banca passare sempre la specifica come sopra.

59 test audio Python, inclusa conservazione esatta del piano principale, provenienza, rilasci, struttura e corrispondenza master/riferimento/runtime. Rirender dopo l'approvazione con tutti e tre gli hash identici alla proposta ascoltata; quattro strumenti/sei campioni e tre passaggi per entrambi i subsong in Furnace. PCM stereo 44.1kHz/16bit, zero campioni saturati; ascolto -23,0 LUFS, true peak -9,0 dBFS e escursione RMS fra frasi 2,92 dB. Giunzioni del loop e apertura/ciclo 0/0 numeriche, non una certificazione percettiva. Nessun ascolto fisico dichiarato da Codex. Intermedi eliminati; soli log/report in `~/.cache/divinium-verification/prologue-approved-b40xcw9w`.

## Integrazione Unity

`Prologue.asset` riferisce apertura e loop; `NarrativeSlideshow.prefab` espone `NarrativeMusicPlayer` e due AudioSource nel gruppo Music del mixer esistente. Programmazione DSP del secondo clip alla fine esatta del primo, un solo avvio per tutte le dodici tavole. Fade in/out con tempo non scalato; chiusura, Skip, disabilitazione e cambio scena fermano anche le sorgenti programmate. Il silenzio rimane il default delle altre presentazioni. La pausa del listener sospende insieme audio e clock DSP; la pausa del mondo (`timeScale=0`) non ferma la musica.

Integrazione per sola sostituzione dei due WAV, mantenendo percorsi/GUID, importatori PCM, definizione, prefab, mixer, fade e lettura delle tavole. Nessun builder di scena eseguito o sorgente C# modificato. Verifiche Unity e limiti registrati nell'unica nota operativa, `Docs/Production/Nota_Operativa.md`. Prossimo: riesaminare il tema gia esistente delle Celle, senza sostituirlo automaticamente.
