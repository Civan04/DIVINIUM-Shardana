# Dalla riva a Sa domu: storyboard e copione italiano

2 dicembre 2026. Revisione 22. **Storyboard e copione approvati dall'autore con "approvo questo storyboard"; integrazione ancora da eseguire.** Sono approvati direzione, battute, emozioni e montaggio descritti qui; durate e composizione vanno verificate sul modello definitivo. La scrittura di questo documento non ha modificato PDF, scene, modelli, dialoghi runtime, traduzioni o salvataggi.

Il collegamento tecnico r21 non conclude il lavoro artistico: l'Atlantide attuale è uno studio volumetrico. Prima di girare la sequenza finale servono il modello definitivo della città e le inquadrature costruite su quel modello. Il titolo piccolo nello spazio 3D è una soluzione da sostituire, non il risultato finale approvato.

## 1. Arco del segmento

La riva chiude la fuga; Mari Ermi trasforma l'urgenza di fuggire nel bisogno concreto di fermarsi. La casa viene scelta perché può dare riparo, non perché il gruppo ne conosca i proprietari. La sera Jonah propone una direzione; Kaelo accetta di ascoltare, non di consegnargli ogni decisione. Il mattino rende visibile questa piccola scelta e conclude la build del capitolo 1, senza fingere di concludere l'intera storia.

La serata conserva il proprio evento di chiusura narrativa del capitolo. Il mattino è il raccordo conclusivo già previsto: non un nuovo capitolo giocabile, una seconda ricompensa o una seconda chiusura della missione.

### Vincoli di continuità

- Benda sempre presente. Kaelo non descrive colori, guglie o tetti come se avesse recuperato la vista ordinaria. La panoramica è rivolta al giocatore; la Percezione non legge ricordi, nomi o intenzioni.
- Jonah è una presenza fisica. Non si identifica con la voce del Patto, non rivendica il potere e non rivela la propria natura. Nessuna luce minacciosa, sorriso alla camera o inquadratura da antagonista dopo le sue risposte.
- Gli abitanti di Mari Ermi sono assenti da molti anni; il villaggio comprende case e luoghi di lavoro, non una singola abitazione. Non viene spiegato in C1 perché sia stato abbandonato, né vengono identificati i vecchi occupanti della casa.
- Nessuna anticipazione di Mèris, Vepar, esperimenti, Mal di Ventre o Accordo. L'eventuale legame futuro con il villaggio rimane da sviluppare nel capitolo dedicato.
- La riva è una scena isolata: niente nuoto libero o tratto pedonale fino al villaggio. Dopo l'ellissi il gioco riprende nella piazza di Mari Ermi.
- Gregge verso Salinas de Putzu Idu e strada chiusa verso Memòria de Maimoni conservano il ruolo attuale. Le ispezioni restano facoltative: non occorre visitare entrambi i blocchi per scegliere la casa.
- Nessuna scelta di risposta o statistica di fiducia nuova. Questa conversazione rimane lineare; l'autonomia di Kaelo emerge dalle parole e dalla sua decisione.

## 2. Storyboard della riva

Durate indicative, da misurare sul modello definitivo. I tempi delle battute dipendono dalla lettura e dalle impostazioni di avanzamento del giocatore. Le indicazioni non sono testi da mostrare nell'HUD.

| Quadro | Immagine e movimento | Dialogo e suono | Durata indicativa |
|---|---|---|---|
| R01 | Nero dopo l'uscita dalle Vene; poi dissolvenza sull'acqua bassa. Nessuna nuova schermata di caricamento. | Il rumore idraulico si attenua, se disponibile fra i suoni approvati. Nessuna voce narrante. | 1-2 s di nero, reveal morbido |
| R02 | Campo ampio dalla riva, poco sopra l'acqua. Kaelo e Jonah vicini nella parte bassa dell'immagine, Atlantide enorme sullo sfondo. Il corpo umano è il riferimento di scala. | Un momento senza parole. Vento/acqua solo da risorse approvate; la comprensione non dipende dall'audio. | 3-4 s |
| R03 | Stessa composizione, stabile. La città resta dominante; i due uomini non diventano primi piani a ogni battuta. Busti e pannello ordinario accompagnano D01. | D01 completo. Pausa breve dopo la risposta sull'alba, senza animazioni o timer da superare. | Lettura del giocatore |
| R04 | Il pannello e i busti scompaiono. Lenta salita e inclinazione della camera verso il cielo: città nella metà inferiore, personaggi che escono dolcemente dal margine basso. Niente zoom brusco o cambio di focale vistoso. | La musica può aprirsi, ma non viene composta o approvata una nuova traccia in questa revisione. | 3-4 s |
| R05 | Il logo emerge da dietro la silhouette di Atlantide e diventa grande al centro dell'immagine. La città rimane leggibile sotto il titolo. | Solo immagine e musica. Niente dialogo, premi, minimappa, didascalia o slogan sovrapposti. | 2-3 s di emersione, almeno 3 s di lettura |
| R06 | Dissolvenza nera; ellissi del cammino. Si apre il villaggio, non un corridoio da percorrere fra le due località. | Nessun resoconto recitato del viaggio. Eventuale raccordo musicale senza nuovo stacco-premio. | Fade e tenuta da montaggio |

