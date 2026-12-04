# Terreno, riva e Mari Ermi: tre piante coordinate

28 novembre 2026. Pacchetto di progettazione, non implementazione Unity.

## Base conservata

La rete d'acqua r8 e stata accettata dall'autore e non viene modificata: biforcazione dopo C, tre laghetti tra O e B eliminati dalla finzione, collegamento diretto O-stagno. Restano la citta da 8 km, le sue due coppie di assi, i nove ancoraggi, i nove collegamenti e il punto R. Nessun ritorno alla grande laguna r5.

`Tre_Piante_09.json` contiene le nuove proposte. Cinque abitazioni, H1 come casa candidata, le altezze urbane e le quote locali di progetto NON sono approvazioni precedenti dell'autore. La generazione non modifica Assets, scene, salvataggi o il codice runtime.

## 1. Terreno generale

Acquisite le celle pubbliche N39 E008 e N40 E008 di Copernicus GLO-30 dalla distribuzione AWS del 2021. Sono dati DSM, cioe superficie con edifici e vegetazione, non un DTM del suolo nudo o un rilievo locale. Passo originale di un secondo d'arco; carta generale aggregata a 0,0018 gradi, circa 200 m nella direzione nord-sud. Quote in metri EGM2008. Le curve mostrate sono 10, 25, 50, 100, 200, 400 e 600 m.

La lettura mantiene la pianura costiera del Sinis e il rilievo verso l'entroterra, senza inventare catene di montagne per occultare il confine. I campioni DSM sugli ancoraggi sono in `Quote_09.json`: per esempio Mari Ermi 6,85 m, Milis 161,31 m e accesso di Agartha 215,26 m. Sono osservazioni del dataset, non quote esecutive delle case o degli ingressi.

La base scenica si estende a [8.225, 39.845, 8.835, 40.15], oltre il rettangolo delle localita. Questa continuazione geografica serve al fondale e non sblocca esplorazione. L'alfa resta limitata all'ambito gia proposto presso Mari Ermi; gli interni e i dungeon rimangono separati. In Unity sara opportuno usare un riferimento metrico UTM 32N e suddividere il terreno, non una mesh monolitica o un nuovo fattore di compressione.

Il vecchio estratto della terraferma terminava a nord prima di questa estensione. Per non rappresentare il bordo del dataset come una falsa costa, il contorno oltre la copertura del vecchio estratto e completato con geometria pubblicata Natural Earth 1:10 milioni; tutta la terraferma precedente e conservata, evitando giunzioni artificiali sul rettangolo delle localita. Le curve DSM sono ritagliate contro questa terraferma. La continuazione e in `Continuazione_Costa_09.geojson`: e fondale regionale generalizzato, non cartografia metrica di dettaglio. La scala 1:10 milioni descrive la fonte cartografica, non una compressione del mondo di gioco.

I cinque segmenti idraulici sono controllati lungo profili ogni 100 m. La superficie DSM e separata dall'alveo proposto. Il datum di progetto e acqua meridionale = 0; il campione DSM dell'acqua vale -2,5 m, ma NON e una misura di profondita o un livello reale certificato dello stagno.

La proposta di raccordo mantiene il sistema quasi allo stesso livello: fiume settentrionale +0,60 -> +0,40 m; S -> biforcazione +0,40 -> +0,30; ramo sinistro +0,30 -> +0,25; ramo verso O +0,30 -> +0,08; O -> stagno +0,08 -> 0. Il fondo di studio e 0,60 m sotto la superficie dell'acqua. Sono quote creative modificabili, non ricavate dalla precisione centimetrica del DSM.

Il confronto segnala abbassamenti locali massimi di riferimento di circa 5-12 m. Non basta applicare una texture d'acqua al terreno reale: servono avvallamenti e raccordi delle rive. Sono quindi rappresentati corridoi di modellazione con sponde indicative 1:3, senza cambiare il corso in pianta o scavare nelle piattaforme urbane. Questi valori confrontano la proposta con una superficie DSM che puo comprendere chiome e manufatti; NON sono computi di scavo o pendenze certificate. Il futuro terreno locale richiedera verifica in 3D e, se necessaria, una base DTM piu dettagliata.

