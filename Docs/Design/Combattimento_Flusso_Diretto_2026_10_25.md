# Combattimento: flusso diretto

Data: 25 ottobre 2026. Decisione approvata dall'autore in chat: rimuovere conferma
finale, anteprima dell'ordine e intenzioni nemiche. Questo raccordo prevale sui soli
passaggi corrispondenti di Combat System Bible IT v1.6, sezione 2, e
Combattimenti_Regole_Comuni_Proposta_v0_1, COM-01. Non sostituisce le altre regole
o schede normative. I PDF esterni non sono stati rigenerati.

## Scelta e risoluzione

- Ogni membro cosciente sceglie un'azione e i bersagli compatibili richiesti.
- L'ultima scelta valida impegna il gruppo e avvia la risoluzione, senza un secondo
  comando Conferma. Indietro corregge le scelte precedenti solo prima di quel punto.
- Velocita, priorita e riordinamenti restano interni. Nessuna timeline e nessuna
  previsione di comando, tecnica o bersaglio nemico compaiono in HUD o ispezioni.
- L'IA conserva uno snapshot per round: Indietro non riestrae azioni o bersagli.
- Restano visibili stati gia applicati, difesa, protezioni, restrizioni e cariche
  realmente preparate. Il messaggio di una preparazione eseguita non e una lettura
  dell'intenzione nascosta. Non si presenta un supporto futuro come gia attivo.
- Ricorda comandi/tecniche e Ricorda bersaglio sono preferenze di selezione, non
  azioni accodate. Borsa/Fuga non sono ricordate. Una preferenza non disponibile
  ricade su un'opzione legale; non esegue il turno senza input.
- Input ripetuti nello stesso frame, callback di opzioni superate e Submit tenuto
  premuto non devono confermare una seconda scelta o il turno successivo.

## Tecniche

- Occhio dell'Abisso: costo 25 e azione ordinaria; analizza affinita/resistenze
  della formazione presente fino all'avvio del round successivo. Non rivela azioni
  future. Marchio di 3 round sul bersaglio scelto; il successivo attacco di Kaelo
  contro quel bersaglio e infallibile, non un attacco a un nemico diverso.
- Regno Sommerso: danno e rimozione buff solo ai nemici; benefici al party.
- Marea Contraria: -20 Iniziativa solo all'opportunita ancora pendente di una
  tecnica che richiede preparazione, non a tutte le tecniche. Nessuna azione extra
  o rinvio aggiuntivo di un round; immunita pertinenti rispettate.
- Tiria conserva controllo temporale e riordinamento delle azioni pendenti senza
  timeline pubblica e senza turni extra. Provocato condiziona le successive scelte
  IA compatibili, non riscrive uno snapshot gia scelto.

## Confini del pacchetto

Invariati costi, coefficienti non citati, formule, Borsa/Fuga per round, ricompense,
transazioni di salvataggio e script dell'Ordalia, inclusa la cura completa finale
esplicitamente richiesta dall'autore. Nessun nuovo kit inventato per i boss futuri.
Il pacchetto seguente allestisce lo scenario 3D e ripulisce l'HUD; sprite animati
di battaglia, busti mancanti e nuovo audio restano da produrre con l'autore.

## Arena 3D e HUD essenziale

- Nell'Arena i combattenti sono sprite nel mondo 3D esistente, illuminati e con
  ombre a terra. Otto posizioni e una ripresa sono riferimenti serializzati,
  modificabili in Inspector. Profili attuali o manichino, senza nuove animazioni.
- Il passaggio alla camera di battaglia avviene sul nero della transizione. I
  soli renderer esplorativi di Kaelo e del Guerriero vengono nascosti; oggetti,
  collisioni e posizioni salvate non sono mossi o disabilitati. Alla chiusura si
  ripristinano camera e visibilita precedenti. Nelle altre scene resta la vista
  UI esistente fino all'allestimento dei rispettivi scenari.
- Niente etichetta Campo, Annulla/Undo separato o Pronto in assenza di stati.
  Stati reali e K.O. restano. Un solo Indietro contestuale annulla il bersaglio,
  chiude il sottomenu o corregge le scelte del gruppo prima dell'ultima scelta.
- HP ed Energia sono numerici, con barre affiancate opache sotto i rispettivi
  valori. Accenti dei riquadri e sottolineature dei pulsanti rimangono entro i
  propri bordi. La camera deve mantenere gli otto sprite liberi dall'HUD anche
  a 640x480, senza arretrare fra gli spettatori.

## Rifinitura approvata: ordine dei pacchetti

1. HUD adattivo: quattro comandi a tutta larghezza, niente footer vuoto o banda
   sotto le risorse, stati testuali solo quando presenti. Layout nativi in Inspector.
2. Contorni sottili e coerenti con la pixel art al posto della linea ai piedi.
   Colore legato all'azione; cura verde, contorno piu sottile sul curante e piu
   evidente sul destinatario. Nessun lampeggio rapido.
3. Freccia soltanto per l'attore attivo e il suo bersaglio, rimossa al cambio
   personaggio; nessuna per autocura/difesa/schivata. Area: tutti i destinatari
   validi evidenziati senza accumulare frecce di azioni precedenti.
4. Ingresso con fasce nere pixelate, raccordo sul nero e uscita morbida. Riduzione
   delle animazioni conserva il fade semplice. Niente flash bianchi ripetuti.
   Dialoghi durante lo scontro: nero all'ingresso, all'uscita e ai cambi effettivi
   di sfondo dedicato; nessun oscuramento per battute senza sfondo o per soli
   cambi di interlocutore/emozione. Battaglia conservata sotto il dialogo,
   controlli sospesi fino alla riapertura; commit e riprova non vengono anticipati.
5. Pannello ricompense coerente con l'HUD, distinguendo EXP/livelli, Bronzo e
   oggetti; nessuna modifica a calcolo, assegnazione o persistenza.
6. Icone per tutte le 30 definizioni attuali. Header nome/livello/un solo simbolo
   a destra: primo stato nominato ancora attivo, senza rotazione; `+N` indica
   gli altri effetti, non stack o durata. In assenza di stati nominati, simbolo
   delle condizioni reali gia eseguite. Nessuna riga aggiuntiva o icona senza
   effetti; K.O. testuale. Hover/selezione della card apre il dettaglio completo
   scorrevole, con descrizioni e durate effettive. Decisione approvata il 26 ottobre.
7. Verifica mirata delle tecniche dei personaggi importanti/nemici pertinenti e
   asset di battaglia mancanti, senza inventare automaticamente kit o regole.
8. Chiusura artistica dell'Arena con busti/emozioni, sprite mancanti, musica e
   suoni concordati; tutorial, regia e passaggio alle Vene da ricontrollare.
9. Collaudo del pacchetto completo, controller fisico e checkpoint Git, prima di
   proseguire ambiente per ambiente nel C1. Il dialogo e il riferimento visivo
   comune, non un box identico da imporre a tutte le schermate.

## Pannelli intercambiabili - 26 ottobre 2026

Decisione approvata prima della revisione di nature/affinita: comandi, liste e
scheda del combattente si sostituiscono, non si accumulano sotto ai pulsanti.
Il pannello esce verso il basso, viene disattivato e solo allora si popola e
riapre il successivo. Input sospeso durante il raccordo, tempi non scalati;
riduzione animazioni con passaggio immediato e stessa logica di attivazione.

