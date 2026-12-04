# Mari Ermi r21 - integrazione nella campagna

2 dicembre 2026. Il montaggio approvato r19 e collegato alla campagna senza ricostruire il territorio, cambiare la geografia o anticipare i boschi dei capitoli futuri. La scena di studio resta disponibile per confronti; non e piu l'unico luogo dove vedere il villaggio.

Precisazione successiva dell'autore: questo e il raccordo tecnico, non la chiusura artistica della riva. Atlantide e ancora uno studio volumetrico; il titolo attuale e troppo piccolo. [Storyboard e copione r22](Riva_SaDomu_22_Storyboard_Dialoghi.md) propongono la nuova regia e tutti i dialoghi fino alla fine del capitolo. Il modello definitivo, il montaggio e l'integrazione dei testi nuovi restano da eseguire dopo l'approvazione.

## Flusso giocabile

1. La sequenza esistente di uscita dalle Vene mantiene requisiti e ricompensa individuale di 122 XP per Kaelo e Jonah. Carica `Chapter01_Territory` all'arrivo `veins_exterior`, con sola transizione nera.
2. Sulla riva isolata i personaggi sono immobili e vicini. Vengono riutilizzati i dialoghi dell'alba esistenti, senza riscriverli o aggiungere un percorso pedonale verso il villaggio.
3. Il logo esistente sale dietro la citta 3D, con profondita reale, non come una seconda immagine sull'HUD. L'animazione dura quattro secondi e mantiene due secondi di lettura. Riduci movimento mostra il titolo senza salita.
4. La conclusione registrata del logo attiva un'ellissi con fade nero e ricarica la stessa scena all'arrivo `mari_ermi_arrival`, nella piazza del villaggio. La riva non e piu raggiungibile dopo questo passaggio.
5. Jonah segue il giocatore come unico compagno visibile. La scoperta del rifugio e la scelta narrativa della casa riutilizzano i dialoghi e i requisiti gia presenti. Si entra nell'interno `Chapter01_SaDomu`; l'uscita riporta alla porta della stessa casa nel nuovo villaggio.

I passaggi sono transazioni del sistema di salvataggio esistente. Interrompere un dialogo, ricaricare il villaggio o riprovare dopo un errore di scrittura non aggiunge esperienza, cure, monete o oggetti. La notifica della ricompensa di uscita viene differita al villaggio soltanto se esiste la ricevuta della ricompensa effettivamente assegnata.

## Scena e sistemi conservati

- Scena nuova: `Assets/Scenes/Story/Chapter01/Chapter01_Territory.unity`, aggiunta alla lista di build senza rimuovere scene esistenti.
- Terrain, acqua, case, mercato, casa comune, deposito, palizzata, lampioni spenti, cespugli e masse vegetali sono quelli approvati. Nessuna modifica ai file artistici nativi o ai prefab ambientali.
- Un solo PlayerMotor, un solo party salvabile, un solo Jonah che segue; rimossi nella nuova scena il personaggio di prova, gli hotkey e le componenti di studio.
- La riva blocca il CharacterController, non il PlayerMotor: i servizi fondamentali del salvataggio rimangono attivi. Camera cinematografica sulla riva, camera orbitale del territorio nel villaggio; orientamento sicuro tornando dalla casa.
- Minimap/diario usano un'area locale Mari Ermi e una calibrazione sulla mappa mondiale esistente. Nessun TP aggiunto, sblocco automatico della casa o rivelazione delle localita future.
- Gregge e strada chiusa conservano i blocchi fisici del capitolo 1. Nessun nuovo incontro e nessun nuovo nemico.
- I salvataggi gia rimasti nel vecchio esterno delle Vene sono trasferiti attraverso il servizio standard: sulla riva se il logo non e stato concluso, nel villaggio se e gia stato registrato. Nessuna alterazione manuale del party o della progressione.

## Verifiche

Collaudo nell'installazione isolata di Unity 6000.3.8f1, con slot, checkpoint e impostazioni di prova ripristinati a fine sessione. Evidenze durevoli fuori dalla cache del browser:

`/home/ivan-pc/.local/share/divinium-verification/territory-story-20261202/evidence/`

- `EditModeFinal.xml`: 22 test superati, nessuno saltato; sequenze, servizi di ripristino, costa conservata, dialoghi, destinazioni e calibrazione cartografica.
- `PlayMode.json` e `PlayModeVerified.log`: dialogo interrotto e ripreso, errore di scrittura del logo e successivo tentativo, ellissi, ricaricamento del villaggio, movimento reale, unico follower, scoperta/ingresso/ritorno dalla casa, conservazione di HP, XP, inventario e Bronzo, recupero di un salvataggio del vecchio esterno.
- `Images/`: riva con dialogo, titolo e ritorno al villaggio a 640x360, 1920x1080 e 3440x1440. Controllo visivo del titolo non coperto dalle guglie e della camera dopo il ritorno.
- `SemanticAudit.json`: modifiche limitate alle destinazioni e al ponte di compatibilita dei salvataggi; tutti gli altri record delle due scene originali conservati byte per byte, senza riscritture automatiche di prefab o dati missione.
- `IntegrationIntegrity.json`: confronto con i 9.292 file della baseline, controllo dei GUID nuovi, dei file trasferiti e dell'assenza di modifiche artistiche o alle impostazioni estranee.

La prova parte da un salvataggio diagnostico post-Vene: non certifica una nuova partita completa dall'inizio del capitolo. L'audio e stato disabilitato solo nel progetto isolato durante il collaudo grafico per un problema nativo FMOD e poi ripristinato; non e un nuovo ascolto o un'approvazione musicale. Il progetto principale mantiene l'audio abilitato.

## Perimetro e seguito

La disposizione vegetale r20 e approvata; le foreste regionali F1-F5 restano pianificazione per i capitoli futuri. Non sono stati ridisegnati il villaggio, Atlantide, gli sprite o le teste parlanti. L'interno e la narrazione serale di Sa domu sono conservati, non rifatti in questo pacchetto. Prima di chiudere il segmento servono approvazione del copione r22, modello definitivo di Atlantide, regia della riva e del titolo, rifinitura di Sa domu, finale e titoli della build, con verifica completa della consegna. Questa integrazione non dichiara terminato tutto il capitolo.
