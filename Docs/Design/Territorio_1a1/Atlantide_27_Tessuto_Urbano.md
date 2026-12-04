# Atlantide r27 - tessuto urbano e padiglioni della corte

3 dicembre 2026. Dopo la [rifinitura delle masse e dei bordi r26](Atlantide_26_Masse_Bordi.md), l'autore richiede un riempimento leggero della corte interna e la sostituzione delle abitazioni esterne con forme coerenti con l'artwork e con il design della città. Approvata la proposta di tre famiglie di edifici. **I prototipi e il loro montaggio restano da valutare artisticamente**: questo pacchetto non sostituisce la città nella campagna.

## Tre famiglie native

- `AtlantisTerracedPalazzo`: due volumi sfalsati, terrazze piane, pianta smussata, cornicioni continui, parapetti e finestre incassate nelle cornici. Nessun tetto a falde.
- `AtlantisCurvedHabitat`: corpo curvo, terrazza con parapetto continuo, facciate finestrate sui due lati e sottile fascia bronzo. Curvatura e coronamento riprendono gli anelli cittadini.
- `AtlantisCourtyardPavilion`: due ali laterali e una sala posteriore attorno a una corte aperta, pavimentazione verde-acqua, terrazze e portale ad arco con apertura reale e piedritti solidi.

La palette PNG è identica a r26. Pietra chiara, grigio-verde, verde-acqua e accenti bronzo contenuti; i vetri/rientri sono superfici opache, non finestre trasparenti su interni vuoti. Sono presenti anche facciate posteriori e laterali. Le forme sono un'interpretazione del linguaggio dell'artwork: gli edifici minori non hanno un progetto quotato nel riferimento.

Ogni prototipo è un file Blockbench autonomo, un OBJ/MTL e un prefab riutilizzabile. Le proporzioni del prototipo sono una base per un modello esterno visto a distanza: numero delle finestre e livelli non definiscono ancora interni navigabili o conteggi canonici di piani e abitanti.

## Anello esterno

Tutte le parti dei vecchi 113 gruppi residenziali rimasti in r26, inclusi tetti e balconi, sono omesse dalla sola candidata r27. I lotti originari vengono assegnati una sola volta a 69 complessi, unendo coppie adiacenti dove l'intervallo e le distanze dalle torri lo consentono. Nessun lotto viene perso o duplicato.

I complessi seguono le tre fasce circolari preesistenti. La trasformazione è applicata ai vertici, non con una pila di prefab rurali semplicemente ruotati: facciate, coperture e corti accompagnano la curva dell'anello. L'orientamento delle facce viene corretto per la trasformazione radiale. Dove una coppia non rispetta la distanza dalle torri basse si mantengono due complessi separati.

Ogni impronta rimane tra i bordi r26, con distacchi dalle dieci torri basse. Non cambiano il perimetro cittadino, gli anelli, i satelliti, i ponti o le posizioni delle guglie. Le 69 unità sono raggruppamenti grafici dei lotti esistenti, non nuovi quartieri con nomi o funzioni narrative già stabiliti.

## Corte interna

Cinque padiglioni bassi, derivati dalle stesse famiglie, a quota di base 126 m. Altezze da 110 a 135 m, subordinate alle nove torri principali. Due sono complessi con corte, due palazzetti a terrazze e uno un corpo curvo.

Le posizioni vengono cercate nelle zone libere, verificando le impronte delle geometrie esistenti fino alla quota superiore del padiglione più un margine. Si considera anche l'intersezione dei lati delle mesh con il piano di controllo: non basta selezionare i soli vertici bassi. È mantenuto un distacco di almeno 30 m dalle geometrie basse delle guglie e dei cristalli, e di 40 m fra i nuovi padiglioni.

Non vengono assegnati nuovi interni, NPC, negozi, missioni o accessi di campagna. Le nove guglie, i bordi r26 e i cristalli preesistenti conservano la stessa geometria.

## File e scena

