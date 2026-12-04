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
dialoghi e gli owner persistenti. Integrazione r29: 21 file modificati e
46 nuovi, nessuna cancellazione o variazione imprevista, nessun nuovo GUID
duplicato e nessuna modifica a Packages o ProjectSettings.

## Build E Prova Nativa

Checkpoint di progetto `bbbb259`, seguito dai soli ritocchi del verificatore
`b62b127` e `c590e8e`, tutti pubblicati prima della rispettiva build.
La build finale usa il codice `c590e8e`, Unity 6000.3.8f1, sei scene,
778.307.608 byte di rapporto, zero errori e quattro avvisi shader non bloccanti.
Cartella: `Builds/Alpha_C1_Linux/`; licenze allegate, simboli diagnostici
separati dalla distribuzione.

Superata nello standalone una nuova partita da slot vuoto, avviata dai menu
effettivi: prologo, celle, Ordalia/Patto, percorso minimo delle Vene con
combattimenti e abilità, riva/logo, Mari Ermi, preparazione del rifugio,
sera/notte/mattino, cancello di Maimoni, partenza, titoli e ritorno al menu.
Superato anche il caricamento del salvataggio ottenuto, in un nuovo processo,
con identità, party, missioni e valuta invariati. Nessun errore o eccezione
nel log delle due prove concluse.
Controllato inoltre l'avvio normale per dodici secondi, senza argomenti
di verifica: nessun autoplay diagnostico o errore; arresto del processo
effettuato deliberatamente dal limite di durata della prova.

Il profilo nativo di collaudo ha applicato 640x480 durante il gameplay;
le tre viewport sopra indicate sono invece controlli Editor. Verificata
la riproduzione dei quattro brani nelle rispettive scene; un campione di
cinque secondi del mix del villaggio sul dispositivo audio isolato era
non silenzioso, con picco -15,87 dBFS e RMS -27,09 dBFS. Questo non costituisce
approvazione artistica o certificazione del mix completo.

Due primi tentativi del verificatore sono stati corretti nelle attese dei
pannelli e della sequenza della notte. Una ricompilazione interrotta dal
riavvio del computer è stata scartata e rieseguita. Il PASS finale appartiene
alla nuova esecuzione completa, non a questi tentativi. I WAV intermedi di
lavorazione sono stati eliminati; sorgenti, loop effettivi e rapporti restano.

Avvisi residui: il compilatore shader svolge un loop con gradienti; nel log
Editor compare inoltre l'avviso preesistente sul nome `CombatTargetArrow.Start`
e un riferimento vuoto nel rapporto Addressables. Il driver del monitor non
fornisce i DPI allo standalone. Non hanno impedito build, rendering e prove;
non vengono presentati come errori nuovi del finale.

Non rieseguita l'intera suite storica, né certificate tutte le vie opzionali,
prestazioni su altri computer, altre piattaforme o controller fisici.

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
