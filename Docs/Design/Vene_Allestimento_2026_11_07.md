# Vene - Ricostruzione sulla pianta approvata

Pacchetto integrato, 7 novembre 2026. Fonte: pianta, copione e kit approvati
nel blocco precedente. Questo documento distingue realizzazione e verifiche
tecniche dall'approvazione artistica dell'autore.

## Contenuto

- Nuovo dungeon attorno al Grande Collettore, alle quote 0, -1,5 e -3 metri.
  I cammini sono banchine, rampe e scale; niente salto o nuoto obbligatori.
- Sei settori, anello colonia/blob, deposito asciutto, Sfogo, affaccio cieco,
  ritorno azionabile dal lato Galleria, tre presidi e Diga separata dalla soglia.
- Riutilizzo dei tre presidi e dei tre nuovi incontri verificati. Bauli veri
  per B1/B2/B3 e modello di baule infestato per B4. Nessuna duplicazione dell'elite.
- Dialoghi standard, cinque scelte espressive convergenti, versi degli slime,
  reclutamento durevole e unico Jonah al seguito. Conferme operative separate.
- Colonia con quest senza premi aggiuntivi, cure esplicite dopo liberazione
  del canale e variante blob-prima che evita il confronto con gli slime.
- Scenario di combattimento 3D con otto posizioni, stessa famiglia architettonica
  delle Vene e sistema di camera/presentazione riutilizzato dall'Arena.

## Modelli e acqua

Quattordici nuovi moduli Blockbench e tre riutilizzati. Ogni modello ha un solo
file `.bbmodel` canonico in `Assets/Art/Environment/Chapter01/Veins/Sources`;
gli OBJ sono esportazioni, non varianti alternative. Il generatore riesporta
una sorgente esistente senza rigenerarla o cancellare modifiche manuali.
Texture di pietra scura/muschio/bronzo condivisa con il kit precedente.
Le superfici degli archi sono verificate tramite riapertura/esportazione native.

Acqua: [Interactive Stylized Water](https://github.com/mozankatip/InteractiveStylizedWater),
commit `85773650d2121ab264ac96af3f704071041a672e`, Mert Ozan Katipoglu, MIT.
Importati solo shader, due subgraph e materiale di riferimento; nessuna scena,
ProjectSettings, camera d'interazione o dipendenza post-processing dell'esempio.
Licenza e README originali conservati. Materiale delle Vene separato e calibrato
per vasche sotterranee; depth/opaque texture richieste sulla camera di scena.
Il riferimento e aggiunto ai crediti esistenti, senza nuove pagine di licenza.
`StylizedWaterEnvironment` fornisce i valori globali neutri che la camera di
interazione dell'esempio normalmente inizializza: evita il divisore nullo,
senza sostituire un backend gia attivo. Non sono introdotti nuoto o ripples
generati da una camera aggiuntiva. Argini e fondo chiudono i canali del fondale
anche nelle viste oblique di combattimento.
La licenza completa e anche in `Assets/StreamingAssets/ThirdParty`, per essere
distribuita con il player, non solo conservata nel repository.

## Salvataggi e ambito

ID di impianti, presidi e raccolte conservati. La migrazione di layout precede
il ripristino del giocatore: salva una versione del layout, converte vecchie
posizioni/checkpoint in punti sicuri secondo i progressi realmente posseduti e
non concede EXP, oggetti, vittorie o impianti. I nuovi arrivi nominati hanno
precedenza. Le posizioni del nuovo layout non vengono convertite nuovamente.
Il vecchio strato di nebbia resta nel save, senza proiettarlo sulla geometria
incompatibile della nuova area. Calibrazione aggiornata del puntatore mondiale.

Raccordo esterno, panorama/logo, crocevia e accesso a Sa domu conservati e
traslati insieme; nessuna riscrittura editoriale di quei blocchi in questo
pacchetto. Non e la chiusura artistica del Capitolo 1. Sprite di guardie,
creature e busti mancanti restano esplicitamente provvisori.

## Verifiche

Compilazione Editor e **1394/1394 test Edit Mode**, senza test saltati, inclusi
migrazione, collisioni delle pareti ribassate, ricerca di interazioni in scene
dense, recupero del follower su terreno sicuro e apertura del coperchio.

Play Mode nella copia isolata:
- percorso completo post-Ordalia: tutti i sei incontri, quattro bauli, colonia
  e cure native, Sostenere, scorciatoia, Diga, ritorno a ingresso/Sfogo/deposito/
  nicchia, soglia, panorama/logo e premio unico;
- variante blob-prima attraverso l'anello nord: nessun combattimento con gli
  slime, quest completata e cure, quindi salvataggio e caricamento;
- intero percorso minimo da Nuova partita alla conclusione C1, preservando la
  cura totale post-Ordalia e senza visitare i facoltativi;
- nuovo processo Unity: Load dal menu del capitolo completato, nessun replay
  o premio duplicato, stato persistente e limite del prototipo sicuro.

Tastiera virtuale per movimento/corsa/Interagisci e comandi dell'interfaccia
di combattimento; non input da controller fisico. Nessuna vittoria, HP o flag
di progressione forzati durante la traversata. Le fixture post-Ordalia sono
distinte dalla prova integrale iniziata tramite Nuova partita.

Anteprime GPU di sette settori e fondale 1v1/2v2/4v4 in 1920x1080, 640x480 e
2560x1080; queste immagini Editor non equivalgono a un collaudo manuale di
tutti i layout o a un benchmark. Screenshot HUD anche durante il combattimento
reale del percorso. L'approvazione artistica resta dell'autore. Non eseguiti
build standalone o test hardware mouse/controller in questo pacchetto.

L'audit locale e in
`~/.cache/divinium-verification/veins-dungeon-GdOoCz`.
Il progetto personale non viene usato per eseguire scritture di test.