- Scheda tramite clic o selezione piu conferma, mai al semplice hover/focus.
  Nome/livello, classificazione attuale ed effetti completi con icone; PS/Energia
  restano nelle card HUD, senza duplicarli in una seconda riga testuale.
  Affinita nemiche non rivelate prima dell'analisi; nessuna intenzione futura.
- Una sola barra inferiore: Azione/Borsa/Tecnica/Fuga viene sostituita da
  Attacca/Difendi/Schiva/Cura entrando in Azione. Anche Tecniche usa quattro
  posizioni; quelle non disponibili restano disabilitate senza rivelarne dettagli.
  Descrizioni sopra la barra, in un box dimensionato fra le colonne HUD laterali.
  Il titolo e il nome della voce selezionata, non "Azione/Tecniche di X". Niente
  istruzioni generiche di selezione; costi delle tecniche solo nei dettagli, non
  sotto ai pulsanti. Restano istruzioni tutorial obbligatorie e avvisi pertinenti.
- Borsa inverte la disposizione: elenco verticale scorrevole nel box centrale
  e informazioni dell'oggetto nella zona inferiore. Scheda del combattente nello
  stesso corridoio centrale, con effetti scorrevoli e senza invadere le card.
  Titolo condiviso "Borsa", righe con i nomi degli oggetti; quantita solo nei
  dettagli inferiori. Le righe testuali vuote sono disattivate, non solo svuotate.
- Indietro/Conferma con glyph dal comando UI effettivo e dal dispositivo attivo,
  inclusi override. Le icone non introducono nuovi binding o scorciatoie fittizie.
- Durante il puntamento nessuna lista: conferma direttamente sulla card valida,
  con contorno/freccia e solo un prompt compatto per azione/Indietro.
- Indietro torna alla lista sulla voce e posizione precedenti; la scheda non
  distrugge le opzioni sottostanti. Conferma del turno e regole restano invariate.
- La matrice a sei affinita, le tre nature e i relativi ibridi restano proposte
  da completare e collaudare separatamente. Nessuna applicazione in questo passaggio.
- Attacchi offensivi, anche nemici: la copia visiva si avvicina al bersaglio,
  presenta il colpo e rientra. Aree verso il centro dei destinatari; cure/supporti
  restano sul posto. Riduzione movimento disabilita l'avvicinamento. Ripristino
  garantito al reset; camera riferita alle posizioni di riposo. Nessun movimento
  dei veri attori esplorativi o modifica a danni, costi, turni e persistenza.

Lo stato verificato e mantenuto nella sola Nota_Operativa di produzione. Le idee
elencate non sono automaticamente implementate; i materiali artistici richiedono
approvazione dell'autore.

## Natura reale e conoscenza del giocatore - 26 ottobre 2026

Decisione approvata dall'autore; non ancora implementata nel sistema delle nature.

- Kaelo resta Umano anche dopo il Patto: ricevere un potere non lo rende ibrido.
  Gli ibridi richiedono una commistione reale, per esempio eredita, mutazioni o
  esperimenti; non basta una forma apparente o un potere ricevuto.
- Jonah e Demoniaco nella classificazione reale; la sua forma umana non lo rende
  Umano o ibrido. Prima della rivelazione narrativa la natura non e verificata.
- Il database conserva la verita, l'interfaccia mostra solo informazioni scoperte.
  Usare "Non verificata" per ogni natura non accertata, non un segnale esclusivo
  di Jonah. Non mostrare "Umano" come natura reale soltanto per mascherare il reveal.
- La regola vale per schede, combattimento, analisi, descrizioni e registri.
  Appartenenza al party o analisi ordinaria non devono scavalcare i limiti narrativi;
  dopo un caricamento le informazioni restano coerenti con la progressione salvata.
- Il vecchio enum Biologico/Costrutto/Divino/Manifestazione non e ancora migrato.
  Assegnazioni elementali, rapporti fra nature/ibridi e modifiche alle tecniche
  richiedono decisioni separate; questa approvazione non le introduce implicitamente.

## Philotes e Neikos: significato - 26 ottobre 2026

Chiarimento approvato dall'autore, non ancora tradotto in regole o asset.

- Philotes rappresenta cio che sostiene la vita: vitalita, crescita, rigenerazione
  e continuita. Erba e vegetazione sono riferimenti espressivi e visivi.
- Neikos e la forza opposta: morte, decadimento, decomposizione e trasformazione
  della materia nel ciclo vitale. Funghi e micelio sono riferimenti espressivi.
- Non sono bene/male o luce/buio; non consentono di creare, controllare o recuperare
  anime. Il concetto e sostegno della vita, non un potere spirituale sull'anima.
  Recuperare un KO non resuscita morti narrativi; nessuna nuova risorsa implicita.
- Unione/separazione puo descrivere manifestazioni delle due forze, ma non
  sostituisce il significato vita/morte indicato dall'autore. Nomi greci usati
  nella reinterpretazione originale del gioco, non come ricostruzione storica.
- Restano da concordare assegnazioni ai personaggi e alle tecniche e applicazione
  dettagliata della matrice elementale, rispettando la separazione approvata sotto.
  Nessun kit cambiato.

## Interazioni fra nature ed elementi - 26 ottobre 2026

Proposta approvata dall'autore; regole e dati runtime ancora da implementare.

- Vantaggi e resistenze del danno elementale dipendono dalla matrice degli elementi.
  Le nature non introducono una seconda matrice automatica di debolezze o
  moltiplicatori da sommare a quelli elementali.
- Le nature descrivono identita e compatibilita di effetti specifici. Eventuali
  condizioni devono essere esplicite nelle tecniche/status, non immunita generali
  aggiunte implicitamente. Essere ibrido non assegna automaticamente due elementi.
- Classe, natura ed elemento restano distinti; le assegnazioni e le revisioni delle
  venti tecniche vanno concordate prima di intervenire su salvataggi e bilanciamento.

## Revisione Kaelo - proposta da approvare, 26 ottobre 2026

Analisi statica delle quattro definizioni attuali, Combat System IT v1.6 sezione
Kaelo e raccordo sul flusso diretto. Non e una modifica di asset o bilanciamento.
Classe Attaccante, natura Umana gia confermata; affinita Neikos ancora proposta.

| Voce | Livello | Energia | Elemento proposto | Funzione conservata |
|---|---:|---:|---|---|
| Attacco base | - | genera 10 | Nessuno | Colpo con la lancia, 1,00 ATK |
| Occhio dell'Abisso | 1 | 25 | Neikos, senza danno diretto | Analisi della formazione e Marchio di 3 round su un nemico; successivo attacco di Kaelo su quel bersaglio infallibile |
| Frattura Risonante | 7 | 40 | Nessuno | 2,20 ATK; su Marchiato consuma il Marchio, ignora 35% DEF e applica Frattura |
| Caccia nel Buio | 14 | 60 | Primo colpo senza elemento, secondo Neikos | Due colpi da 1,20 ATK; +15% su Marchiato, senza consumare il Marchio |
| Il Mondo Non Suona | 22 | 100 | Neikos | 5,00 ATK, infallibile, ignora 50% DEF; critico su Marchiato e consumo del Marchio |