### Composizione del titolo

Il logo non è un'insegna sospesa nel mondo. È grafica di titolo: l'illusione di emergere dietro la città può usare una maschera di profondità durante l'ingresso, ma la sua dimensione finale deve essere controllata nello spazio dello schermo, non dalla distanza fisica da un enorme SpriteRenderer.

- Centro orizzontale a metà dell'area sicura; centro verticale vicino al 45% dell'altezza dall'alto.
- Obiettivo iniziale: larghezza 50-60% dell'area utile, con limite di altezza intorno al 30%. Su ultrawide conta anche l'altezza: non allargare il marchio fino a coprire tutta la città.
- Il logo arriva nel cielo libero, non sopra le guglie. La camera prepara quello spazio prima dell'emersione; nessuna compenetrazione finale con gli edifici.
- Usare il logo originale e i suoi colori, non ridisegnarlo. Escluderlo dalla foschia del mondo; eventuale ombra/contorno molto lieve serve soltanto alla leggibilità.
- Le bocche delle Vene rimangono sull'anello esterno di Atlantide, non vengono ricostruite sulla riva per questa inquadratura. Ingombro di 8 km, assi e satelliti approvati non cambiano.
- Riduci movimento: campo panoramico stabile e comparsa morbida del titolo già nella posizione finale. Nessuna salita obbligatoria o flash.
- Salta scena usa il binding effettivo. Il trattamento del titolo e dell'ellissi rimane unico e durevole; saltarli non assegna o perde ricompense.

## 3. Copione

Gli ID D01-D08 e i codici di battuta sono **editoriali**, non nuovi ID runtime o chiavi di localizzazione. La corrispondenza con gli owner esistenti è registrata nel JSON associato. `Neutral`, `Happy`, `Sad` e `Angry` usano l'enum già disponibile; la sfumatura recitativa è nelle note, non richiede nuove emozioni nel sistema.

Tutte le conversazioni usano il pannello dei dialoghi e i busti, senza slideshow sostitutivi o sfondi illustrati. Le transizioni nere riguardano il cambio di luogo o l'ellissi, non ogni cambio di parlante. I busti mancanti restano da realizzare; non si promettono animazioni facciali non disponibili.

### D01. Sulla riva, all'alba

**Ingresso:** primo arrivo dopo l'uscita registrata dalle Vene. I due sono già vicini nell'acqua bassa; non si mostrano nuoto o una nuova caduta. Kaelo orienta il viso verso Jonah, poi verso lo spazio aperto. Nessuno gli toglie la benda.

| ID | Personaggio | Emozione | Battuta |
|---|---|---|---|
| D01.01 | Kaelo | Neutral | È già mattina? |
| D01.02 | Jonah | Neutral | Sta sorgendo il sole. |
| D01.03 | Kaelo | Sad | Pensavo che non sarei più uscito. |
| D01.04 | Jonah | Neutral | E invece eccoci. |
| D01.05 | Kaelo | Neutral | Atlantide è ancora vicina? |
| D01.06 | Jonah | Neutral | Sì. Ma adesso possiamo allontanarci. |

**Pause:** dopo D01.02, circa 1-1,5 s di quiete. D01.03 è sollievo ancora fragile, non un pianto. D01.04 è calda ma contenuta, non trionfale. Alla fine Jonah accenna la direzione della riva, senza muovere il gruppo prima della comparsa del titolo.

Le prime quattro battute conservano letteralmente il testo attuale. D01.05-06 legano il pericolo ancora vicino alla successiva ellissi. Nessuna battuta attribuisce a Kaelo la vista della città.

