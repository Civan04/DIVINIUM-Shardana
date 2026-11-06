# Base condivisa - Nuovi kit e progressione

5 novembre 2026. **Base condivisa integrata e verificata:** otto profili con crescita 1-100, venti nuove tecniche, selettori e IA dedicata dei leader. Approvati natura e ruoli descritti sotto, Sòria Aria, Còren Fuoco, Mèris Acqua, Marbas Philotes e Vepar Neikos. Dati trasferiti dalla copia Unity verificata; nessun nuovo stato, incontro o reclutamento di campagna. I nomi propri dei tre compagni restano quelli di lavoro del concept. Evidenze quantitative e integrale C1 nella Nota operativa; non una certificazione degli incontri C2-C5 ancora da produrre.

## Fonti e confini

Letto integralmente il concept italiano 0.1 del 29 ottobre, comprese le sezioni 02-05 su antagonisti, cast, classi, capacita ambientali e continuita. Fonte: [Rebirth Concept Bible](</mnt/01DA36695086D2D0/Documenti/UNIVERSITÀ/DIVINIUM SHARDANA/DOCUMENTI/DIVINIUM_SHARDANA_Rebirth_Concept_Bible_IT_v0_1.pdf>). Il PDF resta esplorativo: le scelte accolte nelle conversazioni successive non ratificano automaticamente ogni dettaglio.

Prima dell'integrazione il censimento locale confermava cinque definizioni giocabili e venti tecniche principali: Kaelo, Jonah, Arua, Silar e Tiria. Kit e livelli 1-30 conservati; completato il segmento 31-100 come nell'addendum. Natura visibile/vera e rivelazione di Jonah restano invariate; Sostenere e la sua uscita tardiva richiedono il pacchetto narrativo, non una tecnica di combattimento aggiuntiva.

I personaggi nuovi con un ruolo combattivo individuabile nel concept sono tre compagni (Sòria, Còren, Mèris) e due antagonisti (Marbas, Vepar). Ricevono qui quattro tecniche ciascuno; per i leader anche una politica decisionale, non uno scontro completo. Quattro tecniche per leader sono una scelta di questo primo repertorio, non un limite generale dei boss. Caliel, Chamuel, Cleito, Leviatano e gli altri avversari gia normati non vengono ristrutturati.

Parametri strutturati: [contratto JSON](Kit_Mancanti_Rebirth_Contratto_IT_2026_11_04.json). Il JSON e il riferimento numerico; queste sezioni ne spiegano la semantica e i vincoli. `status` e `runtimeImport` identificano l'integrazione completata. Il gioco usa gli asset nativi, non carica il JSON all'avvio. Il builder esplicito unisce `techniqueDefaults`, `hitDefaults` ed `effectDefaults` alle schede; selettori e politiche IA sono collegati al motore comune.

## Classi, nature ed elementi

| Personaggio | Classe | Natura | Risonanza e stato | Distinzione dal cast attuale |
|---|---|---|---|---|
| Sòria | Healer | Umana, corpo organico, dal concept | Aria, approvata | Recupero immediato e vento costiero; Silar conserva rigenerazione/protezioni, Tiria il supporto d'ordine. |
| Còren | Tank | Ibrida umano-demoniaca, corpo organico: confermata dall'autore | Fuoco, approvata | Focolare e presidio collettivo; Arua conserva assorbimento, interposizione e condivisione del danno. |
| Mèris | Attaccante | Ibrida umano-demoniaca, corpo organico: confermata dall'autore | Acqua, approvata | Pressione fisica e danno diffuso; Kaelo conserva analisi, Marchio e burst sul singolo. |
| Marbas | Support | Demoniaca, corpo organico | Philotes, approvata | Crescita e ricomposizione imposte: Philotes non equivale al bene. |
| Vepar | Attaccante | Demoniaca, corpo organico | Neikos, approvata | Logoramento e ferite: Neikos non equivale al male, non agisce sulle anime. |

La natura di Còren e Mèris deriva dalla conferma esplicita sulla componente biologica demoniaca, non dall'aspetto o dalla sola parola "metaumano". Aria e Fuoco sono decisioni successive alla prima bozza Acqua/Terra: il luogo d'origine non impone l'elemento e la classe non decide la risonanza. Anche le ultime tre risonanze sono state approvate esplicitamente. Fisico/non elementale resta al centro, non un settimo elemento. Navigare, Passo del Capriolo e Immergersi sono abilita ambientali distinte: Sòria non ottiene volo libero e Còren non diventa demoniaco perche usa Fuoco.

## Controllo di danni e affinita: Aria/Fuoco

Fonte tecnica: matrice corrente di `CombatElements.Multiplier` e percorso effettivo in `CombatSession.ResolveHit`, non una nuova tabella di debolezze. Riga = elemento del colpo; colonna = risonanza del destinatario. Unico moltiplicatore elementale, poi eventuale Talismano compatibile una sola volta; nessun moltiplicatore aggiuntivo umano/demoniaco o bonus per usare il proprio elemento.