- Nessun settimo elemento "Fisico": modalita del colpo, statistica di scaling ed
  elemento sono aspetti separati. Frattura senza elemento offre un'alternativa
  affidabile alle resistenze Neikos; non le ignora con un nuovo bonus implicito.
- Occhio prepara l'offensiva, non converte Kaelo in Support. Analisi limitata alle
  informazioni accessibili secondo il gate narrativo; niente intenzioni nemiche.
  Nessun moltiplicatore elementale sul Marchio o sull'analisi, non essendoci danno.
- Neikos resta il tema di decadimento/morte stabilito dall'autore, non luce/buio,
  controllo di anime o esecuzione istantanea. La lancia rimane il gesto offensivo;
  non si aggiungono evocazioni fungine o nuove capacita narrative.
- Costi, livelli, coefficienti, critici e durate sono quelli di partenza, non
  numeri ribilanciati o nuove regole gia implementate. Prima di approvare i valori
  finali verificare ciclo Energia/Marchio e nuova matrice su bersagli resistenti,
  neutri e vulnerabili. Partendo da 30 Energia, Occhio lascia 5: le altre tecniche
  non sono immediatamente pagabili senza accumulo o supporto. Non dichiarare bug
  o combo sempre disponibile dalla sola lettura; testare il ciclo reale.
- Preservare Ordalia, sblocco del Patto, cura completa finale, comportamento sui
  KO e protezioni di salvataggio. Recidi resta contestuale, non quinta tecnica.

### Verifica mirata del ciclo attuale

Eseguiti 14 casi di dominio in Unity EditMode, non Play Mode/manuale o nuovo
bilanciamento elementale. Asset nativi, azioni reali di entrambe le parti e fine
round completo; clone in memoria della sentinella con soli HP aumentati per non
terminare anzitempo. Nessun Talismano; sblocco del Patto assunto nella fixture,
livelli 1/7/14/22/30. Non e un collaudo di un incontro canonico o delle sue porte.

- Ingresso a 30: Occhio lascia 5; Marchio resta 3 al termine dell'applicazione,
  poi 2/1/0 alle tre fini round successive. Applicato al round 1, e utilizzabile
  ancora nel round 4 ed e assente dall'inizio del round 5.
- Occhio subito, poi soli Attacchi: Frattura pagabile dal round 6 (45 Energia),
  senza Marchio. Con sole Difese e pagabile dal round 5 (50), sempre dopo la scadenza.
- Accumulo autonomo da 30: Difendi/Attacco/Attacco porta a 65; Occhio al round 4 e
  Frattura al 5 funzionano e consumano il Marchio. Difendi per tre round e Attacco
  porta a 85; Occhio al round 5 e Caccia al 6 funzionano, conservando il Marchio.
- Entrando nella preparazione con 100: Occhio lascia 75, Difendi porta a 90 e
  Attacco a 100; finisher al round 4 con critico sul Marchio e consumo corretto.
- Con Jonah, entrambi da 30: Occhio + Consiglio nel primo round, due Difese di
  Kaelo, poi Frattura al quarto costa 30, lascia 5 e applica Frattura. Sconto usato
  una volta. Con Dono, Jonah accumula 60 entro il round 3; il dono eseguito porta
  Kaelo a 80 dopo la sua Difesa e permette Caccia al round 4, lasciando 20 ed Esposto
  ancora pertinente. Il guadagno futuro non rende selezionabile Caccia al round 3.
- Non rilevato un blocco tecnico in questi casi; l'apertura Occhio rende lenta la
  combo autonoma. Resta una valutazione di ritmo da confrontare con gli altri kit,
  incontri e nuova matrice: nessuna riduzione di costo/durata decisa dai test.

## Revisione Arua - proposta da approvare, 26 ottobre 2026

Classe Tank/Difensore, natura Umana ed affinita Terra proposte per la revisione.
Il kit nativo conserva quattro funzioni diverse: provocazione, difesa di gruppo,
protezione prolungata di un alleato e protezione finale con conseguenza personale.
Nessuna sostituzione di tecniche, cambio di valori o migrazione elementale applicata.

| Tecnica | Livello | Energia | Elemento proposto | Funzione da conservare |
|---|---:|---:|---|---|
| Rintocco Grave | 1 | 25 | Terra, danno | 0,70 ATK ad area, Provocato e ATK -10%; non riscrive bersagli gia scelti |
| Guardia degli Argini | 7 | 40 | Terra, protezione senza danno | Priorita +35, danni del party -30%, resistenza status +20%, niente critici da area per il round |
| Peso Condiviso | 14 | 60 | Terra, protezione senza danno | Trasferisce ad Arua il 75% dei danni diretti di un altro alleato per 2 round; Arua DEF +25% |
| Portatrice del Peso | 22 | 100 | Terra, protezione senza danno | Priorita +50, trasferimento dei danni diretti del gruppo con riduzione 50%, una sopravvivenza al letale e successiva Stremata |

- Attacco base senza elemento; Terra non impone evocazioni o nuovi poteri narrativi.
  Il gesto resta legato a scudo, mazza e rintocco. La matrice modifica il danno
  elementale, non moltiplica automaticamente 30/75/50% delle protezioni.
- Arua entra almeno al livello 6: Guardia richiede 7 e non e implicitamente
  disponibile nel reclutamento. Energia iniziale ordinaria 30: Rintocco e subito
  disponibile; Guardia richiede accumulo. Non dedurre un bug da questo solo costo.
- Le priorita favoriscono la protezione prima dei colpi, non sono garanzie assolute.
  I trasferimenti non ricalcolano una seconda DEF, non duplicano gli stati e non
  devono creare catene infinite; compatibilita con altre protezioni da collaudare.

### Diagnostica precedente alle correzioni

Quattro casi temporanei in Unity EditMode nel clone isolato: un positivo e tre
fallimenti contro il contratto della Combat System IT v1.6, sezioni Arua e stati.
`AruaDiagnostic.xml/.log` e sorgente riproducibile `AruaDiagnosticProbeTests.cs` in
cache di verifica; sonda rimossa dagli Assets del clone dopo la prova. Nessun test
rosso o altro script installato nel progetto sorgente. Fixture livello 30 con
100 Energia e sentinella duplicata in memoria con soli HP elevati; non un incontro
canonico, Play Mode/manuale o prova della futura matrice Terra.

- Passa: Rintocco conserva il bersaglio IA gia congelato; Provocato influenza la
  scelta singola successiva verso Arua nel caso coperto.
- Fallisce: Guardia dichiarata "per il round" e ancora attiva all'inizio del
  round 2, RemainingRounds=1. Stesso risultato per Peso della Portatrice e Fulcro
  del Peso: la durata ordinaria salta il round d'applicazione.
- Fallisce: dopo la scadenza effettiva di Portatrice nel round seguente non viene
  applicata Stremata. Lo stato e definito, ma manca la conseguenza nel ciclo coperto.