**Descrizione accessibile alternativa, non pronunciata:** All'alba, Kaelo e Jonah sono nell'acqua bassa presso la riva. La mole di Atlantide domina il panorama. Dopo il loro scambio, il titolo emerge sopra la città.

Questa descrizione non va stampata obbligatoriamente sopra il momento panoramico. L'eventuale canale accessibile va verificato in produzione; non viene dichiarato già implementato.

### D02. Arrivo a Mari Ermi

**Regia:** dopo il nero, dettaglio di un sentiero consumato e di una recinzione interrotta; breve apertura sulla piazza, il mercato vuoto e le case in condizioni diverse. Bastano due inquadrature, senza un tour di tutti gli edifici. Il movimento si ferma prima che inizi il testo. È sempre il primo giorno, non il mattino successivo alla notte a Sa domu.

| ID | Personaggio | Emozione | Battuta |
|---|---|---|---|
| D02.01 | Jonah | Neutral | Mari Ermi. |
| D02.02 | Kaelo | Neutral | Non sento nessuno. |
| D02.03 | Jonah | Neutral | Non vedo nessuno. Alcuni tetti sono già venuti giù. |
| D02.04 | Kaelo | Neutral | Da quanto è vuoto? |
| D02.05 | Jonah | Neutral | Non lo so. L'erba è entrata anche nelle case. |
| D02.06 | Kaelo | Neutral | Sarà rimasto un posto dove fermarsi. |
| D02.07 | Jonah | Neutral | Cerchiamone uno con un tetto che regga. |
| D02.08 | Kaelo | Neutral | E controlliamo che non ci sia nessuno. |

**Esito:** restituzione del controllo nella piazza, con Jonah al seguito. Obiettivo di riparo, nessun censimento obbligatorio delle abitazioni. Si può raggiungere direttamente la casa candidata oppure esplorare i passaggi accessibili.

La risposta di Jonah non stabilisce un numero di anni né una causa dell'abbandono. Le tracce di pesca e di lavoro agricolo si leggono nell'ambiente; non serve un monologo sulla vecchia economia del villaggio.

### D03. Il gregge, facoltativo

**Ingresso:** soltanto se il giocatore raggiunge il blocco prima della scoperta della casa. Il gregge deve essere già visibile. Non è un incarico per liberare la strada.

| ID | Personaggio | Emozione | Battuta |
|---|---|---|---|
| D03.01 | Kaelo | Neutral | È tutta occupata? |
| D03.02 | Jonah | Happy | La strada, sì. E non credo che il gregge abbia fretta. |
| D03.03 | Kaelo | Neutral | Nemmeno io, se troviamo dove sederci. |

`Happy` è un sorriso appena accennato, non una risata. I testi attuali sono conservati. Dopo la scoperta della casa non ripetere una battuta come se il gruppo cercasse ancora un riparo: basta il riscontro breve del passaggio occupato.

La strada per Memòria de Maimoni mantiene una descrizione indipendente di chiusura, senza inventare frane, permessi, nemici o oggetti necessari per aprirla.

### D04. La casa scelta

**Ingresso:** interazione volontaria con la casa candidata H1. Chiamata dalla soglia, attesa, controllo dell'interno; il rifugio viene scelto nella scena. Le altre abitazioni non diventano pulsanti di una selezione immobili e non richiedono tre ispezioni finte.

| ID | Personaggio | Emozione | Battuta |
|---|---|---|---|
| D04.01 | Kaelo | Neutral | C'è qualcuno? |
| D04.02 | Jonah | Neutral | Non risponde nessuno. Il tetto sembra reggere. |
| D04.03 | Kaelo | Neutral | Sai di chi è? |
| D04.04 | Jonah | Neutral | No. |
| D04.05 | Kaelo | Neutral | Non spostiamo più del necessario. |
| D04.06 | Jonah | Neutral | Basta liberare un angolo e chiudere la porta. |
| D04.07 | Kaelo | Neutral | Allora ci fermiamo qui. |

**Pause e gesti:** almeno 1 s senza risposta dopo la chiamata; Jonah controlla copertura e pavimento, Kaelo segue il bordo dello stipite con la mano. Nessuna lettera, nome, tomba, rivelazione attraverso la Percezione o titolo di proprietà.