| Elemento in arrivo | Sòria: Aria | Còren: Fuoco |
|---|---:|---:|
| Fisico/non elementale | x1 | x1 |
| Fuoco | x0,5 | x0,5 |
| Acqua | x0,5 | x2 |
| Terra | x2 | x1 |
| Aria | x0,5 | x2 |
| Philotes | x1 | x0,5 |
| Neikos | x2 | x0,5 |

| Risonanza del bersaglio | Colpo di brace: Fuoco, coefficiente 1,0 ATK | Prima bozza: Terra, stesso coefficiente |
|---|---:|---:|
| Fuoco | x0,5 | x1 |
| Acqua | x0,5 | x0,5 |
| Terra | x1 | x0,5 |
| Aria | x0,5 | x2 |
| Philotes | x2 | x0,5 |
| Neikos | x2 | x2 |
| Non elementale | x1 | x1 |

Questi sono moltiplicatori di affinita, non danni finali: difesa, critico, variazione e protezioni seguono ancora il runtime. Còren perde molta efficacia contro Aria rispetto alla bozza Terra, ma guadagna contro Philotes; non e un mero cambio estetico. Mantengo per ora il coefficiente proposto 1,0, senza compensazioni arbitrarie prima di statistiche e incontri. La vulnerabilita Acqua/Aria va considerata nella sua taratura da tank. Sòria copre queste due minacce con le proprie resistenze; Còren resiste al Neikos che minaccia Sòria. Non e immunita condivisa al gruppo.

Sòria non possiede colpi elementali nelle quattro tecniche proposte: Aria ne determina la difesa e la regia, non aggiunge danni alle cure. Cure, rianimazioni, barriere e bonus difensivi non usano la matrice offensiva, non diventano x2/x0,5 in base al destinatario e non sono piu forti sul proprio elemento. Fuoco sulle protezioni di Còren non infligge danni di contatto, riflessi o Bruciatura. Nessun nuovo stato.

L'import imposta esplicitamente sia `TechniqueDefinition.Element` sia `TechniqueHitProfile.Element` a Fuoco per Colpo di brace: il runtime legge il profilo del colpo, non soltanto l'etichetta della tecnica. Le altre tre tecniche di Còren e quelle di Sòria non hanno hit offensivi. `BasicAttackElement` resta `None` per entrambi; la risonanza non converte automaticamente Attacca in Aria/Fuoco. Mèris conserva i due colpi fisici non elementali e i due colpi di Acqua della bozza, senza modifiche implicite.

## Regole comuni e profili di base

- Quattro slot di tecniche per compagno, con costi di prima taratura 25/40/60/100 Energia. Nessun nuovo comando, turno extra o conferma finale reintrodotta. I leader usano i costi propri delle loro schede, non la stessa scala forzata.
- Il punto 5 estende la base tecnica fino a 100, tetto opzionale e non livello richiesto per finire. Gli sblocchi dei cinque kit esistenti restano invariati. L'addendum Editor sotto fissa i default tecnici dei nuovi kit; reclutamento e condizioni narrative restano ai rispettivi capitoli.
- Percentuali di cura/barriera sugli HP massimi del destinatario; TEC effettiva dell'autore. Applicare arrotondamenti, modificatori, limiti e riserva Energia del runtime esistente.
- Costo e azione si pagano una sola volta secondo i contratti attuali. Cure ordinarie solo sui coscienti, rianimazioni solo sui KO, nessun ritorno dalla morte narrativa. Nessuna generazione ordinaria di Energia tramite cure o tecniche.
- Danni con precisione base preliminare 100, non infallibili. Stati ostili associati al danno solo dopo un colpo riuscito, poi resistenze/compatibilita correnti. Sanguinamento non viene imposto ai costrutti.
- Barriere non additive: il runtime conserva la barriera piu consistente secondo `CombatantState.ApplyBarrier`. Buff, riduzioni e controlli seguono le regole comuni, non nuovi bonus nascosti.
- "Una volta per battaglia" esplicito nella singola tecnica. Valori verificati nel perimetro dell'addendum e della Nota operativa.

Tutti e cinque: Energia massima 100, ingresso ordinario a 30, nessuna rigenerazione passiva aggiunta. Attacco base fisico non elementale 1,00 ATK, precisione base 100 e +10 Energia secondo la regola comune. Base critico di prima taratura 5% per i tre compagni e 3% per i due leader. Critici e Talismani seguono i calcoli comuni; niente critici automatici per la natura demoniaca. Eventuali eccezioni di un incontro futuro richiedono la sua scheda, non un effetto implicito del kit.

Sòria eredita la Cura base della classe Healer: 12% HP massimi del destinatario + 0,70 TEC, Energia zero, ripetibile. Còren/Mèris ereditano la Cura base degli altri: 8% HP massimi + 0,30 TEC, Energia zero e un uso riuscito per battaglia. Non occupano uno dei quattro slot. I leader non selezionano la Cura universale nella propria IA: Marbas ha solo la Ricucitura limitata del repertorio. Borsa rimane condivisa secondo le regole esistenti; le tecniche di cura non diventano consumabili.

