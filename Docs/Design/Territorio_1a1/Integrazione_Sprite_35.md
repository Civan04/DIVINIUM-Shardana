# Integrazione degli sprite C1 - revisione 35

Data: 13 dicembre 2026. Ambito: consegna del Capitolo I, non nuovi capitoli.

## Decisioni dell'autore

Autorizzata l'integrazione degli sprite prodotti nel workspace artistico.
Il Regolatore viene accettato per questa consegna senza altri ritocchi;
questo non impedisce una futura revisione artistica. Il prototipo del cursore
di Kaelo è respinto: rimossi output, sorgenti e strumenti dedicati dal
workspace artistico, aggiornati indice e registro, mantenuto il cursore OS.
Non era stato integrato nel gioco. Nessun altro PNG/KRA/artwork ridisegnato.

## Pacchetto

192 fotogrammi originali, 18 profili e 1592 celle runtime complessive con il
cast già integrato. Il cast precedente di 1400 PNG è identico ai sorgenti.

| Soggetto | Celle | Contenuto |
| --- | ---: | --- |
| Caliel e Chamuel | 16 | Otto idle ciascuno, proporzioni distinte |
| Guardie maschile e femminile | 64 | Otto idle e 24 frame walk ciascuna |
| Cittadini di Atlantide | 48 | Uomo/donna, tre palette, otto idle ciascuno |
| Pastore e pecora | 16 | Asset indipendenti, otto idle ciascuno |
| Limarra e Fràzigu | 16 | Otto idle ciascuno |
| Càscia Macèdda | 16 | Otto viste chiuse e otto aperte |
| Regolatore e Pulsatore | 16 | Otto idle ciascuno, celle native 96x96 |

Nessuna camminata o posa aggiuntiva inventata per i nuovi soggetti idle-only.
Guardie e guerriero dell'Ordalia condividono il set; pubblico distribuito
fra le sei varianti dei cittadini. Le creature usano profili dedicati nel
mondo, nelle battaglie e nei ritratti. Il mimic alterna chiuso/aperto in
base all'ingresso del combattimento e allo stato persistente della cassa.
Pastore e cinque pecore sostituiscono il vecchio prototipo del gregge,
anche nella copia esterna legacy conservata nella scena delle Vene.
Il pastore riceve il normale marker NPC, collegato alla visibilità dello
sprite e del gregge; nessun indicatore separato per ogni pecora.

Importazione Point, alpha binario, nessuna compressione/mipmap, 32 pixel
per unità. Pivot (32,4) su 64x64 e (48,4) su 96x96. Non modificati gameplay,
collisioni preesistenti, premi, statistiche o condizioni delle missioni.

## QA e correzioni

- Verifica byte-per-byte dei 192 PNG e registrazione SHA-256 nel manifest.
- Collegati anche i tre mostri nella sottocartella `Chapter01Veins/Enemies`,
  non soltanto i nemici nella cartella generica `Combat/Enemies`.
- Registrati i nuovi renderer fra quelli nascosti durante le battaglie.
- Esclusi esplicitamente gli slot dei combattenti anche quando sono inattivi:
  il primo controllo visuale ha rilevato una battaglia senza sprite, nonostante
  i test logici superati. Aggiunti test sulla disgiunzione degli elenchi e
  controlli di visibilità nei verificatori Play Mode e standalone; prova
  interrotta e ripetuta dopo la correzione, senza dichiararla superata.
- Resa idempotente la riapplicazione: il mimic torna allo stato chiuso
  nell'asset di scena, mentre il runtime ripristina quello del salvataggio.
- Completati 215 valori inglesi: 112 fallback e 103 voci di tabella, in
  34 file. Conservati italiano, identità dei nodi, scelte, emozioni ed eventi.
  Alcuni asset ricevono anche la serializzazione esplicita di campi già
  esistenti nel codice con i valori predefiniti; l'audit ne verifica i valori.
- README principale, istruzioni Git LFS e documentazione dei personaggi aggiornati.

## Collaudo Editor

