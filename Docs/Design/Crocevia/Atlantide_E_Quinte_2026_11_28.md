# Atlantide e continuita del paesaggio

28 novembre 2026. Modello da distanza e allestimento della scena
`Assets/Scenes/Studies/Chapter01_CrossroadsStudy.unity`, non ancora
raccordo narrativo della campagna.

## Atlantide

- Riferimento autoriale: `Divinium Shardana Map.png` e panorama del
  menu originale. Originali non modificati; hash della carta nel
  manifesto `Assets/Art/Environment/Atlantis/Landmark.json`.
- Due recinti concentrici, tre strutture laterali (due anelli e un
  disco), nove guglie principali sfaccettate e tredici schegge minori.
  Pietra chiara, facce turchesi e sottili inserti bronzei. Nessuna
  trasparenza usata per simulare aperture o superfici mancanti.
- Ponti con vere aperture ad arco, pile e intradossi. I raccordi di
  scena usano una campata e un giunto riutilizzabili; approdi sul
  terreno asciutto, esterni al perimetro giocabile. Nessuna collisione
  o nuova strada percorribile verso la citta.
- Sorgenti Blockbench canonici in `Assets/Art/Environment/Atlantis/Sources`:
  `AtlantisLandmark.bbmodel`, `AtlantisCauseway.bbmodel` e
  `AtlantisCausewayJoint.bbmodel`. Esportazioni OBJ/MTL e palette
  incorporata; geometria completa, compresi fondi e pareti interne.
- Prefab condiviso `Assets/Prefabs/Environment/Atlantis/AtlantisLandmark.prefab`.
  Una mesh e un materiale per la citta: 13.156 triangoli. Non vengono
  conservati due falsi LOD con geometria identica. Anche campata e
  giunto sono prefab separati, derivati dai rispettivi sorgenti nativi.
- La posizione geografica resta dentro lo stagno di Cabras, allo
  stesso ancoraggio. Scala di rappresentazione 0,55 nel solo studio;
  non e una misura certificata della citta. Il prefab resta indipendente
  da questa trasformazione e riutilizzabile in altre scene.
- Campo visivo dello studio portato a 64 gradi per includere la
  guglia dominante dalla riva; invariate rotazione libera, posizioni
  delle camere, comandi e camere degli altri ambienti.

E un modello di fondale tridimensionale, non il kit degli interni o
l'intera citta percorribile. L'approvazione visiva dell'autore resta
distinta dai controlli tecnici del modello.

## Quinte esterne

- Conservati scala orizzontale 1:40, terreno percorribile, costa,
  sentieri, ancoraggi, radure, case, confini e blocchi dei percorsi.
  L'autore accetta queste dimensioni per l'alfa; una futura revisione
  delle dimensioni non viene anticipata da questo pacchetto.
- Oltre la griglia percorribile: 1.634 alberi aggiuntivi alti 7-13 m,
  ricavati dal LOD2 del repository gia selezionato. Geometria raccolta
  in 164 gruppi spaziali/materiali; non alberi rimpiccioliti per fingere
  cespugli. Ombre proiettate disattivate nel fondale; pausa e Riduci
  movimento continuano ad applicarsi alle foglie.
- Rilievi solo scenografici a oltre 90 m dalla griglia principale,
  limitati alla terra asciutta e attenuati verso le rive. Nessuna
  variazione dei dati geografici o delle quote del terreno giocabile.
  Non sono un modello altimetrico reale. Nessun collider nel fondale.
- Non aumentata la nebbia per nascondere i vuoti: restano 320-620 m.
  Il mare resta aperto, le visuali verso terra hanno piu strati di
  vegetazione e rilievi. Non vengono aggiunti incontri o interazioni.

## Verifiche

Evidenze persistenti in
`/home/ivan-pc/.local/share/divinium-verification/atlantis-20261128/evidence`.

- `NativeGeometryAudit.json`: tre sorgenti controllati, nessuna faccia
  degenere, bordo aperto, parte invertita, UV fuori tavola, texture
  mancante o palette non opaca.
- `NativeModel.json`: Blockbench 5.2.2, riapertura nativa e nuova
  esportazione. Tolleranza sui vertici di un micrometro; differenza
  effettiva massima inferiore a 0,313 micrometri. Normali entro 1e-5
  (grandezza adimensionale), separatamente dalle coordinate.
- `ViewsFinal.log` e `PixelAudit.json`: 43 screenshot Game View,
  non uniformi e senza magenta da shader mancanti, 1920x1080 e
  1920x810 (21:9). Sette viste della citta, di cui due dalla camera
  di gioco alla riva, e 36 inquadrature A-F/focolari/pianta. Controllo
  esplicito della guglia dentro il viewport e ispezione visiva dei
  raccordi e del rilievo costiero corretto.
- `PhysicsVerified.log`: Play Mode passato, percorsi riva-case e
  entrambi i rami, andata/ritorno reali ai due focolari, Jonah al
  seguito, corsa, comandi camera sintetici da mouse/gamepad, pausa,
  ritorno dalla camera di regia, cinque spinte fisiche sui confini e
  apertura/richiusura del gregge con il flag originale in memoria.
- `RegressionVerified.xml`: 480/480 test EditMode mirati, nessun errore,
  skip o inconclusive. Include i quattro controlli nuovi su geometria,
  approdi, alberi e rilievo, oltre alle regressioni C1 gia selezionate.
  Non e una dichiarazione di successo dell'intera suite del progetto.
- `TransferAudit.json`: 504 file del pacchetto uguali alla copia di
  verifica; 56 file protetti di scene narrative, mappe, configurazione,
  dati geografici e meta del repository alberi rimasti identici.
  Originali artistici invariati. Nessun GUID duplicato nel controllo
  finale dei 4.061 meta di Assets.

I log intermedi restano come diagnosi, non come risultati conclusivi:
reimportazione dei materiali nell'ordine errato, LOD duplicato poi
eliminato, conteggio OBJ corretto per i pentagoni triangolati e una
sessione grafica temporanea chiusa. Le prove con esito positivo sono
quelle nominate sopra; nessuna modifica delle soglie per nascondere
superfici perse all'importazione.

Le prove grafiche usano una copia privata, Xvfb e software GL. L'audio
e disabilitato solo nel collaudo grafico e ripristinato successivamente.
Le prove fisiche senza acquisizione usano una texture 64x64 e disattivano
temporaneamente le ombre del sole; le 43 immagini sono invece acquisite
con le ombre di scena attive. Non e un benchmark prestazionale o audio.

## Prossimi Passaggi

Restano arrivo all'alba con logo, regia del panorama, scelta narrativa
della casa e raccordo della nuova scena alla campagna e a Sa domu.
Non dichiarare concluso il capitolo 1 su questo solo allestimento.