- Cartella: `Assets/Art/Environment/Atlantis/UrbanStudy`.
- `Sources`: tre prototipi nativi e `AtlantisUrbanStudy.bbmodel`, città di confronto completa.
- `Exports`, `Textures/AtlantisUrbanPalette.png` e `Urban.json`: export, atlante e parametri dei 74 inserimenti.
- Prefab omonimi sotto `Assets/Prefabs/Environment/Atlantis`.
- Scena: `Assets/Scenes/Studies/AtlantisUrbanReview.unity`.
- Apertura: **DIVINIUM > Studies > Open Atlantis Urban Review**.

La scena mostra inizialmente una sola candidata attiva. `R26 reference` conserva il confronto precedente, disattivato; `Prototype stage` contiene i tre prefab di studio, anch'essi inizialmente disattivati. Stessa luce e camera per i confronti della città. Nessun servizio di salvataggio, collider o gameplay aggiunto ai prefab; la scena non è nei Build Settings.

Il modello completo contiene 8.085 solidi chiusi e 211.684 triangoli. Sono asset esterni di studio, non un benchmark o un progetto definitivo degli interni. I file nativi nuovi sono serializzati in JSON compatto, senza alterare i dati, per contenere le dimensioni delle sorgenti. Le versioni precedenti non vengono riformattate o eliminate.

## Verifiche

Evidenze: `/home/ivan-pc/.local/share/divinium-verification/atlantis-urban-20261203/evidence/`.

- `NativeModel.json`: quattro modelli creati/esportati e riaperti in Blockbench 5.2.4; scostamenti dopo riapertura inferiori a 0,0001 m.
- `Topology.json`: solidi chiusi e orientati, facce non degeneri, UV e texture assegnate, palette opaca identica a r26. Confrontate 5.361 parti originali geometricamente intatte; nessun vecchio tetto o balcone residenziale nella candidata. Verificati vertice per vertice gli inserimenti, la copertura esatta dei 113 lotti, i margini dai bordi e dalle torri e l'assenza di sovrapposizioni fra le nuove impronte.
- `EditMode.xml`: 55 test mirati superati, nessuno saltato. Prototipi metrici, materiali condivisi, bounds della città invariati, portale del cortile realmente aperto con piedritti solidi e pavimento, assegnazione dei lotti e separazione dalla campagna. I colliders delle prove vengono eliminati.
- `Visual.log` e `Images`: diciannove screenshot reali, tre coppie fronte/retro dei prototipi, corte dall'alto, tre modelli alla stessa scala, tre coppie prima/dopo del montaggio, pianta, retro con luce opposta e riva a 640x360, 1920x1080 e 3440x1440. Controlli pixel per immagini non vuote e shader mancanti, controllo dell'inquadratura dei prototipi e ispezione visiva.
- `Integration.json`: confronto con i 9.534 file della baseline e con gli asset verificati nella copia isolata; campagna, dialoghi, dati geografici, sorgenti precedenti, impostazioni e pacchetti conservati.

L'audit preliminare ha intercettato l'inversione dell'orientamento nella mappatura radiale: corretta prima dell'import Unity. Il parapetto curvo è una cornice continua supportata dal cornicione, non quattro elementi approssimativamente accostati. Verificati anche l'orientamento delle cornici delle finestre verso la corte e i prospetti posteriori. La ricerca delle posizioni usa soltanto impronte durante il vaglio delle candidate e crea le mesh dopo la scelta.

Audio disabilitato solo nel progetto isolato durante il collaudo grafico, poi ripristinato. La selezione non è l'intera suite del gioco; i due test storici delle Vene già descritti in r24 restano da aggiornare nel loro pacchetto. Nessuna approvazione artistica, prova audio, prestazione garantita o chiusura del capitolo dichiarati.

## Seguito

Valutazione dei tre modelli e della densità urbana; rifinitura di ponti e tre satelliti dove ancora necessaria; regia finale della riva e promozione nella campagna dopo la valutazione dell'insieme, senza vecchi volumi sovrapposti.