Regressione ampia: 1481/1481 EditMode, zero skip. Nuova partita continua
effettiva dal menu ai titoli e ritorno al menu, includendo i contenuti
facoltativi delle Vene e otto ricaricamenti intermedi: PASS. Identità
`4b26e081e0224e2682fe1db566348be9`. Anche il caricamento del salvataggio
concluso in un processo nuovo è PASS, senza duplicare eventi o ricompense.
Controllate le immagini native dell'Arena e dei tre mostri delle Vene,
non soltanto i collegamenti degli asset.

La sola aggiunta finale del marker del pastore viene applicata dopo questa
partita: non cambia collisori o condizioni. Ripetuta la regressione sugli
asset aggiornati: ancora 1481/1481, zero skip. I sette scenari alternativi
specialistici della r34 non vengono presentati come ripetuti nella r35.

Otto test Python superati: sei per partiture/export delle musiche R2 e due
per gli ambienti esterni. Il primo avvio dei test musicali con il Python
di sistema non aveva le dipendenze; ripetuto con l'ambiente audio dedicato,
senza installazioni globali. I master approvati restano invariati.

La diagnostica aggiuntiva delle entrate avviata in batch non ha completato
il campionamento della maschera di transizione e non è conteggiata come PASS.
Ripetuta con Game View reale e flag esplicito di collaudo: quattro ingressi,
visibilità dei combattenti, interruzione, reduce motion/reduce flashes e
matrice dello scarico G/globale/ripristino superati. Il primo tentativo
interattivo non aveva il flag richiesto; il successivo ha rilevato una vecchia
fixture `AfterNode` appartenente a un'altra campagna. Il test usa ora
`AfterDam` guadagnato dalla partita corrente, riavvolgendo solo il comando
dell'acqua per la matrice visiva e verificando l'identità. Nessuna protezione
runtime dei salvataggi rimossa. Log conclusivo: `RealVisualReviewFinal.log`.

Il verificatore standalone sceglie 1280x720 dalla lista reale delle modalità
video, conserva questa scelta nel proprio profilo isolato e ne attende
l'applicazione; nessuna modifica alle preferenze del giocatore.

## Trasferimento e Build

Trasferiti con audit 499 file, di cui 446 nuovi rispetto al progetto prima
del pacchetto. Nessuna cancellazione, GUID duplicato o modifica ai record
di gameplay preesistenti. Sprite presenter e CombatView differiscono solo
nei riferimenti grafici autorizzati. Ripristinata nella copia di prova la
formattazione originale delle altre tabelle, semanticamente equivalente:
confronto completo `Assets` senza differenze prima della compilazione.

Sorgenti e precedenti pacchetti C1 approvati pubblicati in `6ef78e3`.
Il primo controllo standalone includeva erroneamente gli slot vuoti:
tentativo non superato, corretto il solo verificatore in `f860cf7`. Un altro
tentativo è terminato con uscita pulita ma senza risultato finale; l'autore
conferma di non aver toccato il gioco. Non è considerato PASS né dichiarato
un crash risolto. La ripetizione sotto monitoraggio ha superato quel punto,
poi ha rilevato una deviazione del percorso automatico verso il bordo del
canale D. Il verificatore segue ora il centro di tutti i tratti come già
faceva all'esterno, senza teletrasporti o modifiche alle collisioni, e registra
le interruzioni inattese. Pubblicato in `2bf36fc` prima di ricompilare.

Il controllo audio del tentativo successivo pretendeva musica anche nella
casa non ancora allestita, dove la r33 prevede silenzio. Corretto il solo
verificatore, distinguendo preparazione e salvataggio concluso dai passaggi
con musica attiva. Le quattro composizioni e la logica musicale restano
invariate. Pubblicato in `4d80968` prima dell'ultima compilazione.

Build candidata dal commit `4d8096842284b058d8ed325809f0918ccebd2b9a`,
Unity 6000.3.8f1, sei scene, zero errori e quattro avvisi shader, generata
in 40,52 secondi. I tentativi precedenti restano separati in
`NativeVerifierInactiveSlotsFailure`, `NativeUnexplainedQuit`,
`NativePathDriverFailure` e `NativeExpectedSilenceFailure`;
nessuno è contato come verifica conclusa.

