# Vene - Chiusura del pacchetto kit, budget e compatibilita

7 novembre 2026. Esecuzione del pacchetto tecnico successivo alla pianta e al
copione approvati. Non e la ricostruzione o il collaudo conclusivo del dungeon.
Fonte esecutiva: [contratto JSON](Kit_Vene_Contratto_IT_2026_11_06.json).
Concept e distribuzione approvati dall'autore; parametri tecnici scelti nel
pacchetto delegato, non approvazione artistica di nuovi sprite o ambienti.

## Kit implementati

| Profilo | Corpo / natura | Risonanza | LIV / HP | Tecnica e comportamento |
|---|---|---|---|---|
| Slime d'Acqua | Manifestazione / non umano | Acqua | 2 / 60 | Spruzzo vischioso: 25 Energia, 0,75 TEC, Acqua; Rallentato per 1 round solo se colpisce. Dal round 2, una volta per battaglia. |
| Blob del formaggio | Organico / non umano | Neikos | 2 / 122 | Ricompattamento: 25 Energia, Protetto per 2 round; nessuna cura o danno. Primo round, una volta per battaglia. |
| Baule infestato | Organico / non umano | Nessuna | 3 / 190 | Sciame della musca: 40 Energia, 0,75 ATT fisico su tutto il gruppo; preparazione al round 2 e rilascio al 3. Una volta per battaglia, senza critico o nuovi status. |

`Unspecified` indica natura umano/angelico/demoniaco non applicabile; non usa il
vecchio default `Biological`, risolto come Human. UI nota: Manifestazione o
Creatura organica, non Human. La regola di identita nascosta di Jonah resta
invariata. Nessuna seconda matrice di debolezze, nuova classe o nuovo status.
Attacchi base dello slime d'Acqua, degli altri due fisici non elementali.
I tre profili non ereditano immunita, resistenze o moltiplicatori elite.

La carica del baule riusa costi, bersagli fissati e annullamento nativi: non
ricarica due volte il costo e non trasferisce un colpo a un altro bersaglio KO.
Per le azioni singole l'IA alterna i bersagli vivi per slot; rimangono Provocato,
blocchi delle tecniche, controllo dei costi e fallback ad attacco base.

## Premi e persistenza

- Colonia: due slime, totale 30 EXP base; zero Bronzo e oggetti.
- Blob: 45 EXP base; zero Bronzo e oggetti. Nessun premio aggiuntivo di missione.
- Baule infestato B4: 90 EXP base, 36 Bronzo, `white_fragment` x1. EXP individuale
  calcolata dalla formula esistente e condivisa secondo il roster disponibile.
- B3: `linen_bandage` x1, zero Bronzo, pickup unico critico con consegna differita
  se manca spazio. Non e ancora collocato nella scena nuova.
- Tutti i tre nuovi incontri consentono Fuga con probabilita base 75%.
  Fuggire non sconfigge il nemico, non sblocca cure e non concede premi.
- Cura della colonia: recupero esplicito del party attivo con il servizio
  esistente. I percorsi numerici lo invocano una volta; NPC, quest e interazione
  del nuovo servizio devono ancora essere montati nella scena.
- B1 e B2, presidi obbligatori e loro dati restano invariati. Niente nuovi drop
  casuali, rigenerazione delle scorte o grinding richiesto.

B4 sostituisce il medesimo slot facoltativo del vecchio elite: conserva
EncounterId e WorldEncounterId `gf01_veins_maintenance_elite`, ma asset e chiavi
localizzate del nome sono nuovi. Il nome visualizzato e Baule infestato.
Un flag di sconfitta o la relativa ricevuta persistente consuma quello slot;
la riconciliazione vale solo per questa sostituzione, non per gli altri gate.
Non sintetizza premi o ricevute, non elimina oggetti pendenti e non eredita
ricevute da un checkpoint futuro. Il contenuto unico non viene concesso due volte.

## Separazione dai contenuti precedenti

`Assets/GameData/Combat/Chapter01Veins` contiene tre profili, tre tecniche,
tre incontri e un catalogo dedicato con sei incontri/nove profili complessivi.
I tre incontri obbligatori sono riferimenti agli asset esistenti, non copie.
Catalogo principale, vecchio elite, profilo Normal e scena attuale non sono
sostituiti: la connessione al nuovo dungeon appartiene al blockout successivo.
Ricostruzione ripetuta del catalogo: tutti i 23 file gestiti restano identici;
asset, GUID e sorgenti trasferiti coincidono con la copia verificata.
Ritratti mancanti: manichino neutro esistente, esplicitamente provvisorio.
Il builder non sovrascrive un ritratto assegnato e rifiuta conflitti di proprieta
o modifiche pendenti sugli asset gestiti.

