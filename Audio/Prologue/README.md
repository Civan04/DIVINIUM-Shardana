# Memorie nella pietra

Revisione timbrica del prologo, 21 ottobre 2026. **Approvata all'ascolto dall'autore e collegata al prologo Unity.** Famiglia piano/arpa/marimba approvata anche per i brani successivi. La composizione e il pianoforte approvati non sono stati rigenerati. Prove precedenti conservate fuori dal repository in `~/.cache/divinium-verification`.

## Direzione

Colonna sonora mitologica mediterranea, melodica e solenne, con radici sarde. Da NieR si prende il riferimento all'emozione e alla centralita del tema, non una melodia, registrazione o trascrizione. Per le dodici tavole rimane un solo brano continuo, indipendente dal ritmo di lettura. Nessuna voce recitata o cantata in questo pilota.

Tema originale in Re minore modale, **6/8**, pulsazione di semiminima puntata 50 BPM (semiminima 75). Quattro battute introduttive, trentadue di tema. Il pianoforte principale mantiene note, tempi, volumi, panning e i tre campioni approvati: hash degli eventi e dei WAV fissati nei test. Fondamentali dell'accompagnamento ridotte da 103 a 78 come livello base (circa -2.4dB), senza cambiare le note. Arpa pizzicata discreta al posto dei violoncelli e sette interventi di marimba intonati un'ottava sopra la fondamentale dell'accordo. Niente tamburo, campanaccio o colpi secchi; canale 7 di Furnace lasciato in riserva, senza note.

La componente sarda rimane da approfondire: arpa e marimba sono registrazioni generiche, non strumenti sardi dichiarati autentici. Non presenti launeddas o canto a tenore. Approvazione artistica dell'autore distinta dalle misure tecniche e dalla verifica d'integrazione.

## File E Fonti

- `Prologue.fur`: master modificabile in Furnace, cinque campioni inclusi e tre strumenti; formato compatibile 127 caricato/renderizzato da Furnace 0.6.8.3, YMZ280B PCM16 a otto canali (sette con note, uno di riserva). Subsong **Introduzione e tema** ritorna all'ordine 01; **Tema continuo** all'ordine 00.
- `../../Assets/Audio/Music/Prologue/Prologue_Intro.wav`: **86.4 secondi**, apertura completa (introduzione di 9.6s e primo tema di 76.8s). Includere il primo passaggio conserva le code native del piano al raccordo: nessun crossfade correttivo o taglio sull'accordo introduttivo.
- `../../Assets/Audio/Music/Prologue/Prologue_Loop.wav`: ciclo di **76.8 secondi**, senza dissolvenza globale; estratto dal secondo passaggio nativo. Il raccordo apertura/loop conserva esattamente la discontinuita naturale fra due campioni consecutivi del render continuo.
- `Prologue_Verification.json`: hash, formato, durate e misure del candidato effettivamente renderizzato.
- Anteprima sfumata di 96s, confronto prima/dopo di 25s e copie duplicate dei WAV spostati in `~/.cache/divinium-verification/approved-music-previews/Prologue`, su autorizzazione dell'autore. Non usati dal gioco e non necessari nel repository.
- `Samples/`: cinque campioni mono PCM16 22050Hz, licenza CC0 completa e `Sources.json` con commit immutabile, URL, autori, hash e trasformazioni. Pianoforte Kawai, arpa folk e marimba da [VCSL](https://github.com/sgossner/VCSL), Versilian Studios / Sam Gossner. Non sono brani pronti importati. Campioni dismessi rimossi da questa cartella dopo il backup, senza cambiare i tre WAV del piano.

Composizione/arrangiamento assistiti da Codex sulla direzione di Ivan Carnassale / Divano Studios; campioni di terzi distinti dalla partitura originale. Rimozione del silenzio iniziale, mono/22050Hz, durata limitata, fade ai bordi e gain comune per gruppo. Verificate spettralmente le radici dei nuovi suoni: arpa Do4 (~261.6Hz), marimba Si3 (~246.9Hz), non assegnate dal solo nome originale. I campioni del piano e i loro rapporti di livello restano identici.

## Riproduzione E Verifica

Sintesi/render effettuati dalla CLI reale di Furnace, non con il controllo grafico dell'editor o un sintetizzatore Python. Gli script in `Tools/Audio` preparano i dati e verificano gli export; non sono dipendenze del gioco. Configurazione separata dall'app aperta. Nessun riverbero esterno, limiter o normalizzazione del master WAV; fade di rilascio degli strumenti dentro il modulo.

```bash
python3 -B -m unittest discover -s Tools/Audio -p 'test_*.py' -v
python3 -B Tools/Audio/render_prologue.py Audio/Prologue/Prologue.fur \
  --furnace /mnt/01DA36695086D2D0/Download/furnace/furnace \
  --cache /home/ivan-pc/.cache/divinium-verification/prologue-runtime \
  --export-dir /home/ivan-pc/.cache/divinium-verification/prologue-exports
```

Generatore e renderer rifiutano sovrascritture implicite. `--replace-generated` autorizza a rimpiazzare un candidato: **non rigenerare sopra un master modificato manualmente in Furnace**. Dopo il lavoro manuale, il `.fur` rimane il sorgente canonico. Per ricreare i campioni usare `prepare_prologue_samples.py`, con la cache originale e i commit fissati nel sorgente.

Dodici test di authoring passati, inclusa la conservazione esatta del piano principale; read-back di tre strumenti/cinque campioni e tre passaggi per entrambi i subsong in Furnace. PCM stereo 44.1kHz/16bit, zero campioni saturati; anteprima picco -7.43dBFS e RMS -25.12dBFS. FFmpeg `ebur128`: -22.5 LUFS integrati, true peak -7.4dBFS. Delta al ritorno del loop sotto 0.0017 del fondo scala: non una garanzia percettiva di assenza di clic. Risultati del confronto dei canali nel report; nessuna dichiarazione di ascolto diretto da parte di Codex.

## Integrazione Unity

`Prologue.asset` riferisce apertura e loop; `NarrativeSlideshow.prefab` espone `NarrativeMusicPlayer` e due AudioSource nel gruppo Music del mixer esistente. Programmazione DSP del secondo clip alla fine esatta del primo, un solo avvio per tutte le dodici tavole. Fade in/out con tempo non scalato; chiusura, Skip, disabilitazione e cambio scena fermano anche le sorgenti programmate. Il silenzio rimane il default delle altre presentazioni. La pausa del listener sospende insieme audio e clock DSP; la pausa del mondo (`timeScale=0`) non ferma la musica.

Ricostruzione delimitata via `DIVINIUM/Story/Configure Prologue Music (preserve layout)`: non ricrea la UI. Le verifiche Unity e i limiti finali sono registrati nell'unica nota operativa, `Docs/Production/Nota_Operativa.md`. Il tema/ambiente delle Celle si produce nel pacchetto successivo; questo collegamento non lo dichiara gia completato.
