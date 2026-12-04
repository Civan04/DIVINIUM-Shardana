# Chiusura funzionale del Capitolo I - r28

## Ambito

Atlantide r27 è approvata dall'autore come fondale esterno dell'alfa, non come
città esplorabile. Restano invariati dimensioni, due anelli, satelliti, palette
approvata, geografia 1:1, boschi e villaggio di Mari Ermi. Gli approfondimenti
della città giocabile appartengono al capitolo finale previsto dal progetto.

Il percorso della build termina dopo il mattino di Sa domu e la partenza verso
Salinas de Putzu Idu. I rami del crocevia conservano gregge, strada chiusa verso
Memòria de Maimoni e limiti del C1: non sono nuovi percorsi del Capitolo II.

## Contenuti

- Regia della riva: nero iniziale, confronto tra personaggi e città, movimento
  verso il titolo, logo originale adattato allo schermo senza riscrivere il PNG.
- Copione italiano approvato r22 e traduzione inglese: otto conversazioni,
  51 battute, emozioni e proprietari degli eventi originali conservati.
- Interno nativo di Sa domu coerente con Mari Ermi: pareti, basamento, imposte,
  tavolo e due letti. Preparazione, riposo, notte e mattino restano fasi distinte.
- Segnavia dei due rami; osservazione del passaggio libero vicino al gregge,
  anziché dal bivio da cui non sarebbe visibile.
- Dissolvenza finale e titoli scorrevoli IT/EN; ritorno al menu con binding reale.
  Il salvataggio concluso conserva una posizione sicura, non entra nel C2 e non
  ripete ricompense o dialoghi. Ricaricandolo compare una schermata di conclusione.
- Solo audio già approvato: passi del protagonista, ambiente della riva e ripresa
  del tema. Nessun nuovo brano o effetto non approvato.
- Build Linux autonoma, scene C1 selezionate esplicitamente, licenze allegate.
- Correzione condivisa delle interazioni contestuali: il completamento comunica
  l'obiettivo al diario una sola volta. Il caricamento riconcilia gli obiettivi
  singoli già registrati, senza ripetere eventi o ricompense.

## Verifica

Stato al 4 dicembre 2026: pacchetto funzionale integrato e collaudato.

- 278/278 test EditMode mirati superati, nessun errore o test saltato. Non è
  una riesecuzione dell'intera suite storica del progetto.
- Nuova partita autentica completata in Play Mode: prologo, celle, Ordalia/Patto,
  Vene, riva e titolo, Mari Ermi, preparazione del rifugio, sera, riposo, mattino,
  ramo chiuso verso Maimoni, partenza verso Salinas, titoli e ritorno al menu.
- Prova diagnostica separata superata: errori di scrittura gestiti, ripresa del
  mattino e del finale, navigazione con controller virtuale e titoli a tre viewport.
- Salvataggio finale caricato dal menu in un nuovo processo Unity: identità,
  party, missione, inventario, valuta e progressione conservati; posizione sicura,
  nessuna ripetizione della storia o delle ricompense.
- Quattro modelli nativi riaperti in Blockbench; superfici, UV e materiali
  controllati. Segnavia verificati anche con un confronto dei pixel renderizzati.
- Build Linux x86_64 riuscita con sei scene: 719.647.435 byte, zero errori e
  quattro avvisi di build. Avvio, menu e nuova partita/prologo verificati
  nell'eseguibile nativo con input reali; il capitolo completo è stato percorso
  in Play Mode, non una seconda volta nell'eseguibile.
- Integrazione confrontata con la base: 40 file modificati e 73 aggiunti entro
  l'elenco autorizzato; nessuna cancellazione, differenza fuori ambito o nuovo
  GUID duplicato. File trasferiti identici alla copia collaudata; Packages e
  ProjectSettings preservati.

Build disponibile in `Builds/Alpha_C1_Linux/`; mantenere insieme eseguibile,
cartella dati e librerie. Nessun commit o push effettuato in questo pacchetto.

Evidenze: `~/.local/share/divinium-verification/alpha-closure-20261203/evidence/`.
La copia di collaudo è fuori dalla cache. Salvataggi e preferenze reali dell'autore
non sono usati; l'integrazione trasferisce solo file esplicitamente autorizzati
dal manifesto `Tools/Art/integrate-alpha-closure.cjs`.

La prova continua usa una vera nuova partita e le normali scelte dell'interfaccia.
La prova diagnostica separata verifica errori di scrittura, caricamento e controller
virtuale: non sostituisce la prova continua. Le catture sono rendering Unity reali.

## Limiti Artistici

Sprite NPC, busti parlanti e altri elementi 2D ancora da produrre rimangono
provvisori. Non sono certificati controller fisici, prestazioni su altri computer
o ascolto finale del mix. Non vengono creati contenuti esplorabili C2-C5.