- Prima del nuovo bilanciamento correggere durata specifica delle due protezioni
  e conseguenza di Portatrice, con regressioni mirate. Non cambiare globalmente la
  durata degli stati: Marchio e gli altri effetti ordinari conservano i propri
  contratti. Le prove di cumulabilita/trasferimenti/boss e nuovi elementi restano
  aperte. Nessuna correzione runtime applicata in questa revisione.

### Correzioni approvate e verificate - 26 ottobre 2026

- `countApplicationRound` attivo soltanto su Guardia degli Argini, Peso della
  Portatrice e Fulcro del Peso. Le tre protezioni scadono alla fine del round
  d'esecuzione, senza modificare le durate ordinarie degli altri stati.
- Stremata viene applicata alla scadenza naturale del Fulcro o quando la sua
  protezione letale viene consumata; non viene duplicata a fine round. Copre il
  round successivo, mantiene DEF -25% e VEL -20% e non e rimovibile. Il consumo
  di altre protezioni a 1 HP non la applica.
- Undici casi permanenti in `AruaProtectionTests.cs`: scadenza delle due tecniche,
  conseguenze naturali/letali e non rimovibili, nessun effetto sulle altre
  protezioni, Provocato senza riscrivere bersagli congelati, durate ordinarie e
  applicazione del nuovo flag ai soli tre stati previsti. `AruaFixFocused.xml`
  11/11 e `AruaFixEditMode.xml` 529/529, zero skip; smoke generico e percorso
  Nuova partita/Celle/Ordalia/Patto/cura completa/Vene con save/load passati in
  Play Mode nel clone isolato (`AruaFixGeneric.log`, `AruaFixOrdeal.log`). Input
  simulati, non controller fisico, build esterna o nuovo collaudo integrale C1.
- Costi, percentuali e kit conservati. Terra/natura/classe restano proposte,
  non una migrazione implementata; combinazioni complete e boss ancora da
  collaudare. Profilo personale e asset estranei al fix preservati, nessun commit.

## Revisione Silar - proposta da approvare, 26 ottobre 2026

Classe Guaritore/Healer, natura Umana e affinita Philotes proposte. Fonti:
Combat System IT v1.6, sezioni Silar, cure/KO e regole comuni; Character IT v2.6,
scheda 05 e limiti delle tecniche. Quattro funzioni coerenti, nessuna sostituzione
o modifica dei valori proposta prima della verifica complessiva dei kit.

| Tecnica | Livello | Energia | Elemento proposto | Funzione conservata |
|---|---:|---:|---|---|
| Rammendo del Respiro | 1 | 25 | Philotes, senza danno | Cura 12% HP massimi + 0,95 TEC; Filo, 4% HP in due impulsi |
| Acqua Condivisa | 7 | 40 | Philotes, senza danno | Party: cura 7% HP massimi + 0,45 TEC; rimuove un comune per destinatario |
| Filo Non Reciso | 14 | 60 | Philotes, senza danno | Un alleato o se stesso: barriera 20% HP massimi + 0,80 TEC per 3 round; prima sopravvivenza al letale a 1 HP, poi termina |
| Richiamo dei Respiri | 22 | 100 | Philotes, senza danno | Una volta per battaglia: tutti i KO al 25%, al 50% se ne e rimasto uno solo; non Silar KO |

- Philotes come sostegno della vita, non potere sulle anime, immortalita o cura
  narrativa universale. Richiamo recupera KO tattici, non morti della storia.
  Acqua Condivisa conserva ampolle e gesto rituale: il nome non assegna da solo
  controllo dell'acqua o un secondo elemento. Attacco base senza elemento.
- La matrice del danno non moltiplica cure, percentuali di rianimazione o barriere.
  Eventuali modificatori espliciti di cura restano distinti. Nessuna nuova matrice
  o natura implementata da questa proposta.
- Cura base ripetibile, gratuita ma occupa l'azione: 12% HP massimi + 0,70 TEC,
  senza generare Energia. Rammendo aggiunge 0,25 TEC e Filo: identita distinta,
  non una quinta tecnica. Serve valutare il ritmo delle cure e dell'accumulo
  Energia nel gruppo, non aumentare costi o aggiungere danni per principio.
- Ingresso minimo 11: le prime due tecniche sono sbloccate, non Filo Non Reciso
  al 14 o Richiamo al 22. Nessuna di queste ultime diventa un prerequisito
  implicito del tutorial o dell'ingresso alla Cisterna.

### Diagnostica precedente alle correzioni

`SilarDiagnostic.xml/.log`: 14 casi Unity EditMode, 11 passati e 3 falliti.
Sonda temporanea nel clone isolato `c1-save-zbbJPe`, rimossa dopo la prova;
sorgente e meta archiviati nella cache di verifica fuori dagli Assets.
Definizioni native, party livello 30 e 100 Energia, sentinella duplicata solo
in memoria con HP elevati. Cura base provata a 30 Energia; barriere artificiali
isolano i tick di Filo dal danno dell'IA nativa, senza cambiare la cura.

- Passano: cura base per due round senza consumo/generazione Energia; formula,
  costo e bersaglio singolo di Rammendo; Acqua cura il gruppo e rimuove un solo
  comune a testa, conservando controllo/unico della fixture e non rianimando KO.
- Passano: barriera su un alleato o Silar stesso, importo e costo; tre round
  ordinari verificati con i tick nativi di barriera/stato. Richiamo con uno,
  due o tre KO applica le percentuali corrette, esclude Silar, non si ripete
  nella battaglia nemmeno ripristinando Energia; Silar KO non puo selezionarlo.
- Fallisce: Filo produce `1,1,1` impulsi alle fini round 1/2/3, contro `1,1,0`
  previsto. La durata ordinaria salta il round d'applicazione, ma la cura parte
  subito: occorre l'eccezione esplicita dei due impulsi.
- Falliscono due casi di cumulabilita: Filo Non Reciso insieme a Filo Intatto
  oppure al Fulcro del Peso evita due colpi letali consecutivi, entrambi a 1 HP.
  Nel secondo caso Fulcro e aggiunto come fixture nativa, non tramite nuova
  esecuzione integrata di Portatrice. Le fonti richiedono di non moltiplicare le
  sopravvivenze con protezioni sovrapposte; il consumo attuale e una per volta.
- Prossimo fix mirato proposto: due soli impulsi di Filo senza cambiare le durate
  ordinarie; un'attivazione condivisa delle protezioni letali gia sovrapposte,
  mantenendo le nuove applicazioni successive e il limite per battaglia del
  Talismano. Conservare Stremata di Arua e non introdurre un divieto permanente
  di riutilizzare Filo Non Reciso. Aggiungere regressioni prima della migrazione.
- Nessun runtime, asset nativo o test permanente modificato. Prove di dominio,
  non Play Mode/manuale, incontro C3 naturale, test di tutti i boss o della futura
  matrice. Ultimi 529/529 e Play Mode del fix Arua non ripetuti; non coprivano
  questi nuovi contratti. Modifiche locali e profilo personale preservati.

### Correzioni approvate e verificate - Silar, 26 ottobre 2026

- Riutilizzata `CountApplicationRound` su Filo: due impulsi del 4%, applicazione
  e round successivo, senza il terzo. Rinnovo della durata senza somma delle cure;
  durate ordinarie e protezioni Arua conservate. Le sole eccezioni esplicite del
  catalogo sono ora i tre stati Arua piu Filo, coperte dal test di esclusivita.
