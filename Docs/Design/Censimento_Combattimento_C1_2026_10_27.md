# C1 - Censimento e revisione degli avversari

27 ottobre 2026. Confronto del checkout locale, non recepimento automatico degli
snapshot di implementazione dell'altro computer. Nessuna nuova battaglia,
taratura numerica, natura o affinita introdotta dal censimento.

## Fonti e precedenza

- Indice corrente: `Docs/Publishing/Registro_PDF_Italiani_2026_10_02.md` del
  corpus italiano esterno `Divinium_Shardana_Documentazione_IT_2026-10-03`.
- Combat System IT v1.6: regole comuni, famiglie, allegati e cinque incontri C1.
- `Design/Capitolo_I_Incontri_Vene_Proposta_v0_1.md`: 277 righe, scheda CANON
  ratificata RAT-CBT-C1-VEN-2026-09-13 nonostante il nome storico "Proposta".
- Catalogo operativo IT v0.6 e registro C1: usati per identita e collegamenti;
  le vecchie osservazioni di asset mancanti non descrivono questo checkout.
- Errata XIT-01/02/03 e raccordo locale `Combattimento_Flusso_Diretto_2026_10_25.md`.
  Le decisioni successive dell'autore prevalgono su conferma finale, intenzioni,
  preview, tutorial/dialoghi riscritti e cura completa dopo l'Ordalia.
- I vecchi puzzle/Quaderno sono superati. I rinvii geografici delle schede non
  autorizzano a reintrodurli. I master esterni e i PDF non vengono sovrascritti.

## Copertura reale

Cinque incontri canonici, otto profili/individui nemici distinti nel percorso
completo, quattro famiglie includendo il Guerriero. Le sole Vene contano tre
famiglie, sette individui, tre incontri obbligatori e un facoltativo.

| Scheda | Incontro runtime | Formazione | Accesso | Ricompensa prevista |
|---|---|---|---|---|
| Ordalia | gf01_ordeal | Guerriero, 1v1 con Kaelo | Obbligatorio scriptato, niente Fuga | Non ridefinita: nessun nuovo premio ordinario |
| CBT_C1_VEN_01 | gf01_veins_patrol | Guardia introduttiva + Regolatore introduttivo, 2v2 | Obbligatorio, Fuga 75% senza vittoria | 60 EXP base individuale, 20 Bronzo, Fascia x1 |
| CBT_C1_VEN_02 | gf01_veins_checkpoint | Guardia scudo + Guardia asta, 2v2 | Obbligatorio, Fuga 75% senza vittoria | 80 EXP base individuale, 26 Bronzo, Fascia x1 |
| CBT_C1_VEN_03 | gf01_veins_outlet_guard | Regolatore presidio + Pulsatore presidio, 2v2 | Obbligatorio, Fuga 75% senza vittoria | 100 EXP base individuale, 34 Bronzo, Fascia x1 |
| CBT_C1_VEN_OPT_01 | gf01_veins_maintenance_elite | Regolatore elite, 2v1 | Facoltativo a conferma esplicita, niente Fuga | 90 EXP base individuale, 36 Bronzo, Frammento Bianco x1 |

Le quattro formazioni delle Vene richiedono Kaelo e Jonah; nessun rinforzo,
ritiro a soglia o campo con effetti numerici. Vittoria con tutti gli avversari
KO, non con Fuga o semplice completamento della dimostrazione. Le quantita sono
bundle interi, senza aggiungere premi dei prototipi o moltiplicare ancora l'elite.

Il dato legacy del Guerriero contiene 36 EXP e 11 Bronzo: e censito per evitare
modifiche involontarie, non viene ratificato come nuovo premio dell'Ordalia.
L'esito scriptato e la cura completa autoriale restano separati dalla vittoria
ordinaria; sono controllati nel percorso Play Mode.

## Profili e funzione

Ruoli proposti per la revisione, non nuovi campi o passivi. Le nature elencate
sono i valori legacy effettivi; non la nuova matrice ancora da approvare.