Le masse boschive presso il villaggio sono proposte artistiche, non boschi censiti. Sono ritagliate contro le acque e lasciano liberi edifici, sentieri, accesso dal bivio e rami verso gregge e strada chiusa. Alberi 8-14 m, con profondita effettiva delle quinte; non alberi minuscoli usati come arbusti. Nessuna nebbia obbligatoria o fila sottile di rocce per nascondere il bordo tecnico.

## 2. Riva, tre bocche e vista all'alba

Il riferimento R resta [8.4663331, 39.9368378]. Il fronte degli scarichi segue la tangente della sponda locale. Tre aperture da 3 m con profondita 6 m e interasse 8 m riprendono i tre passaggi reali del layout attuale delle Vene. Altezza libera 3 m, fondo +0,15 m e argine +3,20 m sono invece nuove quote proposte. Eventuali spostamenti del fondale o della piccola piazzola sono interventi locali di scena, non un nuovo allargamento dello stagno.

Kaelo e Jonah sono collocati nella stessa zona d'acqua bassa, con fondale scenico proposto a -0,45 m. La camera e sulla terraferma, alle loro spalle; il campo orizzontale di studio e 108 gradi. Dal riferimento R la citta occupa circa 96,18 gradi: la lente larga e riservata alla ripresa d'apertura, non alla camera ordinaria di esplorazione. Il profilo longitudinale e il panorama sono studi geometrici, non rendering 3D definitivi.

La sagoma riprende la disposizione irregolare delle guglie del precedente studio artistico, non la sua scala compressa o i satelliti sbagliati. Proposte iniziali: piattaforma +24 m, recinto esterno +140 m, interno +100 m, coperture dei satelliti C/D/E a +85/+180/+110 m e guglia dominante alta 2.400 m sopra la piattaforma. Queste dimensioni servono a giudicare la monumentalita dalla distanza reale e restano da approvare; non sono metri dedotti dai pixel dell'artwork. Nessuna nuova funzione narrativa viene assegnata a una guglia. D puo risultare occultata dal nucleo dalla visuale di R: non si forza la comparsa di una struttura che si trova dietro un'altra.

Proposta di regia: emersione e ricomposizione dei due personaggi nell'acqua bassa, apertura sull'insieme urbano e lieve movimento controllato, logo che emerge graficamente dietro la silhouette, dissolvenza nera ed ellissi direttamente allo spazio comune del villaggio. Il logo resta un elemento di regia, non un gigantesco oggetto fisico o un nuovo portale. Non sono riscritti i dialoghi o aggiunti effetti sonori non approvati.

Luce d'alba proposta da est, azimut 80 gradi ed elevazione 3 gradi: luce radente calda con riempimento ambientale leggibile, non un faretto sul terreno o una parete emissiva. Nessun impegno su una data astronomica della storia. Le tre bocche raggiungono la stessa sequenza; questa non abilita nuoto libero, ritorno nelle Vene o percorso a piedi verso il villaggio.

## 3. Villaggio abbandonato di Mari Ermi

Ancoraggio invariato [8.4023, 39.9678]. Proposta: cinque case raccolte intorno a una piccola area comune, non una sola abitazione e non edifici distribuiti per riempire artificialmente chilometri. Tutte sono abbandonate. Impronta di ciascuna 6,1 x 7,1 m e altezza 4,5 m, coerenti con il modello di studio e con l'artwork `Sa domu de Mari Ermi Background.jpg`, ispezionato senza modificarlo. Le porte sono orientate verso lo spazio comune; le impronte ruotano senza cambiare dimensioni.

H1 e riparabile ed e la candidata della pianta per la scelta durante la scena; H2 ha il tetto molto danneggiato; H3 una copertura lesionata; H4 e chiusa; H5 e un rudere. Non vengono inventati negozi, locande, ricompense, quest o interni per tutte le case. La casa effettiva si decide nella regia narrativa, non per uno spawn gia dentro un'abitazione scelta.

