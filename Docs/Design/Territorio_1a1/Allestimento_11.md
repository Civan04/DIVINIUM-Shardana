# Allestimento esterno C1 alla scala 1:1

29-30 novembre 2026. Rifinitura della scena di studio corrente, ancora separata
dalla campagna. Nessuna modifica alle dimensioni di Atlantide, ai nove
ancoraggi, ai tracciati r8 o alla posizione degli scarichi sull'anello A.
La riva R resta priva di bocche e condotti. Altezza delle guglie e cinque
abitazioni rimangono parametri da valutare, non nuove approvazioni implicite.

## Terreno e rive

Due sole superfici locali sostituiscono i triangoli originali corrispondenti:
Mari Ermi/bivio a passo 4 m e riva a passo 2 m. Non sono piani appoggiati
sopra il terreno. I bordi coincidono con la griglia originaria; altezze
interpolate sulla stessa triangolazione, sfumatura del raccordo sui bordi.
Lievi irregolarita del suolo, raccordi sotto le fondazioni e sponda bassa
della sequenza sono autoriali, non nuova precisione del DSM reale.

Il terreno ha dettaglio materico condiviso, variazioni di vegetazione
secca/verde e arenile chiaro. I sentieri sono dipinti nello stesso materiale
con bordi irregolari, non mesh che galleggiano o sfarfallano sul pavimento.
Le informazioni dei percorsi sono salvate su un componente di binding e
riapplicate con MaterialPropertyBlock: gli array shader non dipendono dalla
serializzazione incompleta dei materiali. Nessuna nuova texture fotografica
o cartografia generata; riusate le texture della vegetazione gia selezionata.

## Vegetazione e tracce d'abbandono

- Le tre masse VN/VS/VE mantengono geometria e numero degli alberi. I tronchi
  sono redistribuiti in popolamenti irregolari, con distanza minima 6 m e
  rispetto di almeno 8 m da case e percorsi. Stesse altezze 8-14 m e modelli
  gia acquisiti, non alberi rimpiccioliti per simulare arbusti.
- Erba interattiva da InteractiveGrass, con mesh condivisa e batch spaziali
  di matrici, non migliaia di copie dei vertici. Rendering limitato alla
  distanza locale; vento ridotto con Reduce Motion. Preservati colori dei
  vertici, maschera del vento e compatibilita con le camere sovrapposte.
- Macchia bassa multi-fusto con un proprio sorgente canonico Blockbench
  `CoastalScrub.bbmodel`, palette opaca ed export OBJ/MTL. E un modello
  scenografico generico, non una specie botanica certificata e non una
  miniatura del modello Tree_01.
- Pietre calcaree, travi cadute e due focolari spenti dai modelli esistenti.
  Nessuna nuova interazione, cura, ricompensa, fiamma, missione o sorgente
  audio. Dettagli fuori da ingressi, traiettorie e primo piano della ripresa
  sulla riva. Le case restano tutte abbandonate.

## Collisioni e luce

Limite C1 derivato dall'inviluppo della pianta, ritagliato dalle acque e
occultato nei boschi e sulle rive. Collider invisibili, senza una nuova
fila di rocce o una parete scenografica artificiale. Il fondale geografico
prosegue oltre il limite: la vista regionale F1 rimane diagnostica e puo
mostrare il bordo del dataset, non e una camera di gioco.

Gregge e strada chiusa sono riusati dalle strutture esistenti, allineati ai
due rami del bivio. Nello studio gli impedimenti C1 restano chiusi anche ai
lati, senza inventare sblocchi. Quando la zona verra integrata nella
campagna, i limiti dovranno seguire le condizioni narrative effettive.

I tronchi percorribili hanno collisione, le chiome e le coperture delle case
hanno volumi di esclusione dedicati alla camera. La camera evita questi
volumi senza rendere solide le chiome per il personaggio. L'orbita rimane
quella gia esistente.

Mantenuta la direzione d'alba. La camera distante usa ora un piano vicino a
4 m nelle viste locali, per includere i casters nella distanza delle ombre
URP, e 1.000 m nella diagnostica regionale. La camera ravvicinata conserva
0,15-120 m. Nessuna modifica agli asset di qualita condivisi. Lo shader del
terreno riceve le ombre; rimangono le ombre sotto i piedi dei personaggi.

## Riproduzione