| Profilo runtime | Famiglia | Ruolo proposto | Natura legacy | Funzione del kit |
|---|---|---|---|---|
| ordeal_warrior | Guerriero dell'Ordalia | Attaccante | Biologico | Duello scriptato; Fendente e Vigore |
| concord_guard_c1_patrol | Guardia della Concordia | Attaccante | Biologico | Basi, bersagli alternati a partire da Kaelo |
| pressure_regulator_c1_patrol | Regolatore | Tank | Costrutto | Difendi R1, basi da R2 a partire da Jonah |
| concord_guard_c1_shield | Guardia della Concordia | Tank | Biologico | Difendi R1, poi basi; niente Copertura o cure |
| concord_guard_c1_pole | Guardia della Concordia | Attaccante | Biologico | Un Affondo caricato su Kaelo, poi basi |
| pressure_regulator_c1_outlet | Regolatore | Support | Costrutto | Protetto sul Pulsatore una volta, poi basi |
| vein_pulsator_c1_outlet | Pulsatore | Attaccante | Costrutto | Una Scarica singola, basi, un Impulso d'area |
| pressure_regulator_c1_maintenance_elite | Regolatore | Tank | Costrutto | Difendi, carica d'area, rilascio, basi |

Le sette varianti locali hanno livello/statistiche/critico/resistenza previsti
dalla scheda; elite HP 204 e DEF 27 gia maggiorati, senza secondo moltiplicatore.
Il Guerriero conserva il suo profilo preesistente. Per i danni correnti le basi
sono Fisiche per gli umani, Angeliche per i costrutti. Questo non assegna ancora
un elemento della futura matrice e non trasforma "Fisico" nel settimo elemento.

## Sette tecniche effettive

| Tecnica e ID | Utilizzatore | Costo | Contratto controllato |
|---|---|---:|---|
| Fendente rituale, enemy.ordeal_ritual_slash | Guerriero | 25 | 1,15 ATK Fisico singolo; Sanguinante solo su colpo riuscito, durata legacy 3 |
| Furia del Condannato, enemy.ordeal_condemned_fury | Guerriero | 40 | Vigore su se stesso per 3 round ordinari; nessun danno, cura o Energia gratuita |
| Affondo di arresto, c1.checkpoint_lunge | Guardia asta | 25 alla preparazione | R1 preparazione, R2 rilascio: 1,50 ATK Fisico, bersaglio fissato, non critico ne infallibile; una volta |
| Ridistribuzione C1, c1.outlet_redistribution | Regolatore presidio | 25 | Protetto sul Pulsatore per 2 round ordinari; una volta, niente riparazione o rianimazione |
| Scarica C1, c1.outlet_discharge | Pulsatore presidio | 25 alla preparazione | R1 preparazione su Jonah se vivo, R2 rilascio: 1,40 TEC Angelico, non critico ne infallibile; una volta |
| Impulso C1, c1.outlet_pressure_impulse | Pulsatore presidio | 25 | 0,60 TEC Angelico d'area; Rallentato 1 round ordinario solo su hit; una volta, non prima di R5 nel ciclo normale |
| Scarico di manutenzione, c1.maintenance_discharge | Regolatore elite | 40 alla preparazione | R1 Difendi, R2 preparazione, R3 rilascio: 1,80 TEC Neutrale d'area, non critico ne infallibile; una volta |

Rilasci senza altro pagamento/generazione Energia o attacco base aggiuntivo.
KO del caricatore annulla la carica; destinatario KO al rilascio non viene
sostituito. Nelle aree si mantengono soltanto i destinatari vivi gia fissati.
Un controllo o una vittoria rapida non obbligano a ripetere il tutorial.

Protetto conserva anche i suoi effetti globali, senza una cura generata dal
Regolatore; sopravvive al KO della fonte e scade normalmente. Il Pulsatore paga
30 -> 5 alla preparazione, conserva 5 al rilascio, guadagna 10 con ciascuna base
R3/R4 e paga l'Impulso R5: non prende Energia dal futuro e non lo ripete dopo.

## Prototipi esclusi dal conteggio

Quattro profili soltanto prototipali: `concord_guard`, `pressure_regulator`,
`vein_pulsator`, `training_sentinel`. Restano disponibili nella CheatRoom.
Il Guerriero e invece condiviso con banchi di prova: non va eliminato o contato
due volte. Quattro incontri non canonici: `prototype_combat_trial`,
`arena_formation_trial`, `mixed_resonance_trial`, `veins_pressure_trial`.

Sette tecniche solo dei prototipi: `enemy.concord_shield`,
`enemy.concord_ordered_shove`, `enemy.regulator_closed_valve`,
`enemy.regulator_hydraulic_blow`, `enemy.regulator_redistribution`,
`enemy.pulsator_pressure_pulse`, `enemy.pulsator_discharge`.
Non sono speciali mancanti da aggiungere ai profili C1. In particolare Valvola
Chiusa nelle schede locali e il comando Difendi, non la tecnica prototipale a 25.