V indica l'arrivo dopo l'ellissi; S lo spazio di sosta del gruppo. Il raccordo porta alla casa candidata solo dopo questo momento. Sentieri di circa 3 m, accessi liberi e almeno 8 m di rispetto per i centri dei tronchi nella prima disposizione. Due focolari spenti rimangono esclusivamente scenografici, fuori dalle porte e dal percorso. Le osservazioni DSM sulle case variano da circa 6,85 a 9,46 m: le fondazioni andranno raccordate localmente, non si assume una piattaforma unica gia rilevata.

Il bivio C rimane a circa 402 m dal villaggio, con gregge E verso Salinas e strada chiusa F verso Maimoni. I due rami sono disegnati e lasciati liberi dai boschi, conservando condizioni e progressione esistenti. L'arrivo narrativo e gia nel villaggio: non si impone al giocatore una camminata dalla riva o dal bivio. Jonah usa il follower esistente, senza secondo NPC e senza riprodurre i passi dei compagni.

## Fonti e riproducibilita

- Specifica: `Tre_Piante_09.json`; dati spaziali: `Piante_09_Spatial.json`.
- Quote e campioni: `Quote_09.json`; curve di livello derivate: `Rilievo_09.geojson`.
- Contorno di continuazione scenica: `Continuazione_Costa_09.geojson`; sorgente https://github.com/nvkelso/natural-earth-vector/blob/master/geojson/ne_10m_land.geojson
- Generazione: `Tools/Art/prepare-three-plans.cjs` e `Tools/Art/sample-territory-dem.py`.
- Fonti e SHA-256 delle due celle sono registrati in `Quote_09.json` e `PlanChecks.json`.
- Fonti originali di coste e acque: OpenStreetMap, ODbL, e Natural Earth, come nelle attribuzioni precedenti.
- Fonte DSM e licenza: https://copernicus-dem-30m.s3.amazonaws.com/readme.html
- Distinzione DSM/DTM, datum e condizioni ufficiali: https://dataspace.copernicus.eu/explore-data/data-collections/copernicus-contributing-missions/collections-description/COP-DEM

Attribuzione dei dati derivati: produced using Copernicus WorldDEM-30, copyright DLR e.V. 2010-2014 e Airbus Defence and Space GmbH 2014-2018, fornito sotto COPERNICUS da Unione Europea ed ESA, tutti i diritti riservati. Il testo originale completo e mantenuto nelle tavole; nessuna attivita e presentata come approvata dai fornitori.

Le celle originali, l'ambiente GIS isolato e le evidenze sono fuori dalla cache del browser, sotto `/home/ivan-pc/.local/share/divinium-verification/territorio-tre-piante-20261128/` e `runtime/gis-venv`. Non sono aggiunti raster da decine di megabyte al repository.

## Criteri di verifica

I controlli geometrici verificano case asciutte e non sovrapposte, boschi fuori da case e sentieri, accessi esistenti sgombri, corrispondenza dimensionale delle tre bocche con le Vene, attori nell'acqua, camera sulla terraferma, citta dentro il campo proposto e continuita delle quote di progetto alla biforcazione. L'assenza del raccordo riva-villaggio resta un vincolo esplicito.

Queste verifiche non equivalgono a un collaudo Unity: restano da approvare le nuove piante, le altezze, il numero delle case e gli interventi locali sul terreno prima del montaggio 3D.

Verifica completata: 19 controlli geometrici superati e 66 casi browser su sette disegni, cinque profili idraulici, due temi e larghezze 320/736/1024 px. Nessuna sovrapposizione di testi o testo fuori area; controllati selezione, tastiera, ripristino dello stato e campi nascosti nelle viste senza selezione. Ispezionate carta generale, contesto, riva, profilo, panorama e abitazioni nei due temi. I centri delle piccole impronte sono espliciti: non si usa il centroide sferico numericamente instabile di poligoni di pochi metri per posizionare le etichette.

La base r8 mantiene SHA-256 `7e7725092bd65a4392f0a7fc00056f1b496399eea5bd359c71fd6afb8454a741`; 56 file Unity protetti invariati e `git diff --check` superato. Evidenze in `/home/ivan-pc/.local/share/divinium-verification/territorio-tre-piante-20261128/evidence/`.