Cartella: `Builds/Alpha_C1_R35_Linux/`. La vecchia build non è sostituita.
Il manifest `BuildInfo.json` viene generato solo dopo le prove native e
verifica che gli input runtime siano ancora quelli del commit indicato.
`Tools/Verification/describe_c1_build.cjs` registra gli hash di tutti i file.

## Esiti Standalone

L'eseguibile finale ha superato una nuova partita reale dal menu ai titoli
e al ritorno al menu, poi il caricamento del salvataggio concluso in un
processo nuovo. Entrambi i file di risultato riportano `PASS`. La partita
standalone percorre il ramo principale; gli incontri facoltativi sono
verificati nella partita Editor integrale e nella diagnostica visiva.

Controllate le quattro battaglie native, con profilo corretto e renderer
attivi per ogni slot occupato: Ordalia, pattuglia, presidio e guardiani
finali con Regolatore/Pulsatore. Schermate reali a 1280x720. Verificati
Shore_Reveal, MariErmi_Loop, Shelter_Loop e Credits_Loop in riproduzione;
silenzio conservato prima dell'allestimento e al caricamento concluso.
Nessuna eccezione o interruzione inattesa nella partita finale o nel reload.

Il monitoraggio del processo non rileva segnali di terminazione esterni
durante la partita conclusa. La precedente chiusura isolata non si è
riprodotta, ma non se ne dichiara identificata o eliminata la causa.
I log restano disponibili, con la conferma dell'autore di non aver toccato
il gioco. Nessuna prova tecnica viene sostituita da un semplice exit code.

`BuildInfo.json` riporta il commit sorgente e gli SHA-256 dei 206 file della
distribuzione. Verificato che gli input runtime nel progetto principale
siano ancora identici al commit. Nella copia di compilazione Unity genera
i soli dati Addressables/link.xml e i campi derivati di prefiltraggio shader
e runtime URP; WorldMap riceve solo spaziatura di serializzazione. Questi
output generati non sono trasferiti nei sorgenti principali.

Avvio normale senza argomenti di verifica e senza tastiera sintetica:
eseguibile rimasto aperto oltre tre minuti, nessuna eccezione nel log,
poi chiuso deliberatamente con SIGINT. Anche questa prova usa preferenze
isolate. Risultato in `NormalLaunch/Result.json`; non equivale a una seconda
partita manuale completa e non elimina l'incertezza sulla chiusura isolata.

Restano avvisi non bloccanti: gradienti nei loop dei due shader sprite,
CS0108 preesistente per `CombatTargetArrow.Start`, query DPI del monitor e
il retry legacy del passaggio dalle Vene, se riportato. GitHub ha accettato
il push ma segnala la scena testuale Territory da 62,32 MB, sopra la soglia
raccomandata di 50 MB. Non sono dichiarati risolti o convertiti in errori
bloccanti; nessuna migrazione distruttiva della storia Git.

I primi tentativi di test e il tentativo interrotto rimangono nelle evidenze;
non vanno confusi con il risultato finale. Le verifiche di trasferimento
controllano GUID duplicati, assenza di cancellazioni, invarianti dei dati
di combattimento e dei proprietari persistenti. La sola formattazione di
tabelle non pertinenti non viene trasferita.

Evidenze locali durevoli:
`~/.local/share/divinium-verification/c1-sprites-r35-20261213/`.

Il pacchetto è stato verificato prima del trasferimento con EditMode, nuova
partita integrale e ricaricamento del salvataggio concluso. Il congelamento
Git precede la generazione della build Linux, che conserva il riferimento
al commit sorgente e ha superato le prove standalone con un profilo separato
da quello personale. Le ultime modifiche successive alla regressione
riguardano soltanto i verificatori: visibilità, percorso e fasi musicali.

Non sono dichiarate prove su controller fisici o altri computer. I ritratti
illustrativi/VN preesistenti non vengono ridisegnati in questo pacchetto.
Nessuna estensione del Capitolo II o di Atlantide esplorabile.
