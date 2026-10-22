# Celle e corridoio comune - pietra scura

Direzione scelta dall'autore il 6 ottobre 2026: pietra scura per Celle e Vene,
con muschio verde localizzato per le Vene. E una revisione artistica rispetto
alla pietra pallida descritta nella Location Bible IT v1.6; non estenderla
automaticamente all'intera Atlantide. I documenti esterni non sono riscritti.

## Kit modificabile

Set creato/esportato/riaperto nell'app Blockbench 5.2.1 con codec nativi:
pareti da 4/2m, portale, angolo, pavimenti 4x4/4x2m e grata bronzea. Sorgenti
in `Sources/*.bbmodel`, OBJ/MTL in `Exports`, atlas incorporati nei sorgenti.
Scala Blockbench 16 unita/metri, esportazione 16, densita 32 pixel/metro.
Le pareti sono alte 3.25m per raccordarsi al greybox esistente. Apertura del
portale 3.2x2.7m. Il 21 ottobre la grata canonica `CellsGate2.bbmodel` e stata
aggiornata in Blockbench 5.2.2 a 3.2x2.7m, con nove barre, senza creare copie
versionate del modello. Il collider chiude l'intera apertura: i varchi fra
le barre non sono passaggi praticabili.

`CellsPalette.png` usa pietra scura e bronzo; `VeinsMossPalette.png` aggiunge
macchie verdi alla pietra, non copre il bronzo. Materiali Point, niente mipmap
o compressione; pavimento leggermente piu leggibile delle pareti. La variante
muschio e disponibile per la futura vestizione delle Vene, non gia applicata
al loro percorso giocabile. Confronto nella scena artistica separata
`Assets/Scenes/Art/Chapter01_DarkStonePreview.unity`, fuori dalla build:
pietra Celle a sinistra, variante Vene a destra, Kaelo/Jonah originali al centro.

## Allestimento del 21 ottobre 2026

Solo `Chapter01_Cells.unity`: `Cells Three Room Layout` sotto il gruppo
`Cells Visual Dressing` / `Cells Greybox`. Tre celle affiancate, modulo di
4x6m ciascuna, e corridoio comune di 12x4m. Kaelo nella cella sinistra,
vicino anonimo oltre la parete destra. Altre celle vuote e non esplorabili;
tre guardie nel corridoio con manichino temporaneo e capsule solide sul
carrier, distinte dal figlio visuale. Nessuna identita di Jonah anticipata.

Rimossi vecchi pavimento, pareti, divisorio, barre e linea luminosa del
greybox; ora i collider dei moduli sono gli unici proprietari della
collisione architettonica. I trigger/ID di ispezioni, Peso e porta sono
conservati e ricollocati; l'immagine del Peso rimane collegata al suo stato
di raccolta. Letto e deposito sono solidi, oggetti piccoli decorativi senza
ostacoli artificiali. Le partizioni sono continue fino al retro.

Otto prop nuovi, sorgenti unici in `Sources`: `CellsBed`, `CellsBowl`,
`CellsChains`, `CellsDeposit`, `CellsWeight`, `CellsWallLamp`,
`CellsInscriptions`, `CellsCorridorDoor`. Creati e riaperti in Blockbench 5.2.2, esportati con codec
OBJ/MTL nativo, confronto round-trip a tolleranza numerica 1e-9.
`CellsPropsPalette.png` originale: sei settori pietra/bronzo/legno/tessuto/
ceramica/luce opaca; densita 32px/m anche sui prop. Nessun sangue, tortura,
simbolo narrativo rivelatore o ornamento della Spirale.

Quattro lampade e luci locali, luce generale contenuta. Su richiesta
dell'autore, camera interna fissa sulla parete ai piedi del letto, rivolta
verso la grata, non vista dall'alto dell'intero blocco. Profilo autonomo
`CellsCamera.asset`, senza modificare il profilo globale. Il punto di
montaggio e nella parete posteriore: l'avvicinamento automatico della camera
inseguente e disattivato solo per questa camera fissa, non nel resto del gioco.
Una porta chiusa legno/bronzo in un portale all'estremita destra del
corridoio completa l'architettura, fuori dalla visuale della cella di Kaelo.
Non introduce trigger di uscita, nuovi requisiti o un'altra zona esplorabile.
`ScenePlayerPlacementBounds` riposiziona solo i vecchi arrivi fuori area o
in collisione con i nuovi arredi; non modifica flag, inventario o Peso.
La musica dedicata e nel gruppo Music e attende il completamento del prologo.

Il builder attuale `DIVINIUM > Art > Arrange Cells And Shared Corridor`
installa il layout una volta e poi conserva le modifiche Inspector.
Il vecchio `Dress First Cells Room` e soltanto lo strumento del rivestimento
storico; non rigenerare il builder completo C1. Generazione iniziale del kit:
`Tools/Art/create-c1-blockbench-pilot.cjs --cells-kit`, con la stessa sessione
Blockbench isolata e dipendenze Node del pilot. Non sovrascrivere i sorgenti
artistici editati manualmente con `--replace-pilot`.

Prop: `Tools/Art/create-cells-props.cjs --launch`; rifiuta la rigenerazione
implicita dei sorgenti gia presenti. `--export-existing` riesporta gli stessi
sorgenti, `--fit-gate` adatta solo il portone originario riconosciuto.
`--refresh-palette` e una migrazione esplicita del solo atlas/UV dei prop:
non usarla sulle revisioni artistiche manuali senza prima confrontarle.
Le sessioni native usano un profilo isolato e vengono chiuse al termine.
Per rifinire un oggetto, modificare il suo `.bbmodel` e riesportare sugli
stessi percorsi; non creare v02/v03. Aggiornare esplicitamente i collider
di letto/deposito se se ne cambiano gli ingombri.

Resa ambientale ancora da approvare in partita. Sprite definitivi delle
guardie e SFX di acqua/folla/passaggi restano da produrre: il manichino non
e un asset finale, ne la nuova scena completa artisticamente tutto il C1.

## Rendering locale - 22 ottobre 2026

Quattro faretti orientati dalle lampade verso il basso/interno sostituiscono
le quattro point light con ombre: una mappa da 128px ciascuno, filtro Low,
quattro facce configurate invece di 24. Atlas da 512px senza ulteriori
riduzioni segnalate da URP. Un riempimento locale senza ombre mantiene
leggibile la stanza; la direzionale interna non genera cascades. Non e
un bake ne una misura di miglioramento FPS.

`DIVINIUM > Art > Optimize Cells Rendering` applica la conversione una volta:
successive regolazioni Inspector di colore, intensita e cono dei faretti
rimangono intatte. I personaggi usano ora `WorldSprite.mat`, che riceve luci
e ombre 3D, e `CharacterGroundShadow` per il contatto coi piedi, senza nuove
shadow map. Probe per-oggetto non necessarie, PNG, palette, import e
animazioni originali invariati; dettagli nella guida del cast.
Il builder del layout installa le stesse impostazioni sulle nuove scene,
senza ricostruire questa quando il layout e gia presente.

Verificati 357 test EditMode, percorsi Play Mode normale/minimo fino
all'Arena, save/load, animazioni e resa a 1080p, 640x480 e ultrawide nella
copia isolata. Dettagli e limiti in `Docs/Production/Nota_Operativa.md`.

## Personaggi

Kaelo e il riferimento stilistico approvato. Criteri e riscontro sui sei
pacchetti in `Assets/Art/Characters/OverworldStyleGuide.md`. Nessuno sprite
originale e stato ridisegnato o riscalato durante questo intervento.