- Al primo danno letale non assorbito si consumano insieme le protezioni a 1 HP
  attive, compreso il Talismano. Non si consumano gli altri buff o le protezioni
  non letali, ne si spende il Talismano su assorbimento/scadenza. Nuova applicazione
  successiva di Filo Non Reciso ammessa, senza nuovo uso del Talismano nella stessa
  battaglia. Alla nuova battaglia il suo singolo uso riparte come previsto.
- Stremata applicata una volta quando il Fulcro si consuma insieme a Filo Non
  Reciso, anche con Talismano presente. Due casi integrati con cast nativi, IA e
  colpo della sentinella; barriera svuotata nella fixture per isolare il letale.
  Conservati anche gli undici casi Arua e i quattordici Energia/Marchio di Kaelo.
- `SilarTechniqueTests.cs`: 22 nuovi casi permanenti, inclusi i quattordici della
  sonda iniziale, ora verdi. `SilarFixFocused.xml` 22/22,
  `SilarFixFinalEditMode.xml` 551/551, zero skip, ripetuti sul runner finale.
  Smoke avanzato (`SilarFixAdvancedVerified.log`), generico
  (`SilarFixGeneric.log`) e percorso Nuova partita/Celle/Ordalia/Patto/cura
  completa/Vene con save/load (`SilarFixOrdeal.log`) passati in Play Mode.
- Runner avanzato aggiornato ai cinque prototipi richiesti senza imporre che
  siano l'intero catalogo, mantenendo i controlli delle tecniche e dei contenuti.
  Sessione di test inizializzata senza caricare salvataggi, come nel runner
  generico; nessun cambio della logica o delle scene di gioco. Tentativi iniziali
  conservati nei log, non difetti del fix Silar.
- Nessun cambio di costi, coefficienti, livelli, natura, elementi o schema save.
  Prove nella copia isolata, non controller fisico, build o percorso naturale C3.
  Modifiche precedenti e profilo personale conservati. Nessun commit/push.

## Revisione Tiria - proposta da approvare, 26 ottobre 2026

Classe Support gia impostata e conservata; natura Umana e affinita Aria proposte.
Fonti: Combat System IT v1.6, sezione Tiria e regole dei controlli; Character IT
v2.6, scheda 06 e limiti; RAT-CBT-COM-2026-09-15, COM-01 sugli effetti limitati
alle azioni pendenti. Il raccordo corrente prevale sulle vecchie indicazioni di
preview/intenzioni. Nessuna modifica di dati o bilanciamento da questa revisione.

| Tecnica | Livello | Energia | Elemento proposto | Funzione conservata |
|---|---:|---:|---|---|
| Nodo Sciolto | 1 | 25 | Aria, senza danno | Rimuove un controllo, anticipa di 25 Iniziativa l'azione pendente di un alleato; SCH +15 fino alla sua prossima azione |
| Laccio di Ritorno | 7 | 40 | Nessuno | 1,10 ATK fisico, Legato per 2 round; risposte ridotte dei boss conservate |
| Passi Concordi | 14 | 60 | Aria, senza danno | Party VEL +20%, SCH +10 per 2 round; primo rallentamento, immobilita o ritardo prevenuto per individuo |
| Via Aperta | 22 | 100 | Aria, senza danno | Rimuove controlli, riordina dopo Tiria gli alleati pendenti, +20 Energia ai gia attivi; immunita ai ritardi fino a fine round successivo |

- Aria esprime agilita e aperture, non un potere nuovo di volo, teletrasporto o
  controllo libero del vento. Il laccio resta un attrezzo fisico. Attacco base e
  Laccio senza elemento; non occorre rendere elementale ogni gesto del personaggio.
  Classe, natura, affinità e statistica di scaling restano aspetti distinti.
- Nessun moltiplicatore elementale su Iniziativa, Schivata, bonus VEL o Energia.
  Support con una tecnica offensiva/controllo, non una conversione in Attaccante.
  Conservare quattro funzioni, costi e coefficienti prima del bilanciamento globale.
- Ingresso minimo 16: Nodo, Laccio e Passi disponibili; Via Aperta al 22 non diventa
  un prerequisito dell'Archivio. Nessuna nuova battaglia tutorial o azione extra.
  Le eccezioni narrative di Coro/Nomi non diventano purificazioni universali.

### Diagnostica delle regole correnti

`TiriaDiagnostic.xml/.log`: 21 casi Unity EditMode, 12 passati e 9 falliti,
zero skip. Sonda temporanea nel clone `c1-save-zbbJPe`, rimossa dopo la prova;
sorgente/meta conservati in cache per riproduzione e futura trasformazione in
regressioni permanenti. Non e una nuova suite generale o prova Play Mode.

- Fixture: Tiria/Kaelo al 30, Arua/Silar all'1, per distinguere alleati gia attivi
  e pendenti; Energia 100 per Tiria, 30 per gli altri. Sentinella duplicata in
  memoria con soli HP 100000 e VEL 25; nel caso senza alleati pendenti VEL di
  Tiria posta a 1 nella fixture. L'elite C1 usata per Laccio ha resistenza azzerata
  soltanto nella copia in memoria per isolare la conversione, non testare la
  probabilita di resistenza o i contratti dei boss C4.
- Passano: Nodo applica pulizia di un solo controllo, +25 all'azione pendente e
  SCH iniziale, senza duplicare azioni o cambiare il bersaglio IA. Comuni/unici
  della fixture non vengono rimossi. Passi applica i bonus ai vivi e mantiene
  due round ordinari se la protezione non e consumata; carica distinta per alleato.
  Due casi Lucidita conservano la protezione generica dai controlli.
- Passano: danno fisico e costo di Laccio, Legato sul comune e conversione nativa
  del bersaglio elite. Non prova di ogni scheda boss o della futura matrice Aria.
- Passano: Via riordina solo i pendenti, +20 Energia solo ai gia attivi, niente
  azioni duplicate o nuovi bersagli nemici; rimuove controlli ma conserva comuni
  e unici, immunita fino alla fine del round successivo e nessun turno extra
  quando Tiria e ultima. Riscontri sul flusso attuale, non sull'intero C4.

Quattro difetti confermati, distribuiti nei nove casi falliti:

1. Nodo: SCH +15 resta dopo la prossima azione. Arua mantiene 17 invece di 2,
   Tiria su se stessa 39 invece di 24. Occorre una scadenza legata all'azione,
   senza cancellare bonus Schivata di altre fonti o la protezione appena applicata
   a Tiria stessa fino alla sua prossima azione.
2. Nodo sul destinatario gia attivo: nessun anticipo viene emesso nel round
   corrente, ma il modificatore persistente regala +25 all'Iniziativa del seguente
   (Kaelo 100 invece di 75). Il contratto corrente limita l'anticipo ai pendenti:
   rimuovere questo trascinamento, mantenendo il +25 sull'azione ancora valida.
3. Passi nega anche Legato, Silenzio e Stordito, fuori dalla lista consentita.
   Limitare la carica a rallentamento, immobilita e ritardo, senza restringere
   impropriamente Lucidita o le altre fonti con un diverso contratto.
