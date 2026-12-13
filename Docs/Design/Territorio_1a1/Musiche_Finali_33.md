# Integrazione Musicale Finale - r33

## Ambito

Primo punto della checklist di chiusura, svolto separatamente dagli altri
su richiesta dell'autore. Le quattro registrazioni R2 sono tutte approvate
all'ascolto. Nessuna nuova composizione, variazione degli ambienti, modifica
ai dialoghi o ai materiali 2D; musiche precedentemente approvate invariate.
Le vecchie quattro proposte R1 restano respinte e non assegnate alle scene.

## In Gioco

- Riva: introduzione di 15 secondi e sezione dialogo ripetibile di 30 secondi,
  con passaggio programmato sul DSP. Il movimento verso Atlantide e il logo
  avviano l'apertura gia' presente nel brano approvato. La cutscene conserva
  la sua durata, senza adattarla a forza alla partitura.
- Mari Ermi: tema completo in loop, con le code raccordate invece di una
  pausa fra le esecuzioni. Il livello si abbassa durante i dialoghi.
- Sa domu: solo ambiente prima e durante l'allestimento. Il tema entra a
  casa sistemata, resta nella sera e torna anche caricando uno stato preparato.
- Partenza e titoli: tema dalla partenza ai crediti, con loop per chi rimane
  a leggerli. Non si riascolta caricando il pannello di capitolo gia' concluso;
  un errore di salvataggio non anticipa la musica della partenza.

`ChapterOneFinalMusic` riusa le due sorgenti del player narrativo esistente
per dissolvenze incrociate di 1,15 secondi. Nessun cambiamento al player
musicale condiviso con le scene precedenti. Gli asset stereo PCM sono in
streaming, non interamente decompressi in memoria. Music e SFX restano
bus separati; vento, acqua e suoni dell'allestimento sono conservati.

`Runtime.json` documenta i sei segmenti. MIDI, eventi delle partiture,
master FLAC e MP3 approvati sono intatti, con gli hash originali verificati.
Nessuna normalizzazione nota per nota o sezione per sezione. Aggiornati
i crediti esistenti IT/EN per FluidR3 e la copia della sua licenza nelle
future build, senza creare altre pagine nelle impostazioni.

## Verifiche

- 365/365 test EditMode mirati superati; undici test Python superati.
- Diagnostica GPU post-Vene fino ai titoli e al ricaricamento concluso,
  con un vero backend audio Editor. Non e' una nuova partita da zero.
- Ascolto lungo della riva: intro e un ciclo naturale completo del dialogo;
  attraversamento dei loop in streaming anche per villaggio, casa e titoli.
- PCM udibile su tutte le fasi previste, senza clipping nei campioni;
  silenzio della musica nella casa non preparata e nel salvataggio concluso.
- Music azzerato: ambiente ancora udibile. SFX/UI azzerati: musica udibile.
  Tutti i bus azzerati: assenza di sorgenti che aggirino il mixer.
- Diagnostiche preesistenti di storia, errori di scrittura, Jonah nella casa,
  ritorno al villaggio, due rami e persistenza finale superate.
- Integrazione identica alla copia collaudata: undici file modificati e
  diciannove aggiunti in Assets rispetto alla base di questo pacchetto;
  nessuna rimozione, variazione fuori ambito o nuovo GUID duplicato.
  Packages e ProjectSettings principali conservati.

L'Editor interattivo segnala allocazioni JobTempAlloc durante la chiusura;
lo stesso avviso e' presente nel collaudo audio r31, prima di questa modifica.
Non e' presentato come risolto o come certificazione delle prestazioni:
rimane da ricontrollare nel passaggio dedicato al collaudo/prestazioni.
Un primo avvio e' stato corretto per due argomenti mancanti nel verificatore;
il PASS riguarda la successiva compilazione ed esecuzione completa riuscita.

Evidenze durevoli:
`~/.local/share/divinium-verification/finale-music-r33-20261205/`:
`EditMode.xml`, `Preflight.json`, `FinalMusicPCM.json`, `AmbientPCM.json`,
`SemanticAudit.json`, `IntegrationIntegrity.json` e cattura del solo audio
del processo di collaudo. Salvataggi e preferenze personali non utilizzati.

Nessun commit/push o nuova build in questo punto. La r32 distribuita resta
intatta e non contiene le quattro nuove musiche. Restano da eseguire il
collaudo integrale sull'ultima revisione, il controllo finale di presentazione
e prestazioni e la preparazione della build candidata alla consegna.