Priorita d'iniziativa delle venti tecniche: 0. "Cura immediata" significa HP ripristinati all'esecuzione, non un'azione anticipata gratis. Solo i colpi diretti elencati nel JSON possono fare critico; Risacca del naufragio non puo. Cure, barriere e controlli senza danno non effettuano tiri di critico.

Profili statistici tradotti nei dati del punto 6, con valori espliciti nell'addendum: Sòria TEC alta, velocita medio-alta, HP medi e difesa contenuta; Còren HP/DEF alti, ATK medio, TEC medio-bassa e velocita bassa; Mèris ATK alto, velocita medio-alta, HP medi e DEF/TEC contenute. Per Marbas priorita alla TEC, per Vepar ATK/TEC offensive; HP, DEF, livelli, resistenza agli stati e flag elite della campagna restano dati dell'incontro di capitolo, distinti dalle definizioni preview. Nessuna immunita nuova a sangue/controlli per il solo fatto di essere demoni; conversioni dei controlli solo se attivate dal profilo previsto.

## Bersagli, costi e casi limite

"Alleati" e "nemici" sono relativi all'autore: per Marbas un alleato non e un membro del Party del giocatore. Formazioni ad area limitate ai combattenti attivi; non curano o colpiscono le riserve. Le selezioni applicano utilita e vincoli del JSON tramite `selectionRule`, condivisa da UI e IA, non soltanto dal nome della tecnica.

| Caso | Contratto |
|---|---|
| Selezione di una cura | Solo coscienti feriti; Approdo sicuro anche se almeno un cosciente ha un malus comune eliminabile. Sòria puo curarsi con le tecniche ordinarie. |
| Presa di salvataggio | Solo altro alleato KO; Sòria deve essere cosciente. Ripristina `ceil(0,50 * HPmax)`, almeno 1, non una morte narrativa. Non assegna Energia: conserva quella residua del combattente secondo il runtime. Non riattiva l'azione gia annullata dal KO. |
| Alleato gia rianimato prima di Presa | Nessuna seconda cura o nuovo bersaglio automatico. Se il tentativo arriva al pagamento, costo e uso unico sono consumati anche senza HP ripristinati, come il contratto attuale di `Revive`. Esplicitarlo nella descrizione estesa. |
| KO, blocco azione o indisponibilita dell'autore prima del pagamento | Nessun costo o uso unico consumato; liberare la riserva. KO e successiva rianimazione non recuperano l'azione gia impegnata. |
| Bersaglio singolo ostile KO prima della tecnica | Riutilizzare il fallback comune al primo nemico vivo. Condizioni, elemento e status si rivalutano sul destinatario effettivo: nessun Sanguinamento o bonus copiato dal bersaglio precedente. |
| Tutti i destinatari normali non piu validi | Nessun effetto e nessun pagamento prima dell'uscita comune per bersaglio invalido. Non trasformare una cura ordinaria in rianimazione. |
| Destinatario ancora valido ma effetto non piu utile | La tecnica tentata puo consumare costo/uso unico: nessun rimborso o cambio di bersaglio nascosto. Distinto dalla Borsa, che conserva il proprio controllo di consumo utile. |
| Doppia esecuzione o variazione tardiva del costo | Una sola esecuzione/pagamento; prezzo e sconto congelati nella riserva comune, mai doppio addebito. |
| Limiti per battaglia | Presa di salvataggio, Ultimo bastione, Ricucitura forzata e preparazione di Risacca del naufragio: un uso ciascuno. KO/rianimazione e futuri cambi attivo-riserva non azzerano il limite. Nuovo incontro o riprova da snapshot iniziale lo reinizializzano, non la riapertura di un pannello. |

Approdo sicuro **rimuove prima un malus comune e poi cura**. Il malus rimosso segue la selezione comune attuale, non una nuova scelta del giocatore o una priorita garantita a Cure Ridotte. Se Cure Ridotte rimane, continua a ridurre la cura. I moltiplicatori di cure prodotte/ricevute si applicano a `Heal`, non a `Revive` o `ApplyBarrier`. Barriera piu debole/uguale non si somma e non prolunga quella piu forte; nessun riempimento nascosto degli HP.

## Durate, precisione e status

`T=N` nel JSON e il contatore runtime, non una promessa di N impulsi. Per questi quattro status gia esistenti, per i modificatori e per le barriere, il round d'applicazione R non decrementa il contatore: T=2 scade alla fine di R+2. Il danno periodico e risolto prima della scadenza. Non si cambia globalmente il conteggio degli stati o di Filo, che ha il proprio flag gia ratificato.