4. La negazione di Passi rimuove l'intero stato: si perdono anche VEL +20% e
   SCH +10, sia sui controlli consentiti sia sul ritardo. Separare la singola
   carica dalla durata dei bonus, mantenendo rinnovo, scadenza e una carica per
   destinatario, non una sola per l'intero party.

I controlli in ingresso sono passati al vero filtro interno `TryApplyStatus`
tramite reflection; la negazione del ritardo tramite l'API nativa del combattente.
Non sono nuovi kit IA nemici o un collaudo di ogni attacco avversario. Ultimi
551/551 e Play Mode Silar non ripetuti: non coprivano questi nuovi contratti.
Nessun runtime, asset o test permanente modificato; profilo personale e lavoro
precedente preservati, nessun commit/push. Prossimo: correggere questi quattro
punti con regressioni, poi Jonah e migrazione concordata di nature/elementi.

### Correzioni approvate e verificate - Tiria, 26 ottobre 2026

- `EvasionUntilNextAction` aggiunto in coda a CombatModifierKind, senza rinumerare
  gli ID esistenti. Nodo usa questo bonus invece di quello a round: rimozione
  all'inizio della prossima azione del destinatario, anche bloccata; il cast su
  se stessa resta protetto fino alla successiva azione. Conservati i modificatori
  Schivata di altre fonti e la regola del valore piu forte, senza somma omologa.
- Eliminata soltanto la copia persistente del +25 Iniziativa da Nodo: resta lo
  spostamento della singola azione pendente. Nessun bonus al round seguente per
  chi ha gia agito, nessuna nuova azione o scelta IA.
- `NegateNextMovementControl` aggiunto in coda a StatusEffectKind e usato da Passi.
  Una carica nella sua istanza runtime, distinta da VEL +20% e SCH +10. Il filtro
  accetta rallentamento/immobilita dichiarati o ritardo; non Legato, Silenzio o
  Stordito. Classificazione sulla richiesta originale anche quando la Resistenza
  al Controllo la converte; nessuna immunita universale da una risposta ridotta.
- Durata ordinaria dei bonus conservata al consumo. Nuovo cast valido rinnova
  una carica senza sommare le statistiche; Ignore non riattiva una carica usata.
  Per un controllo compatibile viene usata prima la protezione circoscritta,
  conservando Lucidita/Talismano per un'altra occasione. Via Aperta rende immune
  al ritardo senza spendere Passi. Le protezioni generiche mantengono il contratto.
- Descrizioni e dettagli IT/EN allineati: scadenza sull'azione, non "1 round";
  stato della carica di Passi leggibile come disponibile o consumata. Nessun nuovo
  pannello o layout. Migrazione delle sole quattro chiavi mancanti nel builder
  esistente, eseguibile soltanto nella copia isolata. Sei tabelle UI trasferite
  selettivamente, precedenti voci/ID/metadati preservati con audit strutturato;
  backup e manifest in cache. Seconda esecuzione con 5385 hash Assets invariati.
- `TiriaFixFocused.xml` 38/38; `TiriaFixEditMode.xml` 591/591 senza skip, inclusi
  altri due casi sulle conversioni: 40 test permanenti, i 21 della sonda iniziale
  e 19 regressioni aggiuntive. Compilazione e dominio nel clone isolato. Smoke
  avanzato (`TiriaFixAdvanced.log`) e generico (`TiriaFixGeneric.log`) passati;
  Nuova partita/Celle/Ordalia naturale/Patto/Occhio/cura completa/Corte/Vene,
  incluso save/load e scrittura/riprova, passati (`TiriaFixOrdeal.log`). Input
  automatici nel clone isolato, non controller fisico.
- Fonte normativa e valori delle quattro tecniche conservati; nessuna migrazione
  delle nature, elemento Aria o schema save. Altri asset e profilo personale
  invariati rispetto all'inizio del fix. Non controller fisico, build esterna,
  percorso C4 naturale, tutti i boss o nuovo collaudo integrale C1. Nessun commit.

## Revisione Jonah - proposta da approvare, 26 ottobre 2026

Classe Support conservata. Proposta affinita Acqua; natura reale Demoniaca gia
concordata, non una trasformazione in Umano/ibrido dovuta alla sua apparenza.
Prima della rivelazione mostrare la conoscenza non verificata secondo la regola
generale sopra, non una falsa natura Umana o un indicatore esclusivo di Jonah.
Gate, nuova natura e affinita non sono implementati da questa revisione.

Fonti: Combat System IT v1.6, kit Jonah, costi impegnati e regole comuni;
Character IT v2.6, scheda Jonah e limiti; raccordo attuale per il flusso diretto.
Non reintrodurre intenzioni, anteprime o una conferma finale manuale del round.

| Tecnica | Livello | Energia | Elemento proposto | Funzione conservata |
|---|---:|---:|---|---|
| Consiglio del Re Caduto | 1 | 25 | Acqua, senza danno | Un altro alleato: ATT/VEL +20% per 2 round ordinari e prossima tecnica a -10 Energia |
| Marea Contraria | 5 | 40 | Acqua | 1,00 TEC d'area; ATT/VEL -15% per 2 round ordinari; -20 Iniziativa alle sole cariche nemiche ancora pendenti, con immunita rispettate |
| Dono del Naufrago | 9 | 60 | Acqua, senza danno | Un altro alleato: +45 Energia, cura del 15% HP massimi, Esposto per 2 round ordinari |
| Regno Sommerso | 13 | 100 | Acqua | 1,80 TEC d'area e un buff rimosso per nemico colpito; party vivo, Jonah incluso: ATT/DEF +15% per 2 round ordinari e +10 Energia |

- Acqua esprime marea, naufragio e regno sommerso; non aggiunge controllo libero
  dell'ambiente. Nessuna abilita contestuale esclusiva per Jonah. Attacco base
  senza elemento; la cura di Dono non impone un secondo elemento Philotes.
- Nessun moltiplicatore elementale su cure, ripristino Energia, bonus o ritardi.
  Costi, livelli, coefficienti e quattro funzioni restano invariati fino al
  bilanciamento globale; non convertire il Support in un nuovo Attaccante.
- Natura Demoniaca non implica Neikos, malvagita o una seconda matrice implicita.
  La nuova classificazione richiede il gate narrativo anche in schede, analisi
  e caricamento. Il vecchio enum e i tipi offensivi correnti restano per ora.
- Jonah resta controllato dal giocatore finche presente; Tiria lo sostituisce
  fuori combattimento prima dell'Archivio. Nessun supporto o crescita fuori scena
  dopo l'uscita, ne requisito di accesso affidato alle tecniche non sbloccate.

### Diagnostica delle regole correnti

`JonahDiagnostic.xml/.log`: 29 casi Unity EditMode, 22 passati e 7 falliti,
zero skip. Storico precedente al fix approvato sotto: i quattro difetti sono
ora risolti e coperti dalle regressioni permanenti. Solo clone isolato
`c1-save-zbbJPe`; sonda e meta archiviati in cache
fuori dagli Assets e rimossi dopo la prova. Nessun fix runtime o asset applicato.