**Esito:** scelta di questa casa e scoperta registrata, non già abitabilità, cura, viaggio rapido o fondazione della ribellione. L'entrata nell'interno continua a usare un fade nero. Prima di implementare la regia si raccordano soglia esterna e scena interna senza interrompere una conversazione per mostrare un caricamento.

### D05. Un posto per la notte

**Azione prima del dialogo:** un breve montaggio mostra entrambi liberare il passaggio, spostare ciò che intralcia e sistemare due giacigli con ciò che il layout rende disponibile. Niente materiali da raccogliere o comprare. Lo stacco verso la luce serale è un'ellissi, non un orologio da attendere.

| ID | Personaggio | Emozione | Battuta |
|---|---|---|---|
| D05.01 | Jonah | Neutral | Per stanotte dovrebbe bastare. |
| D05.02 | Kaelo | Neutral | Siediti anche tu. |

I testi sono conservati. Le pose sedute devono restare ferme: non ripetere un ciclo in cui il personaggio si siede e si rialza. Se mancano gesti 2D di lavoro, montare inquadrature degli oggetti spostati e movimenti semplici già disponibili, senza spacciare gli idle per nuove animazioni completate.

L'abitabilità rende disponibile il servizio gratuito esistente. Una prima sosta effettiva conserva il proprio evento di recupero; non significa avere già dormito tutta la notte. Solo dopo si apre D06. Cure e rimozione degli stati seguono il servizio reale, non le parole pronunciate o il solo cambio di luce.

### D06. La sera, a Sa domu

**Regia:** i due siedono nello stesso spazio, senza tavolo di comando, mappa di guerra o bandiera. Luce calda contenuta da una fonte dell'interno; niente accensione automatica dell'intero villaggio. Un campo a due e due inquadrature moderate bastano. Cambiare inquadratura nei punti di svolta, non a ogni frase.

| ID | Personaggio | Emozione | Battuta |
|---|---|---|---|
| D06.01 | Kaelo | Neutral | Perché sei rimasto con me? |
| D06.02 | Jonah | Neutral | Ci siamo aiutati. Mi sembrava un buon motivo. |
| D06.03 | Kaelo | Neutral | Nelle Vene serviva a entrambi. Adesso sei fuori. |
| D06.04 | Jonah | Neutral | Atlantide è ancora lì. |
| D06.05 | Kaelo | Neutral | Tu non volevi soltanto uscirne. |
| D06.06 | Jonah | Neutral | No. |
| D06.07 | Kaelo | Neutral | Che cosa vuoi fare? |
| D06.08 | Jonah | Angry | Voglio che Cleito non possa più decidere chi esce vivo da quell'Arena. |
| D06.09 | Kaelo | Sad | Mi hanno detto che avrei dovuto esserne felice. |
| D06.10 | Jonah | Neutral | Non sono loro a scendere nell'Arena. |
| D06.11 | Kaelo | Angry | Io non torno a farmi ammazzare. |
| D06.12 | Jonah | Neutral | Non te lo sto chiedendo. |
| D06.13 | Kaelo | Neutral | E allora che cosa mi stai chiedendo? |
| D06.14 | Jonah | Neutral | Vieni a Salinas de Putzu Idu. Possiamo cercare provviste e parlare con chi ci vive. |
| D06.15 | Kaelo | Neutral | Per fare cosa? |
| D06.16 | Jonah | Neutral | Per sapere che cosa succede fuori da quelle mura. Non ti chiedo di prendere posizione stanotte. |
| D06.17 | Kaelo | Neutral | Domani vengo con te. Il resto lo decido dopo. |
| D06.18 | Jonah | Neutral | D'accordo. |

**Pause:** dopo D06.06 e prima di D06.08, brevi pause naturali, circa 0,7-1 s. Dopo D06.09 la camera resta su Kaelo prima della risposta: non serve un flashback dell'Ordalia. D06.08 è rabbia trattenuta, non una rivelazione demoniaca. A D06.12 Jonah smette di insistere con il corpo, non si avvicina minacciosamente. L'ultima risposta non certifica la sua sincerità.

Kaelo racconta qualcosa detto pubblicamente dalla guardia: Jonah non risponde a un pensiero e non cita parole private del Patto. Non vengono spiegati il sistema delle selezioni, le prove di Salinas, i futuri compagni o un piano per espugnare Atlantide. Le provviste sono un motivo per cercare persone, non oggetti consegnati dal dialogo.