| Effetto riusato | Specifica esatta |
|---|---|
| Sanguinamento, T=2 | 5% HP massimi a fine round, non letale sotto 1 HP: al massimo tre impulsi R/R+1/R+2, se non rimosso/consumato. Immune il corpo artificiale, non automaticamente quello demoniaco. |
| Legato, T=2 di Marbas | Velocita -25%, vieta Schiva/Fuga fino a fine R+2; non salta automaticamente l'azione, non e possesso. |
| Legato, T=1 di Vepar | Stessi effetti fino a fine R+1. |
| Cure Ridotte, T=2 | Cure ricevute -35% fino a fine R+2. Non modifica il danno diretto gia inflitto. |
| Lucidita, T=2 | Annulla il primo controllo compatibile dopo l'applicazione, oppure scade a fine R+2. Non rimuove un controllo precedente e non e immunita a tutti gli stati. |
| Difesa +25%, riduzione danno -20%, barriere T=2 | Attive subito, poi fino a fine R+2 salvo rottura/rimozione prevista. Nessun raddoppio per usi ripetuti: riusare la politica comune di rinnovo/piu forte. |

Ogni hit usa precisione base 100, PRE/SCH e resistenze elementali comuni; non e infallibile. Sanguinamento/Cure Ridotte associati ai danni vengono tentati solo sui singoli destinatari effettivamente colpiti e ancora compatibili. Nel JSON `ApplyStatus.primaryValue = 1` e **intensita**, non probabilita: non dimezzare la potenza per simulare una chance.

Legatura viva e Presa del fondale non hanno hit di danno: tentano il controllo senza un ulteriore tiro PRE/SCH; si applicano resistenza agli stati, negazione e conversioni comuni. Non chiamarle "danno infallibile". I quattro status riusano gli ID, icone, gruppi di purificazione, politiche di rinnovo e persistenza esistenti. Sanguinamento/Cure Ridotte conservano la persistenza fra battaglie prevista; nessun nuovo tick nel mondo o pulizia gratuita alla vittoria.

## Sòria - Healer immediata

| ID proposto | Tecnica | Energia | Bersaglio | Effetto di prima taratura |
|---|---|---:|---|---|
| `soria.shore_aid` | Soccorso di riva | 25 | Un alleato cosciente, inclusa Sòria | Cura immediata: 22% HP massimi + 0,9 TEC. Nessun Filo o rigenerazione. |
| `soria.wave_of_relief` | Soffio di sollievo | 40 | Alleati attivi coscienti | Cura immediata per ciascuno: 12% HP massimi + 0,6 TEC. Non purifica e non rianima. |
| `soria.rescue_grip` | Presa di salvataggio | 60 | Un alleato KO | Rianima al 50% HP, arrotondato per eccesso, senza cambiare l'Energia residua. Una volta per battaglia. Non funziona su un cosciente e non e una seconda cura. |
| `soria.safe_landing` | Approdo sicuro | 100 | Alleati attivi coscienti | Prima rimuove un malus comune per destinatario, poi cura 30% HP massimi + 0,9 TEC. Nessuna rimozione di controlli/stati unici, barriera o rianimazione. |

Riusa `Heal`, `Revive` e `RemoveOneCommonStatus`. Soccorso di riva, Presa di salvataggio e Approdo sicuro rimangono nomi adatti alla sua identita di soccorritrice costiera: non descrivono attacchi d'Acqua. Solo Onda diventa Soffio; nessun cambio agli ID proposti. Non sostituisce Richiamo dei Respiri: Sòria salva un KO per battaglia; Silar conserva il recupero collettivo e il suo kit preventivo. Confronto a statistiche equivalenti necessario prima di fissare i valori.

## Còren - Tank collettivo

| ID proposto | Tecnica | Energia | Bersaglio | Effetto di prima taratura |
|---|---|---:|---|---|
| `coren.rooted_blow` | Colpo di brace | 25 | Un nemico; beneficio su Còren | Un colpo da 1,0 ATK di Fuoco. Còren ottiene Difesa +25% per due round; la postura difensiva non richiede un colpo riuscito. |
| `coren.herd_shelter` | Riparo del focolare | 40 | Alleati attivi coscienti | Barriera individuale: 12% HP massimi + 0,3 TEC, durata due round. Non sposta danno verso Còren. |
| `coren.hold_the_line` | Cerchio di braci | 60 | Alleati attivi coscienti | Danni ricevuti -20% per due round. Nessuna provocazione, interposizione, cura o immunita ai critici aggiunta. |
| `coren.last_bastion` | Ultimo bastione | 100 | Alleati attivi coscienti | Barriera individuale: 30% HP massimi + 0,6 TEC per due round e Lucidita per due round, annullando il primo controllo compatibile per destinatario. Una volta per battaglia. Non rimuove controlli gia applicati. |

Riusa colpi, `DefensePercent`, `ApplyBarrier`, `DamageTakenPercent` e `clarity`. I tre nuovi nomi sostituiscono Colpo radicato, Riparo del branco e Tenuta d'argine, conservando gli ID proposti. Ultimo bastione resta adatto al presidio del gruppo. Il perimetro e un'immagine di regia, non un nuovo sistema di posizionamento. Verificare combinazioni con Guardia degli Argini, Peso Condiviso e Filo Non Reciso senza cambiare implicitamente le loro regole o sommare due barriere.

