# Mari Ermi - danni e disposizione r18

Studio del 1 dicembre 2026, approvato dall'autore il 2 dicembre. Il successivo [montaggio r18](Mari_Ermi_18_Montaggio.md) realizza i quattro danni e le posizioni qui descritte, senza cambiare la pianta. Fonte metrica: pianta r12, ingressi r15, spazi r16 e paesaggio r17, conservati senza modifiche. Le sezioni seguenti documentano lo studio approvato; il documento di montaggio riporta lo stato Unity corrente.

## Danni proposti

- **P0 - Integra consumata:** modello madre approvato, non legno nuovo.
- **P1 - Pali spezzati:** tre o quattro pali centrali a quote irregolari, traverse ancora sostenute; niente pezzi sospesi o rotture tutte uguali.
- **P2 - Campata ceduta:** monconi e porzione appoggiata al suolo verso l'esterno, mai attraverso una via. I frammenti restano parte del modello, non oggetti raccoglibili.
- **PX - Tratto scomparso:** assenza di una campata, non un altro modello da creare. Mantiene liberi gli alberi gia presenti.
- **L0 - Lampione integro spento:** modello madre approvato. Nessuna luce aggiunta in questa fase.
- **L1 - Lanterna mancante:** palo e braccio rimangono, gancio piegato; eventuali resti raccolti alla base sul lato esterno al passaggio.
- **L2 - Palo spezzato:** moncone di circa 40 cm, parte superiore appoggiata a terra verso l'esterno. Nessun elemento galleggiante.

Le parti esposte dalle rotture hanno superfici chiuse, materiali coerenti e spigoli irregolari leggibili. La distribuzione raggruppa i danni in tratti, senza alternanza uniforme lungo tutto il perimetro. I quattro danni sono ora modelli nativi distinti, derivati dai due modelli madre approvati.

## Palizzata

Otto tratti T1-T8 ricostruiscono un vecchio perimetro difensivo irregolare ai margini del villaggio, fuori da case, orti, lavori e sentieri. Non sono una nuova barriera tecnica del mondo. La rovina lascia leggere l'antico recinto senza trasformare il villaggio in una fortezza integra.

Due varchi proposti: orientale sulla via gia esistente verso il bivio (8 m) e occidentale di servizio (6 m). Il secondo non crea una nuova strada di campagna. La palizzata non taglia la piazza, le corti o l'accesso al deposito.

Ingombro studiato: 118 posizioni modulari, 61 integre, 33 spezzate, 20 cedute e quattro assenti per rispettare gli alberi. Sono quantita della proposta, non una quota obbligatoria di oggetti. Le parti crollate si appoggiano all'esterno; il montaggio futuro dovra raccordare i singoli giunti sul terreno.

## Lampioni

Dieci punti lungo gli spazi un tempo utilizzati: ingresso orientale, piazza, casa comune, mercato, corte C1, deposito e vicoli. Non una fila a distanza perfettamente costante, ne un lampione per ogni abitazione.

Sei integri, due senza lanterna e due crollati. Tutti spenti. Il punto vicino a H1/C1 non sceglie in anticipo la casa del gruppo: la scelta rimane narrativa. L'eventuale accensione successiva della base non viene implementata qui.

## Cespugli

Sessantaquattro istanze del modello approvato, raccolte in dodici gruppi B01-B12. Le tre macchie A1/A2/A3 gia disegnate sono conservate; altri gruppi accompagnano i ruderi H3, H7 e H10, i bordi delle corti e degli orti e la transizione verso i boschi. Nessun cespuglio nella piazza o davanti a una porta.

Si mantiene la dimensione del modello approvato: niente alberi rimpiccioliti e niente nuove forme di vegetazione. Distribuzione irregolare con un margine conservativo di circa 1,15 m dal centro e almeno 2,04 m tra i centri. In Unity andra verificata anche la leggibilita dalle telecamere, non certificabile dalla sola pianta.

## Vincoli e verifica

- Case, sentieri, approcci alle porte, corti, orti, spazi di lavoro e piazza sono aree protette; gli ingombri proposti non le attraversano.
- I tronchi esistenti sono rispettati, senza spostare alberi per far entrare la nuova proposta.
- Nessuna fontana, servizio, uscita di campagna, missione o collegamento alla riva viene aggiunto.
- Modelli madre, materiali, campagna e salvataggi non cambiano. Il montaggio aggiunge un solo gruppo alla scena di studio del territorio, senza sovrapporre una seconda copia del villaggio.

`Mari_Ermi_Allestimento_18.json` contiene tutte le coordinate, gli orientamenti, i gruppi, le varianti e gli hash delle sei fonti. Stato dopo il montaggio: `implemented_in_study`, `approved: true`, `damageModelsCreated: true`. Il disegno interattivo conserva la proposta approvata; le coordinate sono trasferite in `VillageFurnishing.json` senza riposizionamenti.

Generazione e controllo degli ingombri: `Tools/Art/prepare-mari-ermi-furnishing-plan.py`. Verifica della pianta interattiva: `Tools/Art/test-mari-ermi-furnishing-preview.cjs`.

Evidenze: `/home/ivan-pc/.local/share/divinium-verification/mari-ermi-furnishing-plan-20261201/evidence/`, fuori dalla cache del browser. `LayoutGeometry.json` registra i controlli 2D; `PlanBrowser.json` i temi, le larghezze e le interazioni; `IntegrationIntegrity.json` il confronto con la base del turno. Nessun test Unity viene richiesto o dichiarato per questa proposta solo grafica.
