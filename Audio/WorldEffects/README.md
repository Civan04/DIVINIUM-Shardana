# Effetti comuni del Capitolo 1

16 novembre 2026. L'autore approva entrambi gli ambienti e i due gruppi di
interazioni/combattimento presentati in chat. Approvazione degli ascolti,
non certificazione del mix su cuffie/altoparlanti dentro Unity.

- Acqua: Nox_Sound, Freesound 545663, CC0.
- Folla: Breviceps, Freesound 457043, CC0.
- Porte, baule, movimento e impatti: Kenney RPG Audio / Impact Sounds, CC0.
- Cura: arpa VCSL di Versilian Studios / Sam Gossner, dal campione gia
  documentato in `../Prologue/Samples` e `../Studies/Samples/Sources.json`.

`Water_HQ.mp3` e `Crowd_HQ.mp3` sono le anteprime pubbliche HQ, non i master
WAV originali. Non e stato aggirato il login per gli originali. I derivati PCM
non recuperano qualita persa dal formato MP3. `Sources.json` conserva URL,
autori, trasformazioni e hash; licenze Kenney negli asset importati.

Loop con raccordo lineare di 250 ms. La folla riceve filtro passa-basso a
1400 Hz e guadagno 0,55. Cura breve con arpa, senza voce o nuovo brano.
Composito delle porte di 1,8 s per il passaggio nero Celle-Arena; la caduta
Arena-Vene riusa il contatto morbido, senza una seconda copia del file.
Gli altri one-shot restano quelli originali. Nessuna normalizzazione automatica.

Runtime in `Assets/Audio/World/Common`: sorgenti sul bus SFX, separate dalla
musica e dai click UI. Acqua locale legata alle superfici visibili e al loro
scorrimento; lo Sfogo ha un emettitore separato, spento dal suo scarico
persistente anche quando la superficie e' soltanto scesa sotto il pavimento.
Folla discreta sotto i dialoghi; suoni di porte sotto nero solo
per le due transizioni assegnate. Riaprire un salvataggio non simula una nuova
raccolta o apertura. Nessun doppiaggio, cambio di regole o nuova ricompensa.

Gli ascolti di confronto e gli intermedi rimangono temporanei fuori progetto
e vengono rimossi dopo la verifica delle copie canoniche e dei derivati.