## Mèris - Attaccante di pressione

| ID proposto | Tecnica | Energia | Bersaglio | Effetto di prima taratura |
|---|---|---:|---|---|
| `meris.surf_slash` | Fendente di risacca | 25 | Un nemico | Un colpo da 1,3 ATK fisico non elementale; se colpisce prova ad applicare Sanguinamento per due round. Resistenze/compatibilita ordinarie rispettate. |
| `meris.breaker_impact` | Urto dei frangenti | 40 | Tutti i nemici coscienti | Un colpo per bersaglio da 1,15 ATK di Acqua. Nessun bersaglio extra, spostamento forzato o tick gratuito. |
| `meris.open_wound` | Ferita aperta | 60 | Un nemico | Un colpo da 2,1 ATK fisico non elementale. Contro un bersaglio gia Sanguinante infligge +25% danno e consuma Sanguinamento soltanto dopo un colpo riuscito. Non trasferisce il requisito a un altro nemico. |
| `meris.cutting_tide` | Marea tagliente | 100 | Tutti i nemici coscienti | Un colpo per bersaglio da 2,0 ATK di Acqua; ciascun colpito puo ricevere Cure Ridotte (-35% cure ricevute) per due round. Nessuna recisione narrativa o morte istantanea. |

Riusa i profili di danno condizionale, `bleeding` e `reduced_healing`. Nessuna risorsa "furia", sacrificio di HP non supportato o effetto su tutti dopo averne colpito soltanto uno. Contro un costrutto il danno ordinario resta valido, ma la combo Sanguinamento non viene garantita.

## Marbas e Vepar - Repertori definiti per la prima taratura

Non nuovi incontri gia pronti: avversari presenti, vittoria, fasi, statistiche, livelli, eventuali resistenze speciali e premi saranno definiti nei rispettivi capitoli. Il repertorio e le priorita decisionali sono invece definiti ora. Una sola azione ordinaria per turno, nessuna azione gratuita al cambio di stato o cura infinita.

| Autore / ID proposto | Tecnica | Energia preliminare | Funzione da portare nella scheda del capitolo |
|---|---|---:|---|
| Marbas / `marbas.modellers_incision` | Incisione del modellatore | 25 | Un colpo da 1,35 TEC di Philotes su un bersaglio. Precisione 100 ordinaria, critico consentito. Nessun effetto sull'anima. |
| Marbas / `marbas.living_binding` | Legatura viva | 35 | Legato T=2 su un bersaglio compatibile; nessun danno o tiro PRE/SCH extra, restano resistenze e negazioni dello status. Non inventare paralisi o possesso. |
| Marbas / `marbas.forced_mending` | Ricucitura forzata | 40 | Cura se stesso o un alleato organico cosciente del 20% HP massimi, una volta per battaglia. Non rianima o ripara automaticamente costrutti. |
| Marbas / `marbas.armoured_form` | Forma corazzata | 60 | Barriera personale del 20% HP massimi per due round. Non cambia specie, natura, debolezze o numero di fasi. |
| Vepar / `vepar.undertow_cut` | Taglio di risacca | 25 | Un colpo da 1,25 ATK fisico non elementale, critico consentito; se colpisce tenta Sanguinamento T=2. |
| Vepar / `vepar.tainted_waters` | Acque guaste | 40 | Un colpo da 1,00 TEC di Neikos per nemico attivo cosciente, critico consentito; tenta Cure Ridotte T=2 soltanto sui colpiti. |
| Vepar / `vepar.grasping_seabed` | Presa del fondale | 35 | Legato T=1 su un bersaglio compatibile, senza hit di danno. Nessuna morte per annegamento o requisito ambientale implicito. |
| Vepar / `vepar.shipwreck_surge` | Risacca del naufragio | 60 | Prepara e rilascia nel round successivo un colpo da 1,80 TEC di Acqua per bersaglio fissato. Precisione 100 ordinaria, niente critici. Un uso per battaglia, costo solo alla preparazione. |

Philotes/Neikos non dipendono dal ruolo di antagonista. Attribuzioni folkloriche e identita degli abitanti precedenti di Sa domu restano questioni aperte del concept; nessuna nuova rivelazione su Jonah introdotta dalle tecniche.

## Politiche IA dei due leader

Scelte congelate prima dei comandi del giocatore; non leggono il piano appena inserito, non cambiano quando si torna indietro nella UI e non guadagnano una seconda azione. La classe dei leader e un'etichetta funzionale, non un campo `CharacterRole` da aggiungere forzatamente a `EnemyDefinition`.

**Marbas:** ciclo Forma corazzata -> Incisione -> Legatura. Prima del passo corrente, se esiste un alleato organico cosciente con HP al massimo al 55%, Ricucitura e ancora disponibile ed e pagabile, la usa sul rapporto HP piu basso (pari merito: slot). Vale anche su se stesso; nessuna riparazione biologica di costrutti. Questo intervento non avanza il ciclo ordinario.

