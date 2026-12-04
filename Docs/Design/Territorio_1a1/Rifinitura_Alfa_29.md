# Rifinitura Alfa C1 - r29

## Richiesta Dell'Autore

Correggere i punti emersi dalla revisione, quindi commit e push, build Linux e
prova dello standalone. Colori e materiali dei cartelli non cambiano: soltanto
il font viene abbinato al gioco. Per i titoli si usa invece la palette condivisa.

## Contenuti

- Atlantide e titolo: la città sfuma prima del logo; il titolo centrato resta
  per tre secondi sul nero, poi sfuma e lascia spazio all'arrivo a Mari Ermi.
  Conservati skip, riduzione movimento e recupero dopo errori di scrittura.
- Introduzione al villaggio in due inquadrature, senza cambiare disposizione
  o dimensioni degli edifici. Kaelo e Jonah vengono separati nella messa in scena.
- Casa con soffitto e pareti opachi, camera interna senza proiezione di taglio.
  Lucerne calde dopo la preparazione del rifugio; minimappa ancora in sezione.
- Cancello chiuso in legno, pilastri e muri lungo il ramo di Memòria de Maimoni;
  stesso confine C1 e stessa interazione, senza aprire il capitolo successivo.
- Cartelli con Alegreya Sans SC, mantenendo legno, colori e orientamento.
- Titoli con font e colori del tema condiviso, senza una palette parallela.
- Movimento finale di entrambi gli attori con animazione non congelata dalla
  pausa; avviso e pulsante Riprova anche se fallisce il salvataggio iniziale.
- Ricevuta persistente della notifica EXP delle Vene, senza assegnazioni extra.
- Quattro brani nativi per riva, villaggio, rifugio e titoli. Destinati alla
  prossima prova dell'autore; non equivalgono a una sua approvazione musicale.

## Collaudo

Preflight Editor completato: 337/337 test mirati superati, zero skip;
diagnostica separata del finale con errori di scrittura, controller virtuale
e viewport 1920x1080, 3440x1440 e 640x360 superata. Nuova partita continua
dal menu, prologo, celle, Ordalia/Patto, Vene, riva, Mari Ermi, preparazione
del rifugio, sera/notte/mattino, due rami del crocevia, titoli e ritorno al
menu superata. Tre test dei quattro sorgenti musicali e dei WAV superati.

Verificati anche i sette modelli nativi con esportazione e riapertura in
Blockbench, UV e superfici chiuse. L'integrazione conserva gli eventi dei
dialoghi e gli owner persistenti. Build Linux e prova nativa restano il
passaggio successivo al commit/push, non sono sostituite dai test Editor.

Evidenze fuori dalla cache:
`~/.local/share/divinium-verification/alpha-polish-20261204/evidence/`.

Il verificatore dello standalone si attiva soltanto con un argomento esplicito,
una cartella autorizzata da un file marcatore e un profilo utente di collaudo.
Percorre il gioco tramite input, interazioni e comandi di combattimento; non
inietta vittorie, livelli, ricompense, flag di storia o teletrasporti diagnostici.
Senza questi requisiti non viene creato e la build si avvia normalmente.

I test diagnostici Editor con fixture restano separati dalla nuova partita
continua e dalla prova nativa. Sprite e busti 2D ancora da produrre rimangono
provvisori; nessun contenuto C2-C5 o nuova città esplorabile viene aggiunto.
