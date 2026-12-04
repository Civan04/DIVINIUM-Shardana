# Mari Ermi: montaggio sulla pianta approvata

30 novembre 2026. Primo pacchetto della scaletta approvata dopo le varianti
abbandonate: sostituzione pulita delle cinque case precedenti nella stessa
`Assets/Scenes/Studies/TerritoryScaleStudy.unity`. Non e una seconda copia
del villaggio sovrapposta alla prima e non sostituisce ancora la campagna.

## Edifici e scala

Dodici abitazioni H1-H12 e tre strutture pubbliche CC, ME, DP, usando
esclusivamente i sette prefab abbandonati gia approvati. Posizioni, lotti,
orientamenti e distanze riprendono `Mari_Ermi_12.json`; unita metrica 1:1.
Yaw Unity pari a bearing meno 180 gradi, con fronte originale verso -Z.
La scala delle radici rimane positiva e unitaria; la correzione di export
rimane confinata al figlio grafico gia presente nel prefab.

H1 e la sola candidata narrativa gia prevista, non una casa scelta
automaticamente. Gli edifici sono tutti abbandonati: mercato e deposito
non diventano servizi e le porte non introducono nuovi interni.

## Terreno e percorribilita

`VillageAssembly.json` deriva dalla pianta approvata, dal manifest dei
modelli e dal precedente allestimento r11; conserva gli hash dei quattro
input. Nessuna modifica a `ScaleStudy.json`, `Dressing.json`, sorgenti
Blockbench, export, palette o prefab approvati.

Un ritaglio locale da 160 x 136 m, passo 0,5 m, sostituisce le facce della
piastrella a passo 4 m: 87.633 vertici, senza una seconda superficie
sovrapposta. Piazzole piane sotto tutte le fondamenta e raccordi morbidi
al terreno esistente. Il perimetro coincide con la precedente superficie.

Otto vie curve, quindici accessi e piazza centrale dipinti sul terreno
tramite una maschera metrica da 2304 x 1536 pixel, 0,5 m/pixel. Rimangono
l'approccio e i due rami verso il bivio alle coordinate esistenti. La
maschera evita il limite precedente di 32 segmenti nello shader; non usa
superfici sospese. I limiti metrici sono proprieta serializzate del
materiale, mantenute anche riaprendo la scena.

Sette mesh di collisione statiche condivise, derivate dalle geometrie
approvate e ricostruite dal builder: pali e banchi del mercato, muri bassi,
porte chiuse e detriti conservano i propri ingombri. Non sono grandi box
rettangolari che tappano i porticati. Volumi separati solo-camera per le
coperture ancora presenti. Nessun nuovo collider sul cespuglio scartato.

Rimossi solo gli ingombri del vecchio allestimento che invadono i nuovi
lotti, le vie e gli ingressi: 64 ciuffi d'erba e nove travi. Il cespuglio
multi-fusto rifiutato non viene piu istanziato; la nuova forma vegetale
rimane da concordare. Nessun aumento della densita di erbe o boschi in
questo pacchetto. Conservati gregge, strada chiusa, riva isolata e scarichi
sull'anello esterno di Atlantide, non sulla riva.

## Verifica e prossimi pacchetti

Evidenze fuori dalla cache del browser:
`/home/ivan-pc/.local/share/divinium-verification/mari-ermi-assembly-20261130/evidence/`.
Controlli geometrici della nuova base, regressioni della pianta e dei
modelli, test Unity e catture Play Mode nella copia isolata. Il documento
della pianta r12 mantiene il payload storico originale; il suo vecchio
campo `status` non descrive lo stato corrente della scena r15.

Esiti finali:

- `AssemblyGeometry.json`: 33/33, comprese piazzole, raccordi, tutti gli
  otto sentieri curvi e le quindici associazioni alle varianti approvate.
  Errore massimo delle fondamenta sotto 1 mm; pendenza massima degli
  accessi circa 0,262. Il bordo della nuova superficie coincide con r11.
- `PlanGeometry.json`: 15/15 sulla pianta congelata; `NativeGeometry.json`:
  43/43 sui sette modelli; `DressingRegression.json`: 17/17 sulla base r11.
- `EditModeVerified.xml`: 23/23 su territorio, allestimento, villaggio e
  camera open-zone. Compresi i raggi contro le porte chiuse, il verso
  positivo delle mesh di collisione e le 31 mesh urbane chiuse precedenti.
- `UnityPlayModeFinalVerified.log`: 246 campioni di percorso liberi,
  camminata dall'arrivo al deposito, Jonah al seguito e attraversamento
  longitudinale del mercato dietro i banchi. Le collisioni dei banchi
  rimangono attive: non si cammina attraverso i tavoli.
- 42 catture, viste a 1920x1080, 3440x1440 e 640x360, nessuna superficie
  magenta o segnaposto shader persistente. Visibilita dei sentieri provata
  anche oscurando la sola maschera: 193.322 pixel centrali differenti.
  L'erba cambia 9.171 pixel nel confronto acceso/spento. La verifica
  isolata delle ombre usa temporaneamente un sole a 35 gradi, poi
  ripristina l'alba a 3 gradi: 143.812 pixel differenti, senza modificare
  la luce salvata o gli asset della pipeline condivisa.
- `IntegrationIntegrity.json`: confronto con i 9.084 file iniziali,
  verifica dei file trasferiti, input approvati e nuovi GUID.

Scena apribile dal menu `DIVINIUM > Studies > Open 1 to 1 Territory Scale Study`;
in Play Mode, F3 mostra il villaggio (F2 riva, F1 vista regionale).
Non eseguite una partita completa della campagna o una profilazione delle
prestazioni su hardware differenti. Rimane la nota eccezione dell'indice
di ricerca dell'Editor all'avvio, distinta dagli errori di gameplay; il
verificatore la gestisce senza ignorare altre eccezioni.

Restano separati i pacchetti di cortili, recinti e spazi di lavoro;
vegetazione, spiagge, palette, nebbia progressiva e rifinitura artistica
dei sentieri; regia e integrazione narrativa definitiva. Nessun nuovo
focolare, monumento o fontana nella piazza e nessun collegamento pedonale
alla riva narrativa. Nessun cambiamento ai Build Settings o ai salvataggi.
