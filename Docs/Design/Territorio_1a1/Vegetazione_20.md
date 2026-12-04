# Vegetazione r20 - disposizione approvata

2 dicembre 2026. Disposizione approvata dall'autore, che rimanda esplicitamente l'implementazione dei boschi dei percorsi futuri. Le masse gia montate attorno al territorio esplorabile del capitolo 1 sono conservate e riutilizzate nell'integrazione narrativa r21. Questa tavola non aggiunge alberi, percorsi, acque o collisioni e non sostituisce la costa r19 verificata. L'approvazione della direzione non equivale al montaggio di tutti i nuovi poligoni r20.

## Tre scale

- Villaggio: edifici e vie della r12/r15, cespugli e palizzata approvati della r18. La radura R1 protegge piazza, porte, corti e orti; erba e cespugli occupano soprattutto i margini abbandonati.
- Mari Ermi e bivio: B1 e B2 articolano i due fronti costieri gia montati; B3 propone un raccordo piu organico sul margine interno. R2 mantiene uno slargo leggibile al bivio; R3 conserva la piccola spiaggia accessibile. L'accesso al mare, gregge e strada chiusa rimangono invariati.
- Territorio: F1 verso Salinas, F2 verso Maimoni, F3 sul margine interno di Mari Ermi, F4 nel settore settentrionale e F5 nell'entroterra orientale. Sono ingombri indicativi approvati come direzione, rinviati ai rispettivi capitoli: non nuove zone esplorabili o ostacoli installati.

La pianta distingue il bosco presente dalle sagome proposte. Il primo e aggregato dalle posizioni effettive di 15.381 alberi nella scena di studio r19; i contorni a celle sono un'informazione diagnostica del montaggio attuale, non un nuovo bordo da costruire. I nuovi fronti vengono arrotondati prima del ritaglio contro acqua, strade e spazi aperti.

## Direzione proposta

Boschi profondi alle quinte, bordi piu radi e cespugli sul primo piano. Niente filari identici attorno a ogni area. Presso il mare e gli stagni, vegetazione bassa, sabbia e visuali aperte; Mal di Ventre non viene trasformata in una foresta alta. Le nuove masse sono una scelta fantasy coerente con il progetto, non una dichiarazione sulla distribuzione dei boschi reali.

Le foreste regionali sono ritagliate contro acque, margini umidi, sagome urbane, localita e collegamenti. Per il dettaglio locale sono protetti anche la traccia verso la spiaggia e gli accessi. Gli inviluppi di rispetto sono margini della pianta, non prescrizioni definitive della distanza tra ogni tronco e il sentiero. La riva narrativa isolata e il panorama di Atlantide non acquisiscono un collegamento pedonale.

Il kit rimane quello approvato: alberi adulti, cespuglio folto con fogliame coerente, erba di altezze diverse. Nessun nuovo modello o nuova specie viene introdotto in questo passaggio. Un bosco visivamente fitto non sostituisce le collisioni e non dimostra da solo l'occlusione del territorio: quelle verifiche seguono l'approvazione e il montaggio 3D.

## Fonti e ripetibilita

`Vegetazione_20.json` registra l'approvazione della disposizione e il rinvio delle foreste regionali. `Tools/Art/prepare-vegetation-plan.py` legge la pianta regionale coordinata r9 e i dati effettivi r15/r17/r18/r19, poi aggiorna solo il contenuto della tavola. Riusa la geografia OSM/Natural Earth e le modifiche idrauliche approvate, senza ridisegnare la costa. Proiezione UTM EPSG:32632 per ritagli e distanze; resa geografica con D3 Geo.

Tavola: `/home/ivan-pc/.codex/visualizations/2026/06/30/019f1958-2888-74c2-b482-a2a9c86ad346/sinis-vegetazione.html`.

Evidenze: `/home/ivan-pc/.local/share/divinium-verification/vegetazione-pianta-20261202/evidence/`. I controlli geometrici confrontano anche gli hash di tutti i file Assets prima e dopo la generazione. Le viste della tavola vengono controllate su tema chiaro/scuro e larghezze 320, 736 e 1024 pixel. Non e un nuovo collaudo Unity: la scena non viene modificata.
