# Atlantide r25 - palette e kit delle guglie

3 dicembre 2026. Pacchetto successivo allo [studio r24](Atlantide_24_Studio_Guglia.md). L'autore considera la nuova forma dominante più vicina all'artwork e richiede colori simili al precedente modello r23. Realizzato un kit di nove moduli esterni: **la valutazione artistica delle otto nuove varianti rimane aperta**, distinta dai controlli tecnici. Non è il rifacimento concluso di tutta Atlantide.

## Colori e forma conservata

Il kit riutilizza esattamente il PNG dell'atlante r23, non una palette soltanto approssimativa. Cambiano le assegnazioni delle facce: acquamarina e verde giada sulle superfici principali dei cristalli, tonalità più profonde sui lati in ombra; avorio e grigio-verde sui basamenti. Le radici possono conservare piccoli piani chiari. La texture resta interamente opaca.

La geometria di T1 è identica, elemento per elemento, al file nativo r24. Il vecchio studio avorio rimane conservato per il confronto: il nuovo aspetto si trova nel prefab `AtlantisSpireT1`, non in una sovrascrittura della sorgente r24.

## Famiglia dei moduli

Le sigle corrispondono alle nove posizioni preesistenti di `ScaleStudy.json`; i nomi sotto sono descrizioni tecniche, non nuove funzioni narrative degli edifici.

| Modulo | Sagoma |
| --- | --- |
| T1 | Dominante con spalla sfaccettata e ramo laterale ascendente, geometria r24 conservata |
| T2 | Fusto alto quasi parallelo e sostegno discendente ad arco, con apertura reale |
| T3 | Lama sottile verticale, corona obliqua allungata e radice decentrata |
| T4 | Cristallo intermedio a spalla larga e contrafforti bassi |
| T5 | Corona obliqua a vela su fusto stretto |
| T6 | Lama bassa con punta inclinata e raccordo laterale |
| T7 | Sommità bifida con due punte di altezza diversa, collegate al corpo |
| T8 | Arco rivolto nel verso opposto, fusto e corona con proporzioni proprie |
| T9 | Corpo basso e largo, massa superiore sfaccettata |

Le forme riprendono il linguaggio dell'artwork originale, senza pretendere che esso fornisca piante o sezioni esatte per ciascuna torre. Le parti coperte nell'immagine richiedono un'interpretazione. Non sono nove copie riscalate della guglia dominante.

Altezze, ancoraggi e orientamento di montaggio restano quelli dello studio geografico, con un metro per unità. T1 rimane alta 2.400 m; il montaggio a quota 24 mantiene la cima assoluta a 2.424. L'ingombro complessivo della città, gli anelli, i satelliti e i ponti non vengono spostati. Il basamento di T8 è stato allargato localmente per sostenere interamente il piede dell'arco, senza modificare il suo ancoraggio.

## Asset e montaggio di studio

- Cartella: `Assets/Art/Environment/Atlantis/SpireKit`.
- Nove sorgenti native `Sources/AtlantisSpireT1.bbmodel` fino a `AtlantisSpireT9.bbmodel`, con export OBJ/MTL e un solo atlante condiviso.
- Nove prefab omonimi sotto `Assets/Prefabs/Environment/Atlantis`, più `AtlantisSpireCourt.prefab` con le posizioni approvate.
- Scena: `Assets/Scenes/Studies/AtlantisSpireKitReview.unity`.
- Apertura: **DIVINIUM > Studies > Open Atlantis Spire Kit**.

La scena mostra i nove moduli sulla città esistente. Per evitare doppioni, `AtlantisSpireReviewShell.bbmodel` deriva dal file r23 rimuovendo soltanto le 45 parti delle vecchie nove torri. I restanti 6.393 elementi sono confrontati con la sorgente originale: stessa geometria, senza ricostruire anelli, periferia o satelliti. Questo file derivato serve al confronto, non sostituisce il modello della campagna.

Le nuove guglie contano complessivamente 1.496 triangoli. Sono solidi chiusi con giunzioni strutturali sovrapposte, non una singola mesh CSG né edifici già percorribili. I prefab non aggiungono colliders o gameplay. La scena non contiene servizi di salvataggio, non è nei Build Settings e non cambia la regia della riva: le inquadrature della città e dell'acqua sono di prova.

## Verifiche e limiti

Evidenze durevoli: `/home/ivan-pc/.local/share/divinium-verification/atlantis-spires-20261203/evidence/`.

- `NativeModel.json`: nove moduli e copia della struttura urbana creati/esportati e riaperti in Blockbench 5.2.4; topologia e coordinate conservate entro 0,0001 m dopo riapertura.
- `Topology.json`: solidi chiusi e orientati, nessuna faccia degenerata o senza UV/texture, palette opaca identica a r23, geometria T1 invariata, ancoraggi e altezze conservati. I piedi dei due archi ricadono nell'impronta del rispettivo basamento.
- `EditMode.xml` e `TestSelection.json`: 44 test mirati superati, nessuno saltato; nove prefab, ancoraggi, palette condivisa, aperture e sostegni degli archi, assenza delle vecchie torri, separazione dalla campagna; conservata la selezione di regressione r24. Non è l'intera suite del gioco.
- `Visual.log` e `Images`: 29 viste renderizzate; confronto avorio/acquamarina con stessa camera e luce; nove coppie fronte/retro; viste a tre quarti di T2/T7/T8; allineamento a scala comune; montaggio nella città e tre risoluzioni della vista dalla riva. Controlli pixel e inquadrature, più ispezione visiva.
- `Integration.json`: confronto con i 9.386 file della baseline e con gli asset verificati nella copia isolata; nessun cambiamento a campagna, dialoghi, dati geografici, vecchi modelli, impostazioni o pacchetti.

Esito del trasferimento: un solo file preesistente modificato (il dispatch del collaudo Editor), 119 asset e metadati aggiunti, nessun file rimosso o nuovo GUID duplicato. Le tavole `Confronto_Palette.png`, `Guglie_T1_T9_Etichettate.png` e `Controllo_Retro.png` affiancano o etichettano le catture reali: nessun ritocco generativo delle forme, dei colori o dell'illuminazione.

Unity importa l'OBJ della vecchia città come una sola mesh, quindi non è corretto rimuovere i vecchi elementi cercando i nomi dei nodi Unity: la separazione viene effettuata nella sorgente nativa derivata e verificata prima dell'import. Il primo controllo visivo ha rilevato un piede di T8 troppo esterno: corretto il basamento e aggiunta una verifica geometrica specifica per entrambi gli archi.

I due test storici delle Vene che presumevano un'unica uscita, già documentati in r24, rimangono fuori da questa selezione e da questo pacchetto grafico. Non sono stati modificati per far risultare verde l'intera suite. Audio disabilitato solo nel progetto isolato durante il collaudo grafico e poi ripristinato; nessun ascolto o benchmark dichiarato.

## Prossimo pacchetto

Valutazione artistica del kit; poi profili e dettagli di anelli, mura e ponti, tre satelliti e tessuto urbano. Sostituzione nella campagna e regia definitiva della riva soltanto dopo la revisione dell'insieme. Nessun nuovo interno, capitolo, dialogo o funzione narrativa viene anticipato qui.