- `Tools/Art/prepare-territory-dressing.py`: genera `Dressing.json` dalla base
  `ScaleStudy.json` e dalle geometrie gia approvate. La base resta identica
  byte per byte; il suo SHA-256 e registrato nel nuovo file.
- `Tools/Art/create-coastal-scrub.cjs`: creazione o riapertura del solo
  sorgente canonico, esportazione e round-trip con Blockbench. Richiede il
  runtime Node con pngjs gia disponibile e una cartella di evidenza durevole.
- `TerritoryScaleStudyBuilder.BuildInIsolatedProject`: ricostruisce la stessa
  scena di studio nella copia Unity di verifica.
- `test-territory-dressing.py`, `TerritoryDressingTests` e
  `TerritoryDressingPlayMode`: dati, geometrie, collisioni e resa effettiva.

Evidenze in
`/home/ivan-pc/.local/share/divinium-verification/territorio-dressing-20261129/evidence/`.
Le immagini di controllo senza erba e senza ombre sono diagnostiche: lo
stato normale e ripristinato prima di uscire dalla prova. La compilazione
asincrona degli shader e disabilitata solo nel verificatore Editor isolato
per non scambiare il colore provvisorio di compilazione per il risultato
finale. Non e cambiata l'impostazione del progetto dell'autore.

Nessuna nuova scena nel Build Settings, nessun collegamento riva-villaggio,
nessun nuoto libero, nessuna modifica ai dialoghi o alle altre scene.
Questo lavoro non conclude la regia narrativa ne il modello artistico di
Atlantide. L'allestimento resta da valutare insieme nelle immagini e nel gioco.

## Esito del collaudo

- 17/17 controlli GIS dell'allestimento e 19/19 della base r10 superati.
  `ScaleStudy.json` identico alla base, SHA-256
  `42ba871de3dfd56efe0ede7fb1fd5676e1adb86a1db8c5c45b71e2862de6e912`.
- 18/18 test EditMode mirati, nessun fallimento o skip: studio metrico,
  allestimento e camera open-zone. Non rieseguita l'intera suite del gioco.
- Play Mode finale superato: 307 campioni lungo i sentieri con collider
  attivi, quattro angoli di orbita, prova vicino alla copertura di una casa,
  movimento e singolo follower senza passi aggiuntivi. 21 catture finali,
  incluse viste a 1920x1080, 3440x1440 e 640x360.
- Erba verificata nel rendering, non soltanto tramite conteggio: 9.019 pixel
  centrali differenti nel confronto acceso/spento. Ombre: 8.393 pixel, con
  tempo fermo, chiome senza vento ed erba disattivata in entrambe le immagini
  per non confondere l'animazione con l'effetto della luce.
- 6.200 ciuffi d'erba, 95 cespugli dal nuovo sorgente nativo, 155 pietre,
  15 travi cadute e due focolari; conservati 2.984 alberi da 8-14 m.
  Riapplicati 77 segmenti di limite invisibile nella sola zona C1.
- Round-trip nativo Blockbench 5.2.2 del cespuglio superato. I 31 solidi
  urbani conservano superfici chiuse e orientamento delle facce corretto.
- Trasferimento nel checkout: 1.079 file pertinenti identici alla copia
  collaudata. Dei 8.878 file presenti prima dell'intervento, 8.398 rimangono
  identici; 464 modifiche previste nello studio e nel relativo indice, 16
  vecchi file delle otto mesh-sentiero rimossi. Nessuna variazione imprevista,
  nessun nuovo GUID duplicato. Tutti i 31 asset dei solidi urbani sono anche
  identici byte per byte. Dettagli in `IntegrationIntegrity.json`.

Nel collaudo permane un'eccezione dell'indice di ricerca dell'Editor Unity
(`UnityEditor.Search.SearchDatabase`, all'avvio), non del gameplay. Il
verificatore riprende soltanto da quell'errore noto e non ignora le eccezioni
del gioco. Non certificati prestazioni hardware, sequenza narrativa completa
o qualita artistica finale. Nessun commit/push in questo passaggio.

Per aprire lo studio: `DIVINIUM > Studies > Open 1 to 1 Territory Scale Study`.
In Play Mode F2 mostra la riva, F3 il villaggio percorribile; F1 e soltanto
la vista diagnostica regionale. La campagna usa ancora le sue scene esistenti.
