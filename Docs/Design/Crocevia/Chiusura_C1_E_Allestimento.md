# Crocevia - chiusura C1 e allestimento

Aggiornamento del 27 novembre 2026. Le decisioni di ambito seguenti
sono approvate dall'autore, inclusa la disposizione dei boschi e dei
focolari in `Boschi_Radure_01.json`. Bosco, focolari e confine esplorabile
sono ora montati nella scena di studio Unity. Risultati e limiti del
collaudo sono in `Allestimento_C1_2026_11_27.md`; il raccordo alla
campagna resta un passaggio separato.

## Decisioni confermate

- Obiettivo: chiudere funzionalmente il crocevia per la consegna del
  capitolo 1, non preparare adesso le attivita del capitolo 2.
- Mantenere gregge verso Salinas de Putzu Idu e strada chiusa verso
  Maimoni. Stesse motivazioni, dialoghi/condizioni e sblocchi esistenti;
  adattare solo il raccordo al nuovo ambiente.
- Alberi proporzionati a Kaelo e Jonah, boschetti e radure. La vegetazione
  puo discostarsi da quella reale del Sinis; costa, stagno e ancoraggi
  non vengono spostati. Eliminare gli alberi in miniatura usati come arbusti.
- Copertura delle visuali con l'allestimento boschivo, non affidata alla
  nebbia. La continuazione geografica esterna rimane una protezione
  contro i tagli della geometria, non una nuova area esplorabile.
- Ammessi pochi focolari/resti di accampamenti abbandonati, esclusivamente
  scenografici. Si propongono due schiarite; fuochi spenti, senza fumo,
  luce attiva o elementi che promettano interazioni inesistenti.
- Jonah segue Kaelo tramite il sistema gia esistente, da raccordare
  alla nuova scena. Non creare un secondo follower o duplicare il suo
  NPC; non reintrodurre i passi audio dei compagni.

## Proposta di pianta

V1 a nord-ovest delle case; V2 a nord del raccordo riva-crocevia; V3 ai
lati della direzione Maimoni; V4 sulla terraferma oltre Cabras, dietro
Atlantide, solo come quinta lontana. Confini irregolari e alberi anche
fuori dal vecchio rettangolo tecnico dello studio.

Preservare radure di riva, incrocio e case; sentieri, accessi, sosta
per i dialoghi e cono visivo di Atlantide liberi. Le masse della pianta
non equivalgono a piantumazioni complete: acqua e fasce di rispetto
vanno escluse, senza inventare passaggi sopra le zone umide.

Dimensioni di lavoro proposte: alberi 6-10 m, alcuni 12-14 m; non
applicare la compressione geografica 1:40 all'altezza dei modelli.
Verificare proporzioni con i due sprite e camera di gioco. Riservare
circa 8 m tra asse del sentiero e centri dei tronchi nella prima
disposizione, adattando le chiome senza occultare il personaggio.
Numero e densita effettivi dipendono dalla prova e dai LOD, non da un
conteggio obbligatorio imposto dalla pianta.

I due focolari proposti sono a (-55, 54) e (-10, -31) nelle coordinate
X/Z dello studio. Controllata una schiarita di raggio 5 m sul terreno
esistente: entrambi sono su terreno asciutto, non nello stagno o nelle
zone umide. Le posizioni esatte degli alberi restano da verificare in
camera dopo l'approvazione delle masse.

## Ordine e criterio di chiusura

1. Masse boschive, radure e due focolari approvati. Raccordare il
   perimetro proposto alle collisioni effettive durante il montaggio.
2. Sostituire le miniature nella stessa scena, senza sovrapporre un nuovo
   allestimento al vecchio. Modelli canonici riutilizzabili; arbusti con
   forma propria soltanto dove servono. Curare camera, collisioni e percorsi.
3. Provare Kaelo e Jonah insieme: cammino/corsa/arresto, curve e ostacoli,
   sosta nei dialoghi e rientro dopo regia/caricamento; nessun doppione.
4. Raccordare alla campagna arrivo dalla riva, blocchi dei due percorsi,
   avvistamento e scelta narrativa della casa, accesso a Sa domu e ritorno.
   Le tre bocche delle Vene portano alla stessa riva. Arrivo all'alba,
   logo e modello definitivo di Atlantide restano parti da completare,
   non automaticamente risolte dal bosco.
5. Verificare progressione, save/load, transizioni, collisioni, audio
   necessario e viste normali/ultrawide. Solo allora dichiarare il
   crocevia funzionalmente chiuso per C1; non confondere il solo studio
   grafico con il completamento della zona di campagna.

Nuovi mostri, incontri, missioni secondarie, indagini e funzioni degli
accampamenti restano fuori da questo pacchetto. Si potranno valutare
durante il capitolo 2 senza anticiparne ora contenuti o sblocchi.
La pianificazione originaria e stata applicata al solo studio Unity;
non ha sostituito le scene narrative della campagna.

## Limiti percorribili e Atlantide

Il verde della pianta non equivale a terreno interamente esplorabile.
Il nuovo perimetro include riva, raccordo, case, i due rami e le schiarite
dei focolari, ma va intersecato con la terra asciutta. Mare, stagno,
zone umide e V4 oltre Cabras sono fondale non percorribile. Anche i
boschi vicini possono proseguire oltre il confine senza aggiungere
spazio giocabile. Il tratto subacqueo narrativo di arrivo non abilita
il nuoto nell'esplorazione libera.

Il confine irregolare e stato montato con rocce fisiche e collisioni
continue, conservando le barriere anticaduta alle rive e il rettangolo
esterno di sicurezza (`BuildBanks`). La protezione non dipende dalle
foglie trasparenti o dalla sola densita visiva.
Evitare muri invisibili arbitrari attraverso radure apparentemente
aperte. Gregge e strada chiusa devono chiudere tutta la sezione
accessibile, senza aggiramenti laterali, conservando flag e dialoghi.
Collaudare anche l'aggiramento dei tronchi e il ritorno del follower,
non soltanto il movimento sull'asse dei sentieri.

Riferimenti ritrovati e ispezionati:

- `Divinium Shardana Map.png`, 2752x1536, nella cartella autoriale
  `Documenti/UNIVERSITÀ/DIVINIUM SHARDANA` del disco esterno.
- `Divinium Shardana Main Menu Background.jpg`, 5504x3072, stessa
  cartella. Utile per silhouette e vista a distanza, non per misure.

La carta originale mostra nucleo centrale, guglie alte, anelli
satelliti e ponti. E un'illustrazione prospettica: non ricavare metri
certificati, percentuali dello stagno o una nuova posizione geografica
misurando direttamente i pixel. Usarla come riferimento per un modello
3D riutilizzabile, non come piano fotografico in scena. Verificare
ingombro, distanza dalla riva, superficie d'acqua residua e gerarchia
delle torri in un confronto volumetrico prima del dettaglio.

Aggiornamento 28 novembre: il segnaposto `BuildCityMass` e stato
sostituito dal prefab condiviso `AtlantisLandmark`, con guglie, anelli
e ponti derivati dall'artwork. Dettagli e verifiche sono in
`Atlantide_E_Quinte_2026_11_28.md`. Rimangono lo stesso ancoraggio e
la funzione di fondale non raggiungibile; non e una ricostruzione
metrica reale o il kit della citta percorribile. Nessun originale
artistico modificato o sostituito.
