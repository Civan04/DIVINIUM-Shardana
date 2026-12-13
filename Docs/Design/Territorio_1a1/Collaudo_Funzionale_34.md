# Collaudo Funzionale C1 - r34

## Ambito

Primo pacchetto della scaletta finale approvata il 6 dicembre 2026.
Questa revisione verifica la giocabilita del Capitolo 1, non introduce nuove
tecniche, incontri, ricompense, ambienti o materiali artistici definitivi.
Le quattro musiche R2 approvate e integrate nella r33 restano invariate.

Le prove utilizzano il progetto Unity e il profilo di salvataggio isolati,
con evidenze durevoli fuori dalle cartelle di cache. Nessun salvataggio o
preferenza personale viene usato come dato di prova.

## Correzioni Effettive

- Il figlio `safeReturnPoint` del baule infestato M veniva posizionato prima
  di ruotare il suo genitore: la rotazione lo spostava dietro la stanza.
  Ora il builder applica prima l'orientamento finale e poi il punto mondiale.
  Corretta anche la scena esistente, senza spostare il baule o la stanza.
- Riparazione mirata al normale caricamento dei vecchi checkpoint M:
  solo il punto noto errato `(66.5, -4.47, 8.1)` viene riportato sulla
  banchina `(66.5, -4.47, 25.5)`. Il giocatore si sposta soltanto se si trova
  proprio nel punto errato e non esiste un arrivo narrativo pendente.
  Il checkpoint e' quello del tentativo, creato prima dello scontro:
  non richiede una vittoria e non la assegna. Identita, progressione,
  ricompense, HP, EXP, inventario e valuta non vengono alterati.
- I tre attori narrativi di Jonah nella casa usavano ancora il materiale
  che ignora le luci. Ora riusano il materiale del personaggio nel mondo,
  come la sua presenza durante il gioco libero. Sprite, pose e geometria
  della casa sono conservati. Il vecchio attore provvisorio resta inattivo.

Le correzioni visive sono state generate nella copia isolata con
`ChapterOneFunctionalRevision`, non rieseguendo il builder dell'intero
capitolo. L'audit semantico confronta ogni record delle due scene: consente
solo il punto di recupero, i tre materiali/parametri di luce e i valori
predefiniti equivalenti aggiunti dalla serializzazione di Unity.

## Percorso Di Prova

Nuova partita effettiva dal menu, prologo, Celle e raccolta del Peso,
Ordalia con Patto e Occhio dell'Abisso, reclutamento di Jonah, ruota,
primo battito, pattuglia, B1, colonia e blob, cure, scarico G e relativo
baule, deposito H, paratie, presidio, baule infestato, scorciatoia K,
percorso O sinistro, comando N, guardiani finali, diga, scala e uscita.
Seguono riva, logo sul nero, Mari Ermi, casa da allestire, sera, riposo,
mattino, ritorno all'esterno, verifica del cancello di Maimoni, partenza
verso Salinas, titoli e ritorno al menu.

La campagna non riceve vittorie, livelli, cure o ricompense sintetiche.
Sono acquisiti nove salvataggi intermedi reali con i rispettivi checkpoint
indipendenti, e otto vengono ricaricati durante il percorso. Ogni ripristino
verifica identita, party, HP, stati, EXP, inventario, Bronzo, missioni,
flag e ricevute; la scoperta della mappa puo' solo conservare o ampliare
le celle gia' esplorate.

Le alternative utilizzano copie byte per byte degli snapshot ottenuti in
questa partita, non fixture storiche. Il verificatore rifiuta file non
corrispondenti. La diagnostica del Game Over usa anche fixture separate
con HP/valuta diversi per distinguere inequivocabilmente le due azioni.
La prova legacy riproduce esplicitamente solo le vecchie coordinate errate
su un checkpoint di tentativo realmente acquisito, senza alterarne risorse
o progressione.

## Risultati

