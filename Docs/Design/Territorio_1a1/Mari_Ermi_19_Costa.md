# Mari Ermi r19 - costa, accesso e confini

2 dicembre 2026. L'autore chiarisce che la sporgenza contestata punta verso il mare aperto e approva il completamento del pacchetto costiero: accesso alla spiaggia, limite prima dell'acqua e bosco profondo a schermare le aree incomplete. Il pacchetto rimane nella scena di studio `TerritoryScaleStudy.unity`; non integra ancora il villaggio nella campagna.

## Punta anomala

La prima ricognizione aveva identificato la fascia sabbiosa fra mare e stagno. La punta triangolare piu a sinistra nella panoramica e un problema diverso: il raccordo delle piastrelle regionali a passo grossolano interpolava quote terrestri sopra il mare, lungo il bordo Z=0.

Controllati i punti della precedente immagine: circa (-347, -0.5), (-326, -1.15), (-305, -2.31) in X/Z. Sono all'interno dell'acqua geografica, ma il vecchio terreno emergeva tra 0,2 e 1,1 metri. Non sono un percorso o un molo. La correzione locale porta il fondale a -1,2 metri sotto l'acqua, senza cambiare costa, laguna, rete idraulica o dati DSM originali.

`CoastGround` sostituisce le facce preesistenti nel proprio inviluppo, non si sovrappone come un secondo piano. Passo 2 m, 265.305 vertici; bordi raccordati alle altezze precedenti. Sono aggiornate solo le due piastrelle regionali interessate e il ritaglio della superficie locale precedente. Il terreno asciutto presso i vecchi elementi rimane invariato; il raccordo dolce interessa il margine del mare, non abbassa le rive degli stagni sotto gli alberi gia presenti.

## Spiaggia accessibile

Dal varco occidentale della palizzata parte una traccia curva di circa 217 m verso il mare. Il disegno segue la geografia 1:1 e non attraversa lo stagno. Il piccolo tratto di spiaggia segue il contorno costiero esistente, con circa 92 m lungo riva e una fascia asciutta contenuta. Non viene reso esplorabile l'intero litorale.

La sabbia varia lungo il bordo; la traccia calpestata e dipinta nel terreno, senza una mesh di strada sospesa. I nuovi pesi cromatici sono nel ritaglio costiero e non riscrivono le maschere del villaggio. La riva di arrivo dopo le Vene, al cospetto di Atlantide, rimane a parte e non acquisisce un collegamento pedonale.

Il confine esplorabile precedente e conservato, con la sola aggiunta dell'accesso e della spiaggia. Il perimetro nuovo e interamente asciutto e si ferma prima dell'acqua. E suddiviso in segmenti di circa 3 m per seguire le quote, evitando grandi barriere sospese su terreno irregolare. Le chiusure di gregge e strada per Maimoni restano invariate.

## Bosco e vegetazione

5.997 alberi adulti di schermatura, con la stessa geometria e gli stessi materiali condivisi gia approvati. Fasce profonde a nord e sud della spiaggia e sul margine terrestre, senza coprire l'apertura sul mare. Radici escluse dall'acqua, dall'accesso e dagli edifici. Distanza minima di progetto 4,8 m, considerando anche tutti i tronchi gia presenti; nessuna duplicazione del cespuglio come albero in miniatura.

1.387 ciuffi d'erba aggiunti ai margini. Il centro della traccia rimane libero. Il nuovo bosco usa istanze condivise come il paesaggio precedente; i tronchi nell'area percorribile hanno collisioni e volumi separati per la camera. Anche gli alberi precedenti raggiungibili nel perimetro esteso acquistano la collisione mancante, senza spostare o duplicare le chiome.

Nessun nuovo modello nativo, evento, servizio, combattimento o interazione. Nessuna modifica al nuoto: resta impossibile entrare in mare nell'esplorazione. Audio esterno e integrazione narrativa rimangono pacchetti successivi.

## Strumenti e controlli

Input: `CoastLayout.json`, con riferimenti SHA-256 a `ScaleStudy.json`, `Dressing.json`, `VillageAssembly.json`, `Landscape.json` e `VillageFurnishing.json`. Tutti e cinque rimangono identici. Le quote corrette sono un allestimento locale esplicito, non una nuova pretesa di precisione del rilievo reale.

Generazione: `Tools/Art/prepare-mari-ermi-coast.py`. Montaggio mirato: `TerritoryScaleStudyBuilder.InstallCoastInIsolatedProject`. Anche la ricostruzione completa comprende la costa. Verifica e trasferimento: `Tools/Art/integrate-mari-ermi-coast.cjs`.

Il collaudo usa solo la copia Unity isolata. I test grafici disabilitano temporaneamente l'audio della copia per il problema FMOD gia noto, poi lo ripristinano; non sono test audio. Gli input di campagna, i salvataggi e le impostazioni del progetto principale non vengono toccati.

Controlli automatici: 34/34 Unity Edit Mode superati, compresi costa, superfici non sovrapposte, paesaggio e villaggio precedente. Play Mode: andata e ritorno su 46 punti, 834 tratti di confine controllati fisicamente, Jonah al seguito e ingresso in mare bloccato sul terreno asciutto. La camera di gioco viene acquisita sia lungo l'accesso sia sulla spiaggia, anche a 640/1920/3440 pixel.

Evidenze: `/home/ivan-pc/.local/share/divinium-verification/mari-ermi-coast-20261202/evidence/`. `CoastGeometry.json` per i controlli geometrici, `EditMode.xml` per i controlli Unity, `CoastPlayMode.json` e `UnityPlayModeVerified.log` per camminata, ritorno, Jonah e protezioni, acquisizioni e `IntegrationIntegrity.json` per il confronto dei file. Il rapporto finale conferma anche il completamento delle acquisizioni; il tentativo precedente `UnityPlayModeFinal.log`, interrotto prima del riepilogo, non e usato come prova di superamento. L'audio della copia isolata e stato ripristinato dopo il collaudo. Il pacchetto non equivale ancora alla chiusura dell'intera campagna C1.
