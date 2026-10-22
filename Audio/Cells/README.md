# Pietra e respiro

Tema originale delle Celle, approvato all'ascolto dall'autore il 21 ottobre
2026. Pianoforte essenziale, pochi interventi di arpa, pause per lasciare
spazio ai rumori ambientali. Nessun drone, arco o campanaccio ripetuto.
Stessa famiglia di strumenti approvata per prologo/menu, melodia distinta.

- `Cells.fur`: master editabile Furnace 0.6.8.3 / formato 127, YMZ280B PCM16.
- `../../Assets/Audio/Music/Cells/Cells_Loop.wav`: unico WAV runtime,
  stereo PCM16/44100Hz, ciclo 89.6s senza fade incorporato. 6/8, velocita
  tracker 14, semiminima puntata circa 42.86 BPM.
- `Cells_Verification.json`: hash, read-back nativo e misure del render.
  Anteprima approvata e introduzione derivata non utilizzata in
  `~/.cache/divinium-verification/cells-music-preview`, fuori dal progetto.

Cinque campioni incorporati nel modulo, dallo stesso set CC0 VCSL / Versilian
Studios gia usato dal prologo. Provenienza, URL immutabili, hash e licenza in
`../Prologue/Samples/Sources.json` e `LICENSE-VCSL.txt`. Nessuna nuova libreria
acquisita o copia dei campioni sorgente. Composizione/arrangiamento assistiti
da Codex sotto la direzione di Ivan Carnassale / Divano Studios; nessuna
trascrizione di musica esistente o pretesa di registrazione sarda autentica.

Generatore `Tools/Audio/build_cells.py`: preserva il master esistente salvo
esplicito `--replace-generated`, da non usare sulle modifiche manuali.
Renderer:

```bash
python3 Tools/Audio/render_prologue.py Audio/Cells/Cells.fur \
  --furnace /mnt/01DA36695086D2D0/Download/furnace/furnace \
  --cache /home/ivan-pc/.cache/divinium-verification/cells-music-render \
  --stem Cells --speed 14 \
  --export-dir /home/ivan-pc/.cache/divinium-verification/cells-music-preview
```

Loop: picco -11.79dBFS, RMS -32.40dBFS, nessuna saturazione; delta al ritorno
massimo 0.000886 del fondo scala. Non prova acustica di click o bilanciamento
in Unity. `SceneMusicController` riusa `NarrativeMusicPlayer` e il gruppo
Music del mixer: attende il prologo, fade-in locale, fade-out su caricamento,
stop su disabilitazione/unload. Stato delle prove Unity nella nota operativa.