Legatura si seleziona su un bersaglio non gia Legato; Forma si salta se la barriera corrente e almeno il 20% HP massimi o non sono passati tre round dall'ultimo tentativo pagato. Altrimenti la mossa diventa l'obiettivo da finanziare. Non spenderne l'Energia su Incisione mentre sta accumulando per Forma. Si scorre al massimo un ciclo per scartare obiettivi inutili, poi Attacco base, mai un ciclo infinito di scelte.

**Vepar:** ciclo Risacca -> Taglio -> Acque guaste -> Presa. Presa si salta se non esiste un destinatario non Legato; Risacca si salta dopo il suo unico uso. Una carica gia preparata viene risolta o annullata prima di consultare il ciclo, non aggirata con un'altra tecnica. Dopo il rilascio o annullamento, un Attacco base al prossimo turno in cui puo agire, poi riprende il ciclo. Il passo del ciclo avanza una volta alla preparazione pagata, non di nuovo al rilascio o annullamento.

Per entrambi: se non c'e abbastanza Energia per l'obiettivo, Attacco base non elementale, +10 Energia secondo il comune esito di Attacca, mantenendo l'obiettivo. Nessun salto a una tecnica piu economica che renda irraggiungibile quella costosa; nessuna Energia segreta per finanziare il boss. Silenziato significa azione base e obiettivo conservato, salvo gestione obbligatoria di una carica gia preparata. Una tecnica tentata e pagata avanza il ciclo anche se manca o lo status viene resistito; un blocco prima del pagamento non lo avanza. Lo scarto di un obiettivo non utile avanza senza consumare azioni extra.

La mossa caratteristica e messa all'inizio per non relegarla dietro tutte le spese piu economiche: partendo da 30, tre Attacchi base finanziano i 60 di Forma o della preparazione di Risacca. Senza interruzioni, Forma/preparazione al quarto turno e rilascio di Vepar al quinto; non e una forzatura di turno se mancano Energia o bersagli. Questa e sola raggiungibilita aritmetica, non durata prevista o bilanciamento dello scontro.

Rischio di ritmo da collaudare: finanziando tutta la prima rotazione senza altri effetti, Marbas arriva alla terza tecnica al turno 12 e Vepar alla quarta al turno 18. Non e un target di durata del boss e non si deve garantire artificialmente che mostri tutte le mosse. Nell'integrazione vanno provati costi e frequenza degli Attacchi base contro il Party previsto; niente Energia gratuita o recuperi di fase inventati per nascondere una taratura lenta.

Bersagli singoli: Provocato, se presente al momento della pianificazione comune, ha precedenza; altrimenti rapporto HP piu basso fra i destinatari eleggibili, pari merito slot. Se Provocato forza un destinatario gia Legato, il controllo viene saltato, non ignorata la provocazione. Filtri anti-refresh riguardano la selezione: se lo stato cambia dopo la pianificazione, valgono fallback e rinnovo comuni, non una ripianificazione onnisciente a meta turno.

Stato transitorio necessario all'adattatore: indice del ciclo, eventuale obiettivo da finanziare, ultimo round di Forma pagata e Attacco obbligatorio dopo carica. Usi unici e cariche restano nei registri del combattente/sessione esistenti. Nessun nuovo contatore salvato nella campagna; nuove battaglie/riprove ripartono da indice zero. Non introdurre ora un framework generale per tutti i boss: adattamento locale dei due profili al punto 6, con i selettori comuni riusati.

## Carica di Vepar e leggibilita

Alla preparazione: pagare 60 una volta e registrare l'uso unico, memorizzare gli ID dei nemici attivi coscienti e mostrare testo/preparazione visiva comprensibile anche senza colore. Nel round seguente il rilascio occupa la sua normale azione, senza nuovo costo. Si intersecano gli ID iniziali con i destinatari ancora validi: nessuna nuova riserva o persona gia KO alla preparazione viene aggiunta. Un destinatario inizialmente valido che sia di nuovo attivo/cosciente al rilascio resta nella stessa lista; non e una nuova inclusione. I cambi attivi/riserve devono rispettare questo vincolo nel punto 6.

KO, blocco effettivo dell'azione o tecniche impedite annullano secondo il contratto comune, senza rimborso della preparazione. Nessun nuovo bersaglio se tutti quelli fissati sono invalidi. Riduzioni/conversioni di controllo dei boss non garantiscono da sole l'interruzione: conta l'effetto effettivamente riuscito. Difendi, Schiva compatibile, barriere e neutralizzazione dell'autore restano contromisure; non rendere la carica infallibile. Non reintrodurre il pannello permanente delle intenzioni o la timeline rimossi dalla HUD.

## Affinita approvate di Mèris e dei leader

| Danno in arrivo | Mèris: Acqua | Marbas: Philotes | Vepar: Neikos |
|---|---:|---:|---:|
| Fisico/non elementale | x1 | x1 | x1 |
| Fuoco | x0,5 | x2 | x2 |
| Acqua | x0,5 | x0,5 | x1 |
| Terra | x0,5 | x0,5 | x2 |
| Aria | x2 | x1 | x0,5 |
| Philotes | x2 | x0,5 | x0,5 |
| Neikos | x1 | x2 | x0,5 |

