# La soglia del mare

Tema originale del menu principale, **approvato all'ascolto dall'autore il 21 ottobre 2026**. Pianoforte, arpa folk e tre interventi radi di marimba: stessa famiglia timbrica del prologo, melodia e arrangiamento distinti. Nessun drone FM, arco, campanaccio o percussione secca. Colore Re dorico/minore, 6/8, semiminima puntata 60 BPM (semiminima 90), ciclo di 32 battute / 64 secondi.

- `MainMenu.fur`: master editabile in Furnace 0.6.8.3, formato 127, YMZ280B PCM16; otto canali, uno in riserva. I cinque campioni sono inclusi nel modulo.
- `../../Assets/Audio/Music/MainMenu/MainMenu_Loop.wav`: loop stereo PCM16/44.1kHz di 64s, estratto dal secondo ciclo nativo, senza dissolvenza globale. Collegato al controller esistente nella scena `MainMenu`; fade e routing Music gia gestiti da quel controller. Non sostituita o rigenerata la UI.
- `MainMenu_Verification.json`: hash e misure del render. Anteprima approvata di 80s (8s di introduzione, tema, ritorno), introduzione non utilizzata dal menu e copie dei WAV spostate in `~/.cache/divinium-verification/approved-music-previews/MainMenu`.

Pianoforte Kawai, arpa folk e marimba da VCSL / Versilian Studios, registrazioni **CC0** sullo stesso commit del prologo. Provenienza, autori, URL immutabili, radici, trasformazioni e hash in `../Prologue/Samples/Sources.json`, testo licenza in `../Prologue/Samples/LICENSE-VCSL.txt`. Un solo set di sorgenti condiviso: niente copie o acquisizioni ridondanti. Composizione/arrangiamento assistiti da Codex sotto la direzione di Ivan Carnassale / Divano Studios; nessuna trascrizione o registrazione di NieR o altro brano esistente. Non presentato come registrazione tradizionale sarda autentica.

Generatore: `Tools/Audio/build_main_menu.py`, riusa il writer e gli strumenti del prologo. Non sovrascrive il master salvo esplicito `--replace-generated`: mai usarlo sopra modifiche manuali in Furnace. Renderer reale:

```bash
python3 -B Tools/Audio/render_prologue.py Audio/MainMenu/MainMenu.fur \
  --furnace /mnt/01DA36695086D2D0/Download/furnace/furnace \
  --cache /home/ivan-pc/.cache/divinium-verification/main-menu-piano \
  --stem MainMenu --speed 10 \
  --export-dir /home/ivan-pc/.cache/divinium-verification/main-menu-exports
```

Misure del loop approvato: picco -8.55dBFS, RMS -26.38dBFS, zero saturazioni, delta al ritorno massimo 0.00074 del fondo scala. Non una certificazione di resa su ogni impianto o assenza percettiva di click. Il vecchio MP3 del menu resta conservato ma non assegnato; il brano di combattimento non e stato sostituito da questo pacchetto. Verifiche Unity e residui nella nota operativa del progetto.