**Chiusura della serata:** il pannello si chiude; breve campo fermo sui due e sulla stanza. Dissolvenza nera. Nessun riepilogo recitato "Una notte al riparo" è necessario se la scena lo mostra già. La sequenza esistente registra la serata una sola volta; il riposo non viene riassegnato e Salinas non si apre durante la notte.

### D07. Il mattino seguente

**Regia:** stessa stanza, luce del mattino. I due sono già svegli; eventuale alzata avviene una sola volta, con input bloccato fino alla posa in piedi. Questo è il nuovo giorno narrativo, distinto dall'arrivo a Mari Ermi del giorno precedente.

| ID | Personaggio | Emozione | Battuta |
|---|---|---|---|
| D07.01 | Jonah | Neutral | Hai dormito? |
| D07.02 | Kaelo | Neutral | Abbastanza. Sei già pronto? |
| D07.03 | Jonah | Neutral | Sì. Se il passaggio è libero, possiamo partire. |
| D07.04 | Kaelo | Neutral | Allora controlliamolo. |

Il controllo torna al giocatore per uscire dalla casa e raggiungere il crocevia a piedi. Nessun trasferimento automatico, rifornimento gratuito o livello assegnato dalle battute. Jonah non dichiara dall'interno che il gregge è scomparso: lo si constata sul posto.

### D08. La strada aperta

**Ingresso:** il giocatore arriva al punto da cui il passaggio verso Salinas è davvero visibile. Il riscontro funziona anche se D03 non è mai stato attivato. La strada per Memòria de Maimoni rimane chiusa.

| ID | Personaggio | Emozione | Battuta |
|---|---|---|---|
| D08.01 | Jonah | Neutral | Il passaggio per Salinas de Putzu Idu è libero. |
| D08.02 | Kaelo | Neutral | Andiamo. Voglio sentire che cosa hanno da dire. |
| D08.03 | Jonah | Neutral | D'accordo. |

**Finale della build C1:** finito il dialogo, qualche passo dei due lungo la direzione già aperta. La camera rimane indietro, senza caricare il percorso o gli incontri del capitolo successivo. Fade nero e titoli di coda della build del capitolo 1. Nessun boss, nuova voce, scena dopo i titoli o rivelazione conclusiva aggiunti per creare artificialmente un cliffhanger.

Non mostrare in un pannello di dialogo del mondo "Fine del prototipo". L'eventuale informazione sulla portata della build appartiene alla presentazione finale, fuori dalla finzione. Il contenuto nominale e le attribuzioni dei titoli si verificano nel pacchetto di chiusura: qui ne vengono definiti collocazione e raccordo, non crediti inventati.

La continuazione della campagna completa rimarrà manuale verso Salinas. Per la consegna C1 il punto di ripresa deve essere stabile prima della sequenza finale, senza rilanciare automaticamente i titoli a ogni caricamento o permettere l'accesso a una scena inesistente. Questa politica richiede un raccordo produttivo esplicito, non un flag globale aggiunto dal copione.

## 4. Testi di servizio e condizioni

Questi testi sono UI o riscontri ambientali, non frasi pronunciate. Niente tasti fissi nelle stringhe: i comandi usano binding e icone effettivi. Le etichette delle località sono complete nei menu, nelle missioni e nei riscontri.

| ID editoriale | Momento | Testo proposto |
|---|---|---|
| U01 | Dopo D02, obiettivo | Trova un riparo a Mari Ermi. |
| U02 | Descrizione dell'obiettivo | Esplora il villaggio e cerca una casa in condizioni sicure. |
| U03 | Interazione con H1 | Esamina la casa |
| U04 | Prima del mattino, riscontro del gregge | Il gregge occupa il passaggio per Salinas de Putzu Idu. Per ora non si passa. |
| U05 | Riscontro Maimoni | Il passaggio per Memòria de Maimoni è chiuso. |
| U06 | Scoperta della casa registrata | Sa domu de Mari Ermi |
| U07 | Comando di preparazione | Prepara il rifugio |
| U08 | Servizio disponibile | Puoi riposare qui gratuitamente. |
| U09 | Comando di riposo | Riposa |
| U10 | Dopo D07, obiettivo | Raggiungi il crocevia. |
| U11 | Presentazione finale, fuori dal mondo | Capitolo I completato |

U08 non sostituisce la descrizione completa del servizio e non cambia i suoi effetti reali. Conferme, errori di scrittura e raccolta dei premi continuano a usare i sistemi esistenti. Non si propone qui una seconda missione di fuga o una ricompensa nuova.

