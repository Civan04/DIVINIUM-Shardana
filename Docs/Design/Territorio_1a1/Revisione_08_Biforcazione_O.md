# Revisione 08: biforcazione dopo C e collegamento diretto da O

28 novembre 2026. Solo pianta; nessuna modifica Unity.

## Modifiche richieste

L'autore conferma di eliminare anche i piccoli laghetti tra O e B, non soltanto il corso che li attraversava. Nella proposta di gioco sono quindi rimossi Cuccuru Sperrau, Su Pischixeddu e Domu Su Cuaddu. Le geometrie originali rimangono intatte nella base reale e nel relativo livello di confronto.

Dopo il passaggio sotto il ponte di C, il corso proveniente da S raggiunge una biforcazione. Un ramo va allo stagnetto piu a sinistra, Pauli Civas; l'altro scende attraverso Funtana Noa e Cuccuru Casu fino a O, presso Pauli Trottas. Non esiste piu il giro da Pauli Civas verso tutti i bacini in sequenza.

Da O parte un unico segmento rettilineo verso il grande stagno meridionale. Questo sostituisce il precedente tracciato tortuoso verso i laghetti rimossi. Non vengono aggiunti percorsi pedonali o nuove uscite.

## Invarianti

Restano identici il fiume a nord di D, la geometria dello stagnetto S e il suo spostamento proposto di 700 m, lo stagno meridionale, R, la struttura urbana da 8 km, i nove ancoraggi e i nove percorsi del catalogo. La grande laguna r5 resta rifiutata. Non sono dedotte quote o velocita dell'acqua: i dettagli dei tracciati sono ancora una proposta da approvare.

`Pianta_01.json` contiene la configurazione corrente r8. L'esportazione attiva e `Acque_08_Biforcazione_O.geojson`; `Acque_07_Nord_Ovest.geojson` e la revisione precedente, non la pianta attiva. Il confronto `Citta e stagno originale` conserva le acque pubblicate prima degli interventi di finzione.

## Verifica

Evidenze durevoli: `/home/ivan-pc/.local/share/divinium-verification/territorio-biforcazione-o-20261128/evidence/`.

Il controllo geometrico verifica rete connessa, assenza dei tre laghetti solo nella proposta, singolo segmento O-stagno, biforcazione fuori dal ponte C dopo il suo attraversamento e due rami che non riattraversano il ponte. Non ci sono nuove acque sulle piattaforme, sulla riva R, sul villaggio o sull'approccio terrestre di Maimoni.

Verifica completata: 90 casi browser sulle cinque viste, tre livelli, due temi e larghezze 320/736/1024 px, senza sovrapposizioni o testo fuori area e senza errori JavaScript. Verificate selezione, tastiera e ripristino dello stato. Confrontate con r7 le geometrie del fiume settentrionale, di S e del bacino meridionale: identiche; percorsi invariati. Ispezionate le viste ravvicinate desktop e mobile. I 56 file Unity protetti sono invariati; `git diff --check` superato.
