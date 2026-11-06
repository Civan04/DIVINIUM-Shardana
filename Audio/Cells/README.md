# Pietra e respiro

**Revisione del 6 novembre 2026 approvata all'ascolto dall'autore e integrata
nelle Celle.** Master esattamente uguale alla proposta ascoltata, senza
ulteriori ritocchi; un solo riferimento conservato, nessuna cartella Proposal.
Sostituisce l'edizione del 21 ottobre mantenendone la melodia.

## Direzione

Pianoforte raccolto per il risveglio disorientato di Kaelo, distinto dalla
cerimonia dell'Arena. Trenta note della melodia e tre interventi d'arpa
preservati, con tempi, dinamiche e panning identici. Accompagnamento ridotto
da 80 a 33 note, bassi meno regolari e piu pause. Rilasci singoli, senza
riavviare la coda; nessun organo, arco, marimba, percussione o voce.

Stesso 6/8, velocita tracker 14, semiminima puntata circa 42,86 BPM.
La scena usa il ciclo di **89,6 s**, senza l'introduzione dell'ascolto;
nessuna sincronizzazione imposta a dialoghi o tempo di esplorazione.

## File E Fonti

- `Cells.fur`: master modificabile Furnace 0.6.8.3 (232), formato 127,
  YMZ280B PCM16; due strumenti/quattro campioni e due subsong.
- `Cells_Reference.wav`: unico ascolto approvato di 112 s, fade soltanto
  negli ultimi quattro secondi; non e il WAV usato dal gioco.
- `../../Assets/Audio/Music/Cells/Cells_Loop.wav`: unico WAV runtime,
  stereo PCM16/44100 Hz, senza fade globale incorporato.
- `Cells_Track.json`, `Cells_Verification.json`, `Approval.json`:
  specifica, provenienza, approvazione, misure e hash.

Tre campioni del piano e stessa arpa CC0 VCSL / Versilian Studios /
Sam Gossner, con PCM e intestazioni preservati. Provenienza, commit,
URL immutabili, hash e licenza in `../Prologue/Samples`. Nessun download
o copia dei campioni; fonti condivise conservate per gli altri brani.
Composizione/arrangiamento assistiti da Codex sotto la direzione di
Ivan Carnassale / Divano Studios; nessuna trascrizione o autenticita sarda
dichiarata per queste registrazioni generiche.

## Verifiche E Riproduzione

67 test audio Python, incluso confronto con il controllo tecnico che cambia
solo tre byte degli inviluppi del vecchio modulo. Rirender reale Furnace
con tutti e tre gli export identici agli hash della proposta ascoltata.
Loop: picco -11,90 dBFS, RMS -33,51 dBFS, nessuna saturazione, giunzione
numerica 0/0. Ascolto -30,1 LUFS, true peak -11,9 dBFS e escursione RMS
fra frasi 3,31 dB. Nessuna normalizzazione, limiter o riverbero esterno.
Queste misure non sostituiscono la verifica percettiva del mix in Unity.

```bash
python3 -B -m unittest discover -s Tools/Audio -p 'test_*.py' -v
python3 -B Tools/Audio/render_prologue.py Audio/Cells/Cells.fur \
  --furnace /mnt/01DA36695086D2D0/Download/furnace/furnace \
  --spec Audio/Cells/Cells_Track.json --stem Cells \
  --cache /home/ivan-pc/.cache/divinium-verification/cells-music-render \
  --export-dir /home/ivan-pc/.cache/divinium-verification/cells-music-exports
```

`build_cells.py --proposal` genera soltanto in un percorso separato e
protegge master approvati o modificati manualmente anche con
`--replace-generated`. Il `.fur` rimane il sorgente modificabile canonico;
per renderizzare la nuova banca passare sempre la specifica come sopra.

Integrazione tramite sola sostituzione del WAV runtime: percorso/GUID,
importatore PCM, scena, mixer e UI invariati. `SceneMusicController` riusa
`NarrativeMusicPlayer` e il gruppo Music: attende il Prologo, fade-in locale,
fade-out su caricamento e stop su disable/unload. Nessun builder eseguito.
Esiti Unity, pulizia e stato del commit sono nell'unica nota operativa,
`Docs/Production/Nota_Operativa.md`. Intermedi eliminati; soli audit in
`~/.cache/divinium-verification/cells-approved-cleanup-mckyrz9r`.