## 5. Raccordo tecnico da realizzare dopo l'approvazione

1. Conservare gli ID delle conversazioni e i GUID degli asset esistenti; mappare le battute editoriali prima di aggiornare le chiavi. Le righe conservate letteralmente possono mantenere le chiavi attuali. Non riassegnare una chiave a un altro parlante o significato per comodità.
2. Aggiornare le istruzioni obsolete della casa isolata e della fine prototipo. Soglia, scoperta, allestimento, primo recupero, serata e mattino restano esiti distinti dei rispettivi owner; nessuna azione è eseguita da una frase di Jonah.
3. Conservare grant d'uscita e inventario, incluso il Piccolo peso inciso. Nessuna cura implicita sulla riva, all'arrivo al villaggio o entrando dalla porta.
4. Non riprodurre D02, D04 o D06 al semplice ritorno o ricaricamento dopo il loro completamento. Le ispezioni dei percorsi non possono diventare prerequisiti mancanti per chi è andato direttamente alla casa.
5. Attivare camera e input di esplorazione solo quando il tratto di regia è terminato. Nessuna doppia istanza di Jonah, nessun passo aggiuntivo dei compagni e nessun ritorno dalla casa con la camera dentro un muro.
6. La notifica EXP delle Vene, se ancora dovuta, compare in un momento libero nel villaggio dopo D02. Non sopra logo, busti o prima lettura del luogo. Il messaggio mostra soltanto il premio già registrato.
7. Inglese dopo approvazione del copione italiano. Non copiare le righe italiane negli englishFallback dichiarandole tradotte.
8. Verificare regia normale e Riduci movimento, 16:9 e ultrawide, skip, interruzione, errore di scrittura e reload. I collaudi r21 certificano il vecchio raccordo tecnico, non questo nuovo copione o queste camere.

### Ordine di produzione

Approvazione del presente storyboard e delle battute; modello definitivo di Atlantide basato sugli artwork; regia finale della riva e del titolo; aggiornamento del villaggio e dell'interno di Sa domu; integrazione del copione e traduzione; mattino, titoli della build e prova completa C1. I busti e gli altri sprite definitivi vengono inseriti quando l'autore li realizza, senza dichiararli prodotti da questo documento.

## 6. Fonti e autorità

Le decisioni esplicite più recenti dell'autore prevalgono sui vecchi raccordi: Mari Ermi è un villaggio abbandonato misto, la casa si sceglie in scena; riva isolata con ellissi; città da completare; titolo grande e centrale dopo il dialogo; copione riscritto fino alla chiusura C1. L'approvazione successiva dell'autore riguarda questo storyboard e copione, non certifica asset artistici o comportamenti runtime ancora da realizzare.

- Narrative & Dialogue Bible IT v1.1, pp. 41-48: limite informativo, alba, dialoghi originari, casa, sera e mattino. La vecchia prosecuzione pedonale dopo il logo e la casa isolata sono superate dalle decisioni successive; non viene modificato il PDF.
- Character Bible IT v2.6, pp. 5-9: voce concreta di Kaelo, benda, autonomia, voce fisica di Jonah distinta dal Patto; nessuna identità rivelata in C1. I vecchi riferimenti al roster temporaneo non sovrascrivono le decisioni successive dell'autore.
- Rebirth Concept Bible IT v0.1, pp. 3 e 6: possibile legame fra Mari Ermi e Mèris ancora non definito. Non viene trasformato in una prova o rivelazione nei dialoghi.
- [Copione delle Vene](../Dialoghi_Vene_IT_2026_11_06.md): continuità immediata del rapporto e dell'aiuto reciproco, senza nuova fiducia totale.
- [Integrazione r21](Mari_Ermi_21_Campagna.md), [montaggio r15](Mari_Ermi_15_Montaggio.md), [vegetazione r20](Vegetazione_20.md): stato reale del progetto distinto dalla proposta.

I tre PDF originali si trovano nella cartella autoriale `DOCUMENTI` del disco esterno; i relativi percorsi e le pagine consultate sono registrati nel JSON associato. Il documento strutturato è [Riva_SaDomu_22_Storyboard_Dialoghi.json](Riva_SaDomu_22_Storyboard_Dialoghi.json): stesse battute, emozioni, owner di riferimento e testi UI, non un asset runtime da importare automaticamente.