- Fixture: Jonah/Arua al 30, Kaelo al 7; 100 Energia a Jonah, 30 agli altri salvo
  i casi di soglia/cap. Asset nativi, seme 7421; sentinella duplicata in memoria
  con soli HP 100000. Barriere artificiali proteggono il test dei cento round.
- Passano: Consiglio e Dono non selezionano Jonah; Consiglio modifica soltanto
  il destinatario, dura secondo i round ordinari, non somma applicazioni e usa
  una sola volta lo sconto gia disponibile. Attacco/Difendi/Cura non lo spendono.
  Uno sconto futuro non rende selezionabile una tecnica altrimenti inaccessibile.
- Passano: Dono cura il 15% rispettando Cure Ridotte, ripristina Energia con cap
  e applica Esposto per la durata ordinaria. Marea danneggia e indebolisce solo
  i nemici; ritarda preparazione/rilascio ancora pendenti, non tecnica ordinaria,
  azione gia eseguita o bersaglio immune. Per questi cinque casi la timeline viene
  predisposta tramite reflection: prova del filtro, non dell'intero ciclo IA.
- Passano: Regno danneggia solo i nemici e rimuove un positivo a testa tra quelli
  nativi provati, preservando negativi e buff alleati. Benefici ai soli alleati
  vivi, Jonah incluso, cap Energia e nessuna rianimazione o cura implicita.
  Non prova di ogni futura fonte di buff o di tutte le condizioni dei boss.

Quattro difetti confermati, distribuiti nei sette casi falliti:

1. **Costo gia impegnato ricalcolato.** Frattura scelta con 40 Energia, prima
   di ricevere Consiglio nello stesso round, costa poi 30 e consuma lo sconto.
   Risultato: 10 Energia rimasti e sconto perso; atteso 0 e nuovo sconto conservato
   per una selezione successiva. Congelare il costo usando soltanto i benefici
   disponibili all'impegno, senza ripristinare una conferma finale manuale.
2. **Supporto senza destinatario vivo consuma risorse.** Dopo accodamento valido,
   il KO di Kaelo e applicato nella fixture prima che Jonah esegua. Nessun ID di
   tecnica eseguita, ma Energia da 100 a 75/85 per Consiglio o 40/50 per Dono,
   senza/con sconto iniziale; anche lo sconto e rimosso. Validare i destinatari
   prima della spesa e conservare risorse su azione non eseguita, senza rianimare
   o retargettare arbitrariamente questi supporti.
3. **Indebolimenti omologhi sommati.** Marea e Rintocco nativi coesistono:
   -15% e -10% ATT producono -25%. Sentinella con ATT 16 passa a 12, contro 14
   atteso dal solo valore piu forte. Uniformare il calcolo fra fonti di stati
   e modificatori, mantenendo durate, componenti diverse e cap ordinari.
4. **Scadenza arbitraria dello sconto.** Il dato usa 99 round: dopo cento round
   senza tecniche il costo di Frattura torna a 40 anziche restare 30. E un caso
   limite, non una nuova regola di durata: lo sconto deve aspettare la prossima
   tecnica eseguita. Conservare non cumulabilita e consumo singolo.

### Pacchetto correttivo proposto e poi approvato

Correggere i quattro contratti sopra senza riscrivere il kit o anticipare la
migrazione di nature/elementi. Trasformare i 29 casi in regressioni permanenti,
con gli attuali sette rossi verdi; aggiungere regressioni su costi gia scontati,
nuovi sconti durante la risoluzione, azioni annullate e fonti omologhe miste.
Conservare furto/Energia impegnata, vecchi ID, limiti dei boss e auto-avvio.

Verifica prevista: suite EditMode completa, smoke avanzato e generico, percorso
Celle/Ordalia/Patto/cura completa/Vene con save/load e riprova. Prove di dominio
e input simulati distinti da controller fisico, C2 naturale e matrice futura.
Ultimi 591/591 e Play Mode Tiria non ripetuti in questa sola revisione e non
coprivano i nuovi difetti. Profilo personale e Assets conservati; nessun commit.

### Correzioni approvate e verificate - Jonah, 26 ottobre 2026

- Prezzo e istanza/versione dello sconto fotografati all'impegno del round.
  Nessuna nuova conferma manuale. Pagamento una sola volta, senza consumare uno
  sconto ricevuto o rinnovato dopo l'impegno. Azioni ricordate e ritorno alla
  selezione ricostruiscono il prezzo; un ammanco successivo non viene coperto
  retroattivamente da un nuovo sconto. Le cariche pagano alla preparazione,
  non al rilascio o una seconda volta quando vengono interrotte.
- Supporto privo di destinatario vivo: errore prima della spesa, sconto e uso
  della tecnica conservati, nessuna rianimazione o sostituzione arbitraria.
  Sconto consumabile senza scadenza a round; stesso enum e API pubblica esistente
  conservati, rimossa soltanto la durata fittizia 99 dal dato di Consiglio.
- Per le statistiche si sceglie il bonus positivo piu forte e il negativo piu
  forte tra stati/modificatori; i due segni si compensano, fonti omologhe non si
  sommano. Cap percentuali +/-30% conservati. ATT/DEF/TEC/VEL e valori piatti
  PRE/SCH coerenti, inclusa la scadenza sulla prossima azione di Nodo. Stati e
  modificatori conservano le proprie durate: scaduto uno stato piu forte,
  torna visibile l'effetto piu debole ancora attivo. Nessuna modifica ai valori
  di Rintocco/Marea o a regole particolari dei boss.
- Dettagli dello sconto in battaglia e Party allineati: prossima tecnica
  eseguita, valore -10 EN, non percentuale o durata 99. Due chiavi nuove IT/EN
  nelle collezioni esistenti. Sei tabelle trasferite dal clone con backup;
  audit strutturato conserva precedenti 233/248 voci per lingua, ID, metadati e
  altre proprieta. Seconda migrazione con 5387 hash Assets del clone invariati.
- `JonahTechniqueTests.cs`: 57 regressioni permanenti, i 29 casi diagnostici
  ora verdi piu 28 casi nuovi. `JonahFixInitialFocused.xml` 29/29,
  `JonahFixFocused.xml` 57/57, `JonahFixEditMode.xml` 648/648, nessuno skip.
  Nuove prove: rinnovi, blocco/annullamento, memoria, ritorno alla selezione,
  duplicati, costo zero, cariche native su sentinella predisposta in memoria,
  sei statistiche con stati sintetici misti, segni opposti, cap, scadenza della
  fonte piu forte, nuovo stato di battaglia, vecchi ID e descrizioni IT/EN.
- `JonahFixAdvanced.log` e `JonahFixGeneric.log` passati. `JonahFixStory.log`:
  Nuova partita/Celle, Ordalia naturale/Patto/Occhio/cura completa/Corte/Vene,
  save/load, reclutamento Jonah e ripetizione senza duplicazioni, prima pattuglia
  2v2 e ricompense/scrittura/riprova, fuga, sconfitta/checkpoint/retry passati.
  Input automatici, non controller fisico, nuovo percorso C2, build esterna o
  nuovo collaudo integrale C1. Nessuna matrice futura dichiarata verificata.