Il conteggio locale passa da quattro a sei incontri. Questo supera la vecchia
scheda ratificata delle Vene; non implica modifiche automatiche ai restanti
capitoli o certificazione del vecchio totale di 50.

## Verifiche

- Compilazione e test eseguiti nella copia Unity isolata, con identita e archivio
  salvataggi diversi da quelli personali. Nessun salvataggio reale usato.
- Suite completa **1364/1364 Edit Mode**, zero fallimenti o skip, inclusi
  **24/24** casi del bestiario. I controlli di regressione riconoscono le tre
  nuove tecniche senza cambiare le aspettative sui dati precedenti.
- Play Mode con grafica: 60 percorsi numerici tramite le azioni native, zero
  errori di azione/risorse; prova separata di scrittura realmente fallita,
  rollback, riprova, lettura dal disco e ricevuta legacy con premio pendente.
  L'esito usato per la prova transazionale e forzato, non prova di difficolta.
- Prove di dominio: costi, durata status, cariche, bersagli KO, enum serializzati,
  ordine del party, compatibilita slot, checkpoint, borsa piena e consegna unica.
- Arte, collisioni, tempi di traversata, presentazione non letale degli slime,
  interazioni di cura, Fuga con rientro fisico, input hardware e intero percorso
  del nuovo dungeon non sono verificati: la geometria nuova non esiste ancora.

Rapporto numerico separato: **480 percorsi / 2304 battaglie**, cinque itinerari,
tre politiche e semi 4100-4131. Partenza reale al livello 1 con HP pieni dopo
Ordalia, 30 Energia, due Fasce e nessun Talismano equipaggiato. Premi e crescita
applicati attraverso il committer esistente, senza level-up curativi.
Zero azioni invalide o risorse fuori limite; massimo dieci round per battaglia.

| Percorso | Vittorie / prove | Round totali | Livello prima / dopo il grant di uscita |
|---|---|---|---|
| Diretto, senza facoltativi o cure della colonia | 96 / 96 | 14-24 | 3 / 4 |
| Colonia e blob, con una cura | 96 / 96 | 21-31 | 4 / 5 |
| Blob prima, confronto slime saltato, una cura | 96 / 96 | 17-27 | 4 / 4 |
| Completo, una cura, B3/Nucleo raccolti | 96 / 96 | 25-38 | 4 / 5 |
| Completo senza riposo, B3/Nucleo raccolti | 95 / 96 | 25-40 | 4 / 5 nelle vittorie |

Le politiche Cautious e SupportAware superano **320/320** percorsi: cura limitata,
Difendi sulle cariche, scorte finite; SupportAware aggiunge i comandi iniziali
disponibili. AttackOnly supera **159/160**: seme 4117, completo senza recupero,
sconfitta al presidio finale. E un limite diagnostico della politica che ignora
ogni recupero, non un errore occultato o una garanzia universale di vittoria.
Massimo cinque Fasce consumate nel percorso completo senza riposo, contando
solo scorte iniziali e ricompense davvero ottenute. Nessun oggetto rigenerato.
Il grant di uscita gia esistente di 122 EXP e applicato una volta dopo la vittoria
finale; non e un nuovo premio della colonia o della Diga.

Audit locale: `~/.cache/divinium-verification/veins-bestiary-7vbKO6`.
I primi tentativi non superati restano nell'audit: tre raccordi di regressione
(ritratti e aspettative sulle vecchie tecniche), conteggio iniziale errato delle
azioni saltate per KO nel misuratore e avvio del test Play Mode in batch.
Non sono stati usati per dichiarare superato il pacchetto.

## Prossimo pacchetto

Nuovo blockout della pianta approvata, poi integrazione dei dialoghi e dei dati
qui verificati. Deve comprendere entrambi gli ordini colonia/blob, ritorni dopo
Diga, bauli persistenti, Sostenere, Percezione, checkpoint e soglia finale
separata. Acqua basata sulla libreria richiesta, da verificare con l'URP attuale.
Solo dopo la prova del percorso si passa all'allestimento Blockbench definitivo
e al collaudo completo; i test numerici non chiudono il bilanciamento percepito.