Non c'e una seconda matrice demoniaca. Il tank Fuoco e utile contro entrambi i leader ma rimane vulnerabile alla carica d'Acqua di Vepar: non cancellarla con resistenze gratuite. Mèris puo avere colpi fisici e d'Acqua pur essendo ibrido; la risonanza non converte tutte le tecniche al suo elemento. Anche Incisione, Acque guaste e Risacca richiedono elemento esplicito sul profilo hit, non soltanto sul contenitore della tecnica.

## Stato tecnico e nuovi status

Per questi kit **non servono nuovi stati alterati**: gia presenti Sanguinamento, Cure Ridotte, Legato, Lucidita, barriere, modificatori, rianimazioni e colpi condizionali. La presenza di un'API non certifica da sola l'integrazione di un kit.

Ispezionati `CombatTypes`, `TechniqueDefinition`, `EnemyDefinition`, cure/rianimazioni/barriere, bersagli, status, costi e IA in `CombatRuntime`, definizioni attuali e contatori di durata. Alle verifiche statiche di specifica e JSON si aggiungono ora import, regressioni, matrice quantitativa nel runtime reale e Play Mode descritti nella Nota operativa. I precedenti controlli Aria/Fuoco restano evidenze storiche separate.

L'IA generica `Support`/`Aggressive` non realizza questi cicli. `CombatLeaderAi` implementa ora i due adattatori con stato di sessione, scelte congelate e avanzamento sul pagamento effettivo. I selettori/UI usano `selectionRule`; i cambi conservano la stessa istanza del combattente e i suoi limiti. Nessun nuovo framework generale, effetto o stato di base.

## Stato dell'integrazione e verifiche

Profili, venti mosse, crescita 1-100, sblocchi tecnici, selettori, IA e cambi sono integrati e verificati con la matrice e i test indicati nella Nota operativa. Non restano campi numerici vuoti nei kit. Reclutamenti narrativi e schede dei due incontri (HP/livelli da boss, alleati, fasi, vittoria e ricompense) appartengono ai rispettivi capitoli: i preview non inventano questi contenuti.

Verificati nell'integrazione: costi/riserva e doppia esecuzione; cura su coscienti/KO e massimo HP; rianimazione singola e limite per battaglia; barriere deboli/forti e scadenza; controlli applicati contro negazione preventiva; nessun danno trasferito nascosto; immunita dei costrutti; bonus/consumo condizionale solo dopo colpo; area da uno a quattro bersagli; Talismani e sinergie col cast corrente; sostituzioni, annullamento, KO e save/load. La matrice a statistiche comparabili e il percorso minimo C1 hanno esiti distinti nella Nota operativa: il bilanciamento non deriva dai soli coefficienti e non certifica incontri futuri.

## Verifica ripetibile della specifica

`python Tools/Combat/validate-kit-contract.py` (richiede PyYAML, come il censimento icone esistente). Risolve il progetto dal percorso dello script anche fuori dalla cartella di lavoro; `--output <file>` scrive soltanto un rapporto su richiesta. Non apre Unity, non crea asset e non modifica il contratto.

Controlla cinque identita approvate, venti ID nuovi unici, quattro tecniche per autore, enum/effects/status realmente esistenti, campi/limiti, ordine della purificazione, usi unici, carica, parita nomi/costi con questo documento e 35 celle di affinita difensiva. La verifica di risorse dei due cicli e aritmetica senza avversari: non esegue l'IA o il combattimento. Esiti e verifiche negative del validatore nella Nota operativa.

## Addendum Editor - Default espliciti del punto 6

Il blocco `editorRoster` del JSON specifica i dati della base condivisa. `ExpandedCombatRosterBuilder.Build` e un'operazione Editor esplicita, mai su import/reload: crea tre definizioni e venti tecniche tramite le API correnti. Esecuzione e collaudo avvengono prima in copia isolata; evidenze e stato del trasferimento nella Nota operativa. Non introduce reclutamenti o incontri di campagna.

Per i tre nuovi compagni: `minimumJoinLevel=1`, sblocchi negli slot ordinati `1/7/14/22`, nessun progress flag tecnico aggiunto. Registrare nel CharacterCatalog non recluta nel Party. Il livello minimo dell'asset non stabilisce capitolo, livello o scena del futuro reclutamento. I cinque kit precedenti conservano tutte le proprie soglie.

Ordine statistiche: **HP / ATK / DEF / TEC / VEL / PRE / SCH**.