## Verifiche e limiti

- `ChapterOneEnemiesFocused.xml` 40/40; `ChapterOneEnemiesEditMode.xml` 692/692,
  zero skip, inclusi quattro casi aggiuntivi: 44 regressioni permanenti in
  `ChapterOneEnemyTechniqueTests.cs`. Ripetizione finale dopo la correzione del
  solo helper Play Mode: `ChapterOneEnemiesFinalEditMode.xml` 692/692, zero skip.
- Fixture di dominio con party L3, 30 Energia, nessun Talismano e definizioni
  nemiche native, senza aumentare HP/statistiche. Ordini degli slot invertiti,
  KO e sottrazione Energia predisposti esplicitamente soltanto nei casi limite.
- Rotazioni locali esercitate tramite la vera IA e round completi, senza usare
  Frattura o Marea come prerequisiti. Per il Guerriero si sostituisce soltanto
  l'azione nella timeline per isolare l'effetto della tecnica: non prova della
  frequenza con cui l'IA sceglie Furia. La sua Energia viene guadagnata con una
  base prima di testare il costo 40, non concessa come bonus.
- `ChapterOneEnemiesStory.log`: Nuova partita/Celle, Ordalia con Patto/Occhio e
  cura completa, reclutamento Jonah, tre vittorie obbligatorie, Diga e soglia
  esterna passati. Save/load, comandi reali delle UI, avvisi cariche senza Occhio
  o suggerimenti, gate, premi, assenza di respawn e scrittura/riprova verificati.
  E un percorso diagnostico con ripristini e casi di errore, non un nuovo
  collaudo integrale continuo fino al mattino/Salinas.
- `ChapterOneEnemiesElite.log`: prova successiva dell'elite passata, ripartendo
  dal salvataggio naturale pre-uscita appena prodotto dal percorso obbligatorio
  (`ChapterOneEnemiesPreExit.json`). Osservazione, rinuncia, conferma ripetuta,
  vero 2v1, scarico d'area, vittoria/premio unico, save/load, errore/riprova,
  overflow persistente e sconfitta/Game Over/checkpoint/retry. Le fixture di
  overflow/Fuga/sconfitta restano distinte dalla vittoria ottenuta con comandi.
- Prima prova elite conservata in `ChapterOneEnemiesEliteFirst.log`: falliva
  perche il runner inviava mostra-testo e avanzamento nello stesso frame.
  Corretto l'helper rispettando il tempo minimo della battuta e separando gli
  invii; nessuna rimozione del guard runtime contro il doppio input. Aggiunto un
  ingresso CLI al runner esistente per riusare il salvataggio pre-uscita senza
  simulare vittorie o ripetere tutta l'introduzione.
- Nei contratti verificati non sono emersi nuovi difetti runtime. Nessuna
  modifica a nemici, tecniche, costi, statistiche, cataloghi, scene, grafica o
  salvataggi personali; gli interventi riguardano test e documentazione.
- `ChapterOneEnemiesBefore.json` / `ChapterOneEnemiesAfter.json`: due script
  Editor previsti modificati e test/meta aggiunti; altri Assets e sette file del
  profilo personale invariati, 5379 file condivisi con il clone identici.
  Modifiche locali, recovery e prototipi conservati; nessun commit/push.
- Nessun risultato di bilanciamento definitivo, matrice futura, C2-C5,
  controller fisico o build su un altro computer dichiarato da questa revisione.

## Decisioni ancora separate

- Migrazione delle nature e sei elementi dopo la revisione C1-C5, secondo
  l'ordine concordato. Non assegnare elementi dal solo colore/nome del modello.
- Per i costrutti va chiarito come trattare una struttura non biologica nella
  nuova matrice: l'origine angelica non prova da sola un DNA Angelico. Nessuna
  nuova quarta natura o immunita universale introdotta qui.
- Bilanciamento numerico finale dopo la matrice, con gli HP reali lasciati
  dall'Ordalia/cura completa e senza pretendere tutti i facoltativi.
- Restano produzione artistica, animazioni e suoni definitivi: il manichino o
  l'asset provvisorio non costituiscono un kit o un difetto logico della tecnica.