- Ispezione statica: nel motore corrente non e presente un effetto nativo di
  furto/drenaggio. Il prelievo diretto della fixture non collauda un ladro o il
  contratto completo di riserve/liberazione dopo KO; questi restano lavoro
  separato. Qui si rende stabile il prezzo, non si introduce un nuovo sistema
  generale di prelievi, Recidi o contabilita persistente.
- Undici file Assets esistenti previsti modificati e test/meta aggiunti;
  altri asset, recovery e sette file del profilo personale conservati, sorgenti
  condivisi identici alla copia verificata. Nessun cambio di costi, livelli,
  coefficienti, nature, elementi o schema save. Nessun commit/push.

## Migrazione nature/elementi approvata - 27 ottobre 2026

Il censimento C2-C5 viene rinviato: prima completare la migrazione del combattimento
presente e verificare il C1. Nessuna nuova rifinitura artistica in questo pacchetto.

- Natura biologica: Umano, Angelico, Demoniaco e i tre ibridi reali. Nessuna seconda
  matrice automatica del danno, bonus di appartenenza o doppio elemento implicito.
- Struttura distinta: organica, artificiale o manifestata. I costrutti non diventano
  una quarta natura. Conservata solo la precedente immunita al Sanguinante;
  altre resistenze specifiche dei profili restano quelle gia revisionate.
- Elementi: Fuoco, Acqua, Terra, Aria, Philotes (vita/vitalita), Neikos
  (morte/decadimento). Non riguardano moralita o anime. Attacchi non elementali
  neutri contro tutte le affinita, senza introdurre un elemento Fisico.
- Party: Kaelo Attaccante/Umano/Neikos, Arua Tank/Umana/Terra,
  Silar Healer/Umano/Philotes, Tiria Support/Umana/Aria,
  Jonah Support/Demoniaco/Acqua. Basi non elementali; Caccia colpisce prima
  senza elemento e poi Neikos. Le tecniche di sostegno hanno identita tematica,
  ma non applicano la matrice alle quantita curate, all'Energia o ai modificatori.
- Guardia/Guerriero: Terra, basi e colpi marziali non elementali. Regolatori:
  Acqua; Pulsatori: Aria. Sentinella prototipale: Terra/base non elementale.
  Scarico dell'elite della manutenzione resta esplicitamente non elementale.
- Talismani approvati: Frammento Bianco Fuoco/Aria -15%; Scaglia dell'Abisso
  Acqua/Neikos -15%; Pietra Nuda non elementale -12%. Nessuna origine separata
  angelica/demoniaca introdotta per mantenere vecchie resistenze.
- Stessi ID di oggetti/personaggi, quantita uniche, costi, statistiche, acquisizioni,
  kit e schema save 7. Enum e campi precedenti conservati per deserializzazione,
  non usati per attivare la vecchia matrice. La matrice nuova si applica una volta
  al colpo prima della redistribuzione; non di nuovo al danno trasferito.

Matrice approvata da `Proposta tabella dei rapporti.pdf` (attacco sulle righe):

| Attacco / Difesa | Philotes | Neikos | Fuoco | Acqua | Terra | Aria |
|---|---:|---:|---:|---:|---:|---:|
| Philotes | 0.5 | 0.5 | 0.5 | 2 | 2 | 1 |
| Neikos | 2 | 0.5 | 0.5 | 1 | 0.5 | 2 |
| Fuoco | 2 | 2 | 0.5 | 0.5 | 1 | 0.5 |
| Acqua | 0.5 | 1 | 2 | 0.5 | 2 | 0.5 |
| Terra | 0.5 | 2 | 1 | 0.5 | 0.5 | 2 |
| Aria | 1 | 0.5 | 2 | 2 | 0.5 | 0.5 |

### Conoscenza di Jonah

Il dato reale rimane Demoniaco; l'interfaccia usa Non verificata fino al flag
persistente `knowledge.nature.jonah`. Reclutamento, Patto e Occhio non lo
sbloccano. Il flag va assegnato dall'evento della rivelazione della Fossa/C5,
non anticipato nel C1. Party e ispezione condividono lo stesso filtro;
descrizioni e informazioni sui colpi di Jonah indicano Acqua. I vecchi save,
senza il flag, restano correttamente non informati. Nessun evento C5 inventato
nel C1 per considerare finita un'integrazione futura.

Verifiche ed esito del pacchetto sono mantenuti nella Nota operativa unica;
non usare i precedenti test dei kit come prova della matrice appena introdotta.

## Oggetti e contratti comuni - revisione del 27 ottobre 2026

Ambito approvato: consolidare la base comune e il combattimento del C1 prima
di HUD/minimappa; contenuti e regole locali C2-C5 si verificano nei rispettivi
capitoli. Nessun nuovo nemico, tecnica, fonte, prezzo o ribilanciamento numerico.

- Catalogo conservato: 17 Talismani e 14 consumabili. I tre cambi elementali
  della sezione precedente restano gli unici aggiornamenti ai loro effetti.
- Infuso e Sale eliminano rispettivamente uno/tutti gli effetti negativi comuni,
  non Vigore, Protetto, Lucidita o altri positivi. Controlli e designazioni uniche
  conservano il proprio gruppo. Un solo modificatore comune significa uno,
  non la rimozione di tutti con un conteggio visualizzato di uno. Lo stesso
  contratto e riusato dalle tecniche di purificazione; PRE/SCH negative incluse.
- Borsa mostra destinatari con un effetto possibile. KO prima dell'esecuzione,
  Energia/HP gia pieni, effetto non piu presente o scorta mancante non concedono
  benefici gratuiti e non consumano l'oggetto. Le rianimazioni restano distinte;
  una rianimazione di gruppo non deve ignorare proprio i KO. Una Borsa per round.
- Il medesimo comando risolto non si esegue due volte. Un KO annulla il comando
  allora pendente anche se il personaggio viene rianimato prima del suo turno;
  nuova opportunita dal round successivo, non una resurrezione del vecchio comando.
- Riserva comune derivata dai costi congelati: nessuna spesa alla prenotazione;
  `GetReservedEnergy` / `GetFreeEnergy` e `DrainEnergy` proteggono soltanto i costi
  pendenti, simmetricamente per party e nemici. `SpendEnergy` resta per costi e
  perdite esplicite, non e un furto mascherato. `CancelPendingAction`, KO,
  esecuzione fallita, ritorno alla selezione ed esiti liberano la riserva senza
  rimborsi fittizi. Cariche gia pagate non prenotano un secondo costo al rilascio.
- Un prelievo colpisce solo il libero; il destinatario del trasferimento riceve
  soltanto quanto sottratto, entro il massimo. L'API e il contratto condiviso,
  non l'implementazione anticipata del Drenatore, di Recidi o delle macrofasi.
- Nessun nuovo campo persistente o migrazione save: riserve e revisione del KO
  sono stato transitorio della battaglia. Nessun cambiamento artistico in questo
  pacchetto; risultati delle prove nella Nota operativa.

## Completamento verificabile

Compilazione e test di regressione; casi mirati per i tre interventi sulle tecniche,
IA stabile su Back, memoria che non accoda azioni, vincoli Borsa/Fuga e input
duplicato. Play Mode 1v1-4v4 e percorso reale Nuova partita-Celle-Ordalia-Patto-Vene,
con HP e salvataggio/riprova coerenti. Distinguere input simulato da controller fisico.