| Compagno | Livello 1 | Livello 30 | Livello 100 esplicito |
|---|---|---|---|
| Soria | 115 / 12 / 16 / 29 / 22 / 102 / 8 | 360 / 37 / 54 / 100 / 70 / 106 / 14 | 951 / 97 / 76 / 271 / 186 / 106 / 14 |
| Coren | 150 / 22 / 26 / 16 / 11 / 99 / 2 | 500 / 74 / 98 / 55 / 35 / 103 / 4 | 1345 / 200 / 137 / 149 / 93 / 103 / 4 |
| Meris | 118 / 26 / 14 / 15 / 23 / 105 / 10 | 394 / 91 / 50 / 50 / 72 / 110 / 18 | 1060 / 248 / 70 / 134 / 190 / 110 / 18 |

Soria e allineata alla TEC di Silar, con piu velocita ma meno HP e DEF. Coren rimane sotto HP/DEF di Arua, con piu TEC e velocita: nessuna compensazione offensiva gratuita per le vulnerabilita Fuoco. Meris pareggia ATK/HP di Kaelo, con meno DEF/TEC/velocita e critico 5% anziche 8%; distingue la pressione ad area senza alzare il riferimento ATK. HP/ATK/TEC/VEL proseguono la pendenza 1-30; PRE/SCH restano al valore 30. **DEF passa dal valore 30 a roundEven(DEF30 x 1,4) al livello 100**, interpolando soltanto il segmento 31-100. Questa correzione evita che la mitigazione cresca quasi quanto la potenza mentre gli HP aumentano: nessuna modifica alla formula dei danni o alle statistiche 1-30.

Per i cinque esistenti il builder **non ri-configura** identita, descrizioni, UI, ritratti, kit, livelli minimi o ancore 1/30. Configura il segmento alto quando manca l'ancora 100 o quando coincide esattamente con la precedente estrapolazione automatica: conserva la crescita derivata dai valori locali per HP/ATK/TEC/VEL e applica la crescita DEF sopra definita. Ogni altro endpoint personalizzato viene preservato. Riferimenti del corpus locale, nello stesso ordine statistiche:

| Compagno | Livello 100 di riferimento |
|---|---|
| Kaelo | 1060 / 248 / 74 / 184 / 198 / 110 / 18 |
| Jonah | 1062 / 210 / 99 / 249 / 184 / 108 / 13 |
| Arua | 1394 / 200 / 148 / 122 / 85 / 103 / 4 |
| Silar | 991 / 97 / 101 / 271 / 124 / 106 / 9 |
| Tiria | 878 / 140 / 71 / 257 / 241 / 109 / 24 |

Questi cinque numeri JSON sono riferimenti per rilevare drift nei test, non sostituzioni forzate degli asset esistenti. Ogni livello 1-30 e ogni altro campo serializzato vengono confrontati prima/dopo dal fixture C1; i test controllano anche gli otto endpoint esatti, non solo crescita o assenza di appiattimento.

I leader sono `marbas_preview` e `vepar_preview`, livello 30, zero premi, non elite e senza resistenze aggiuntive. Statistiche Marbas: 403 / 53 / 71 / 100 / 68 / 108 / 13; Vepar: 394 / 91 / 53 / 92 / 68 / 108 / 13. Sono scale comparative per il kit, non HP da boss di campagna. Profili IA dedicati `Marbas`/`Vepar`, non alias Support/Aggressive. Definizioni, otto mosse e catalogo separato sotto `Assets/GameData/Combat/Previews/ExpandedRoster`; nessun incontro creato o registrato e nessuna modifica al CombatContentCatalog della campagna. Quest'ultimo non ha un elenco globale di tecniche: le mosse appartengono a personaggi e nemici.

I ritratti mancanti riusano il fronte del Mannequin esistente; nessun nuovo sprite o modello. Gli eventuali ritratti dedicati vengono conservati. `selectionRule` e eseguita dai selettori runtime. Cambio approvato: consuma il comando, conserva HP/Energia/limiti, entrante operativo dal turno successivo; accessibile dalla scheda del combattente. Il builder non simula gli effetti: le prove quantitative eseguono `CombatSession`.

`ExpandedCombatRosterTests` costruisce soltanto sotto una cartella temporanea Assets dedicata e la elimina a fine suite. Copre mapping esatto di venti mosse, identita, default, ordine degli effetti, critico/carica/condizioni, cataloghi isolati, endpoint, conservazione delle ancore C1, rebuild byte-identico/GUID e assenza di salvataggi globali.

`CombatBalanceValidation.RunFromCommandLine` esegue il motore reale su otto livelli (1/7/14/22/30/50/75/100), tutte le otto definizioni, formazioni 1v1/2v2/4v4, tre semi e due strategie. Il rapporto conserva parametri/hash, costi, effetti e confronti con la vecchia strategia che sprecava cure. Soglie: niente risorse invalide, tecniche irraggiungibili o battaglie principali troncate a 200; ruoli distinguibili; per 4v4 tattico oltre 30, mediana <=1,5x e P95 <=2x del riferimento 30. Le vittorie/sconfitte estreme dei gruppi di fixture e i duelli specializzati restano diagnostica, non percentuali di vittoria della campagna. I risultati misurati e il collaudo C1 sono riportati nella Nota operativa, senza certificare incontri dei capitoli ancora assenti.
