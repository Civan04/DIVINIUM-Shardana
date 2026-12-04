# Crocevia - boschi, limiti e compagno

27 novembre 2026. Applicazione della disposizione approvata nella scena
`Assets/Scenes/Studies/Chapter01_CrossroadsStudy.unity`.
Non e ancora il raccordo narrativo della campagna.

## Contenuto

- Sostituite le vecchie miniature: 589 alberi distribuiti nelle quattro
  masse approvate. Altezza 6-10 m, alcuni 12-14 m; tre LOD, materiali
  condivisi e instancing abilitato. Non compressa l'altezza con la scala
  geografica 1:40. Nessun nuovo arbusto ottenuto schiacciando un albero.
- Acqua, fasce di riva, sentieri, radure e schiarite dei focolari esclusi
  dalla piantumazione. Tronchi fisici nell'area esplorabile; bosco oltre
  Cabras solo visivo. Conservati 640 ciuffi d'erba e 85 pietre basse.
- Le chiome hanno volumi trigger dedicati alla camera, attivi solo
  nello studio del crocevia. Non bloccano i personaggi; la camera evita
  di entrare nel fogliame e adatta il campo visivo se viene avvicinata.
  Nessuna modifica alle camere degli ambienti esistenti che non
  abilitano esplicitamente questi volumi.
- Perimetro irregolare con collider continui sovrapposti agli estremi,
  nascosti nelle masse boschive/affioramenti dove possibile. Conservati
  i limiti anticaduta alle rive e il confine tecnico esterno. La camera
  ignora i collider invisibili, non gli ostacoli visivi reali.
- Raccordo meridionale ristretto attorno alla strada chiusa, evitando
  un largo aggiramento nel prato. Il segmento settentrionale usa la
  collisione dinamica del gregge, non una seconda parete fissa davanti
  al percorso apribile.
- Gli affioramenti di confine conservano i collider della roccia;
  non sono oggetti attraversabili usati per nascondere il muro invisibile.
- Gregge e strada copiati dai soli due oggetti gia esistenti della
  scena Vene: stessa condizione `GF01_SALINAS_ROUTE_OPEN`, stesso ID
  `gf01_salinas_flock`, stesso dialogo Maimoni. Nessun nuovo sblocco o
  motivo narrativo; collisioni adattate alla sezione dei percorsi.
- Due resti di accampamento, spenti: sorgente unico
  `Sources/CoastalColdCamp.bbmodel`, OBJ/MTL e palette dedicata.
  Nessun prompt, premio, cura, luce, fumo, suono, salvataggio o nemico.
- Jonah usa `JonahOverworld.prefab` e `CompanionFollower`, con party di
  studio Kaelo/Jonah in memoria. Nessun secondo sistema di seguito,
  GameSaveSession o passi del compagno. Non modifica il roster salvato.
- Foschia spostata a 320-620 m: il limite vicino e affidato al paesaggio,
  non a una chiusura atmosferica davanti al personaggio. Continuazione
  geografica e piano d'acqua estesi conservati.
- Le foglie aggiornano il property block soltanto al cambio di pausa
  o Riduci movimento. L'erba continua a ricevere la posizione del player
  ogni frame; il vento procede tramite il tempo dello shader.

## Sorgenti e manutenzione

`Boschi_Radure_01.json` resta la pianta autoriale. Eseguire
`node Tools/Art/create-crossroads-dressing.cjs` per produrre il derivato
Unity `CrossroadsDressing.json`, senza rigenerare o cambiare la geografia.
Il costruttore legge questo derivato tramite JsonUtility; nessuna nuova
dipendenza JSON o configurazione di progetto.

Il focolare e stato creato/esportato con Blockbench 5.2.2. Sedici elementi,
128 vertici e 192 triangoli, tutte le facce texturizzate. Riapertura del
sorgente ed esportazione confrontate: tolleranza geometrica di 1 micrometro
per l'arrotondamento nativo dei cubi ruotati, non uguaglianza binaria.
Nessuna copia alternativa/versionata del modello.

## Verifiche

Evidenze in
`/home/ivan-pc/.local/share/divinium-verification/crocevia-dressing-20261127/evidence`.
Risultati finali, tutti con uscita 0:

- `BuildCanopy.log`: scena ricostruita e audit di 16.816 Transform,
  mesh e materiali assegnati, nessuna sessione di campagna o uscita.
- `Regression.xml`: 476/476 EditMode, zero errori, skip o inconclusive.
  Selezione mirata su camera, paesaggio, allestimento e regressioni C1
  di dialoghi, mappe, salvataggi, abilita e combattimento. Non e una
  dichiarazione sull'intera suite del progetto.
- `PhysicsFinalCanopy.log`: Play Mode con input di tastiera, mouse e
  gamepad sintetici attraverso i binding effettivi. Percorsi riva-case,
  entrambi i rami, deviazioni reali ai due focolari e ritorno, Jonah al
  seguito, breve corsa, pausa/vento, cinque spinte del CharacterController
  contro il perimetro e apertura/richiusura del gregge con il suo flag
  originale in memoria. Nessun teletrasporto usato per certificare le
  traversate ai focolari. Le sole prove puntuali dei confini riposizionano
  il personaggio prima della spinta.
- `ViewsFinal.log`: 36 screenshot Game View in `Images/`: 30 orientamenti
  A-F, due focolari, una pianta diagnostica e tre viste 21:9. Full HD
  1920x1080 e ultrawide 1920x810; non e una prova a 2560x1080, ridotta
  dall'Editor nel renderer software di collaudo.
- `PixelAudit.json`: 36 immagini delle dimensioni attese, non uniformi,
  nessun pixel del magenta usato per segnalare shader mancanti. Controllo
  visivo aggiuntivo delle inquadrature e delle chiome presso i focolari.
- Modello: `CampModel.json` e `CampExportChecks.json`.

Costruzione e prove svolte nella copia privata persistente, non nella
cache di Chrome. Il collaudo Play Mode usa Xvfb/software GL e audio
disabilitato soltanto nella copia di verifica per evitare il precedente
arresto nativo dell'Editor; impostazione privata ripristinata a fine prova.
Non e un benchmark GPU, una certificazione audio o una prova con hardware
controller reale. I log precedenti conservano anche i tentativi falliti;
i risultati conclusivi sono i tre log e l'XML nominati sopra.

Scena, asset generati e relativi metadati trasferiti nel progetto
principale dopo il montaggio. I 53 file protetti di scene narrative,
mappe, Packages e ProjectSettings sono rimasti identici al controllo
iniziale `ProtectedBefore.json`. Le aggiunte al controller della camera
sono opt-in; le scene esistenti non abilitano i volumi delle chiome.

## Limiti del pacchetto

Aprire da **DIVINIUM > Studies > Open Crossroads Study**. La scena non
sostituisce ancora la campagna e non aggiunge scene alla build. Non
avvia nuovi capitoli, incontri o attivita secondarie.

Al termine del pacchetto del 27 novembre Atlantide conservava ancora
l'ingombro provvisorio. Il successivo modello riutilizzabile e le
quinte esterne sono descritti in `Atlantide_E_Quinte_2026_11_28.md`.
Restano separati regia dell'arrivo all'alba, scelta narrativa della
casa e raccordo a Sa domu. Non dichiarare chiuso il crocevia C1 o il
capitolo sulla sola base di questi allestimenti.