| Prova | Stato |
| --- | --- |
| Regressione ampia EditMode | PASS: 1469/1469, zero skip |
| Nuova partita completa e contenuti facoltativi | PASS |
| Caricamento concluso dal menu in un nuovo processo | PASS |
| Blob prima della colonia, senza scontro slime obbligatorio | PASS |
| O destro con O sinistro intatto | PASS, inclusi controlli radar nella Game View reale |
| Tre bocche R, scala, salvataggio a meta' scala e convergenza | PASS |
| Sconfitta naturale e recupero dal checkpoint | PASS |
| Sconfitta naturale e caricamento dell'ultimo salvataggio | PASS |
| Game Over: input, stati mancanti/errori e snapshot distinti | PASS |
| Riparazione legacy nel normale restore e successivo reload | PASS |

Il salvataggio conclusivo della partita integrale conserva l'identita
`244758d4f17f474a97f291f6e56ae294`, Kaelo/Jonah al livello 5 e 116 Bronzo.
Nove scenari Play Mode completati, oltre alla regressione EditMode finale.
Le sconfitte sono ottenute scegliendo Difendi tramite i normali comandi,
non azzerando gli HP. Il file del salvataggio sano resta byte per byte
identico prima e dopo sconfitta e recupero; il salvataggio del party KO
viene correttamente rifiutato.

Integrazione completata: 17 file modificati e otto aggiunti in Assets
rispetto all'inizio del pacchetto, nessuna rimozione o variazione fuori
ambito. Copia principale identica ai file verificati, zero nuovi GUID
duplicati; Packages, ProjectSettings e modifiche locali precedenti intatti.
Non trasferito il solo churn di serializzazione di due tabelle IT nella
copia di prova: i dati YAML sono stati confrontati e risultano equivalenti.

## Manutenzione Del Verificatore

La prima regressione ha segnalato sette discrepanze. Aggiornati i contratti
storici non piu' corrispondenti a ruota, layout, camere e comandi approvati;
due segnalazioni hanno invece identificato i difetti effettivi sopra descritti.
Conservate le verifiche di ricompense, progressione e comportamento.

I primi tentativi integrali non sono conteggiati come PASS: il verificatore
attendeva senza chiudere il dialogo differito dopo la diga e non creava la
cartella degli screenshot quando il finale veniva chiamato dalla partita
completa. Corretti entrambi e ripetuta la nuova partita fino ai titoli.
La prova O destra deve inoltre usare una vera Game View per i suoi controlli
pixel del radar, non l'avvio batch del resto della suite.

La regressione e le prove mirate di recupero sono state ripetute dopo
l'estensione della migrazione ai checkpoint pre-battaglia senza vittoria.
Il percorso integrale usa gia' l'ancora corretta; la nuova condizione
interviene esclusivamente sulle coordinate errate dei vecchi tentativi.

## Evidenze E Limiti

Directory: `~/.local/share/divinium-verification/c1-functional-r34-20261206/`.
`Regression.xml`, `RegressionScope.json`, log per scenario,
`FunctionalProgress.json`, `EarnedSaves/`, `CompletedChapter.json`,
`Images/`, `SemanticAudit.json` e `IntegrationIntegrity.json`.
I tentativi precedenti restano distinti in `BaselineRegression/`,
`ContractCorrections/`, `FirstFullAttempt/`, `CaptureSetupAttempt/`
e `AlternativeSetupAttempt/`.

Si tratta di prove Editor GPU, non di una nuova build standalone o di un
benchmark. Tastiera/controller sono simulati dalle API di input e UI;
nessuna certificazione di controller fisico o altro computer. L'ascolto
PCM delle musiche resta quello separato della r33. Gli avvisi Editor
JobTempAlloc gia' annotati non sono dichiarati risolti: controlli visivi,
localizzazione, accessibilita e prestazioni restano nel pacchetto dedicato,
da ripetere anche dopo l'arte 2D finale.

Resta anche un avviso non bloccante del trasferimento legacy dalle Vene:
il primo tentativo puo' essere rifiutato mentre il salvataggio e' ancora
sospeso, quindi il componente riprova. Nel percorso completo e in tutte
le tre uscite il passaggio successivo e' riuscito. L'avviso e' conservato
nei log, non presentato come un blocco di progressione o come gia' eliminato;
la pulizia dei diagnostici resta nel QA finale.

Nessun commit/push, nuova build o README principale in questo pacchetto.
Seguono: integrazione 2D approvata, QA finale, README GitHub e infine
congelamento Git, build dal commit e prova della candidata con l'autore.
