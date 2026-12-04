# Atlantide r26 - masse delle torri e bordi concentrici

3 dicembre 2026. Dopo il [kit r25](Atlantide_25_Kit_Guglie.md), l'autore richiede torri più corpose, bordi degli anelli più spessi, pareti inclinate sull'anello interno e torri basse nel quartiere esterno. **Proposta di rifinitura da valutare artisticamente**, non sostituzione automatica del modello di campagna.

## Proporzioni e perimetri

- Nove torri principali allargate singolarmente: fattori orizzontali fra 1,30 e 1,60, con parametri distinti per larghezza e profondità. Fusti, spalle, diramazioni e basamenti seguono lo stesso allargamento locale per non separare gli innesti.
- Nessuna scala verticale: ogni quota dei vertici conserva l'altezza del modulo r25 e il suo ancoraggio geografico. T1 rimane a quota assoluta massima 2.424 m. Le sagome di partenza e la palette acquamarina sono conservate nei rispettivi file r25.
- Fondazioni, ingombro complessivo, disposizione concentrica, tre satelliti e ponti rimangono invariati. Il confronto dei bounds Unity verifica lo stesso volume esterno della città r23; non viene riscalato il territorio per far entrare le nuove masse.
- L'atlante PNG è identico a quello approvato in r25. La rifinitura non introduce trasparenza, nuovi colori o effetti luminosi.

I fattori dei singoli moduli sono in `Massing.json`, sotto `towers`. La sorgente r26 contiene le parti delle nove torri sotto i nomi T1-T9; non sovrascrive i nove prefab r25. Questo consente un confronto riproducibile con la proposta precedente.

## Bordi degli anelli

L'anello esterno mantiene il proprio raggio esterno di base. Lo spessore del corpo passa da 28 a 130 m, verso l'interno; la cornice superiore diventa una superficie in pietra larga circa 135 m. L'accento bronzo occupa soltanto una sottile striscia esterna, non tutto il piano superiore. Quote precedenti conservate: corpo da 24 a 134 m, cornice fino a 141, bordo fino a 143.

L'anello interno conserva il raggio esterno alla base. La sezione è trapezoidale: il lato esterno rientra di 60 m salendo da quota 126 a 226, mentre il lato interno si inclina nella direzione opposta; circa 212 m alla base e 97 m in sommità. La cornice arriva alla quota precedente di 234 m, con un sottile bordo fino a 236. La riduzione del raggio superiore è l'effetto della parete inclinata, non uno spostamento o un riscalamento dell'anello.

Le 80 serie di rientranze e cornici ad arco dell'anello interno sono adattate alla superficie inclinata, invece di restare sospese sul vecchio cilindro. Le facce deformate vengono triangolate prima dell'export. Le zone scure delle arcate restano rientranze decorative opache, non facce senza materiale o nuovi ingressi percorribili.

## Torri basse e spazi liberi

Dieci nuovi corpi O1-O10 nell'anello esterno, alti da 330 a 560 m sopra il piano urbano, con sagome larghe, sommità oblique e piedi in pietra. Sono più bassi delle nove torri centrali, distribuiti a intervalli irregolari e distanziati dagli assi dei collegamenti. Le loro impronte restano interamente fra i due bordi.

Per non sovrapporre i nuovi corpi alle case, nella sola variante r26 vengono omessi 67 dei 180 gruppi residenziali precedenti, insieme a tutti i loro tetti e balconi; le 113 unità rimanenti non vengono spostate. È una liberazione delle impronte, non il restyling definitivo del tessuto urbano o un nuovo numero canonico di abitanti.

I piccoli cristalli lungo la corte vengono arretrati rispetto al muro più spesso e allargati del 25% in pianta. Restano 18 dei 30 elementi originari: quelli che si sovrapporrebbero all'impronta dei basamenti principali vengono omessi. Non cambiano le nove posizioni principali.

## File e confronto

- Sorgente: `Assets/Art/Environment/Atlantis/MassingStudy/Sources/AtlantisMassingStudy.bbmodel`.
- Export OBJ/MTL, atlante e `Massing.json` nella stessa cartella, sotto `Exports` e `Textures`.
- Prefab: `Assets/Prefabs/Environment/Atlantis/AtlantisMassingStudy.prefab`.
- Scena: `Assets/Scenes/Studies/AtlantisMassingReview.unity`.
- Apertura: **DIVINIUM > Studies > Open Atlantis Massing Review**.

La scena mostra inizialmente una sola candidata attiva; il gruppo `R25 reference` è disattivato e permette il confronto con camera e luce comuni. La sorgente contiene 6.031 solidi chiusi, per 113.984 triangoli. Sono verificati tecnicamente, non un interno navigabile: nessun collider o sistema di gioco viene aggiunto al prefab. La scena non è nei Build Settings e non contiene servizi di salvataggio.

## Verifiche

Evidenze: `/home/ivan-pc/.local/share/divinium-verification/atlantis-mass-rings-20261203/evidence/`.

- `NativeModel.json`: apertura, export e riapertura con Blockbench 5.2.4; scostamento massimo dopo riapertura inferiore a 0,0001 m.
- `Topology.json`: solidi chiusi e orientati, facce non degeneri, UV e texture assegnate, palette opaca identica a r25, trasformazioni orizzontali controllate vertice per vertice, 4.753 parti originali geometricamente intatte. Controllate anche le impronte delle nuove torri e l'assenza di case residue nelle aree liberate.
- `EditMode.xml`: 48 test mirati superati, nessuno saltato. Le prove geometriche distinguono le cornici dalle superfici dei cortili, colpiscono il lato inclinato e verificano corpi solidi sulle dieci posizioni esterne. Confrontati anche i bounds del modello completo. I colliders di prova vengono eliminati.
- `Visual.log` e `Images`: tredici screenshot reali, tre coppie prima/dopo con camera condivisa, pianta, parete inclinata, torre esterna, retro con luce opposta e vista dalla riva a 640x360, 1920x1080 e 3440x1440. Controlli pixel per immagini non vuote e shader mancanti, più ispezione visiva.
- `Integration.json`: confronto con i 9.505 file della baseline e con gli asset verificati nella copia isolata; campagna, dialoghi, dati geografici, fonti precedenti, impostazioni e pacchetti conservati.

Il primo audit ha intercettato l'orientamento incoerente delle chiusure dei nuovi solidi anulari: corretto prima dell'export. La prova della pendenza usa un angolo appartenente alla discretizzazione del cerchio e lontano dalle arcate, per non confondere la corda del poligono con il raggio teorico o colpire una cornice decorativa. Un primo avvio dei test si è interrotto durante il reload senza produrre risultati; rilanciato con la stessa selezione fino all'XML completo.

Audio disabilitato solo nel progetto isolato per il collaudo grafico, poi ripristinato. La selezione non è l'intera suite del gioco; i due test storici delle Vene già descritti in r24 restano da aggiornare nel loro pacchetto. Nessuna approvazione artistica, prova audio, benchmark o chiusura del capitolo dichiarati.

## Seguito

Valutazione delle proporzioni e dei bordi; poi rifinitura di ponti, tre satelliti e tessuto urbano. Regia finale della riva e sostituzione nella campagna dopo la valutazione dell'insieme, senza doppioni e senza promuovere automaticamente le inquadrature di studio a montaggio narrativo.
