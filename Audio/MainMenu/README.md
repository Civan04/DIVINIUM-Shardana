# La soglia del mare - Legami

6 novembre 2026. **Composizione approvata all'ascolto dall'autore e integrata
nel menu Unity.** Promosso esattamente il master ascoltato, senza altri ritocchi.
Un solo master corrente e un riferimento approvato; la cartella Proposal e
rimossa. Sostituisce il precedente arrangiamento quasi interamente pianistico.

## Direzione e struttura

Un motivo riconoscibile passa fra voci diverse: non tre inni di fazione o
un'equivalenza fra natura biologica e moralita. Riferimento condiviso con
l'autore: differenza fra decidere per gli altri e scegliere di prendersene
cura insieme. Il tema mantiene movimento e domande, non racconta il finale.

6/8, semiminima puntata 60 BPM, semiminima 90. Sei battute introduttive,
48 cicliche: quattro sezioni di dodici battute, 24 secondi ciascuna.

| Nell'ascolto | Sezione | Trattamento del motivo |
|---|---|---|
| 0:00 | Introduzione, 12 s | Piano/arpa, anticipazione del motivo |
| 0:12 | Vicinanza | Motivo al piano, accompagnamento piu aperto del precedente |
| 0:36 | Grandezza | Viole in primo piano, archi e organo discreto, senza marcia cerimoniale |
| 1:00 | Ambiguita | Stesso gesto nel registro del violoncello, prestiti modali e sospensioni |
| 1:24 | Legame | Ritorno al piano con archi, arpa, flauto e pochi accenti ritmici |
| 1:48 | Ritorno del ciclo | Ripresa di Vicinanza; fade solo negli ultimi quattro secondi dell'ascolto |

L'apertura riconoscibile D-A-F-E-D-G-F-E e conservata e variata, non una
trascrizione di un tema esistente. Re dorico con prestiti Bb/Eb nella sezione
centrale; niente associazione maggiore=angeli/minore=demoni. Nessuna voce,
marimba, campanaccio o registrazione dichiarata autentica della tradizione sarda.

## Master, fonti e conservazione

- `MainMenu.fur`: unico master corrente approvato, Furnace formato 127 / YMZ280B,
  otto canali/strumenti e dodici campioni inclusi. Editabile, non dipendenza Unity.
- `MainMenu_Track.json`: tempo, sezioni, provenienza e hash del master.
- `MainMenu_Reference.wav`: unico riferimento approvato, PCM16 stereo 44100 Hz,
  120 s, rinominato senza alterare il precedente ascolto.
- `MainMenu_Verification.json`: misure native e hash dell'ascolto/derivati.
- `Approval.json`: data, ambito e hash esatti approvati.
- `../../Assets/Audio/Music/MainMenu/MainMenu_Loop.wav`: ciclo runtime di 96 s.
  Stesso percorso/GUID, import PCM, mixer e fade del menu precedente. L'intro
  del master resta nel riferimento d'ascolto, non viene aggiunta al player del menu.

Riusati i tre campioni del piano Kawai in `../Prologue/Samples` e la banca
in `../Studies/Samples`, con l'accordatura relativa gia approvata. Sorgenti
WAV e relativi header del piano immutati; mapping dei tre sample su nuovi indici
nel modulo. Arpa condivisa una sola volta, nessun nuovo file WAV sorgente copiato.
Tutte le macro volume hanno rilascio singolo, senza loop della coda; almeno
dieci tick di spazio prima dei riattacchi contro i nove del rilascio.

VCSL e VSCO-2-CE, CC0: Versilian Studios / Sam Gossner e Simon Dalzell per VSCO.
Licenze, URL, commit e hash nei due manifest sorgente. Il renderer verifica
entrambi i manifest prima degli export; il master include il PCM necessario.
Composizione assistita da Codex sotto la direzione di Ivan Carnassale / Divano Studios.

## Verifiche

- Rilettura/render con Furnace 0.6.8.3 (232), configurazione isolata.
- Intro 12 s, ciclo 96 s, apertura 108 s, ascolto 120 s.
- Zero saturazioni; giunzione numerica 0/0, apertura coerente col render continuo.
- -25,0 LUFS, true peak -10,6 dBFS; escursione RMS fra le otto frasi 3,00 dB.
- Primo render con calo misurato agli archi ribilanciato nella sola partitura;
  media Grandezza ora non oltre 3 dB sotto Vicinanza. Nessuna normalizzazione,
  limiter, riverbero esterno o fade del ciclo per nascondere il ritorno.
- 52 test audio: motivo/forma/ruoli, note e code comprese le giunzioni, durata
  dei campioni, banca/mapping, doppia provenienza e rifiuto dei dati alterati,
  protezione dei master manuali/approvati, hash/formato e regressioni precedenti.
- Rirender della nuova composizione identico all'ascolto approvato. Nel pacchetto
  precedente era stato verificato anche il vecchio menu prima della sostituzione.

Le misure sono distinte dall'approvazione artistica dell'autore. Quattro test
Unity Edit Mode mirati Menu/Prologo superati; Play Mode da vera Nuova partita,
avvio del nuovo tema e arresto prima del prologo, presentazione e ritorni verificati.
Un solo assert Editor aggiornato da 64 a 96 s: nessuna logica UI/runtime modificata.
Scena, GUID, impostazioni d'import e personalizzazioni immutati. Non un nuovo
integrale C1, build esterna o ascolto fisico del mix da Codex.
Audit proposta: `~/.cache/divinium-verification/menu-theme-proposal-h171vi76/`.
Audit integrazione: `~/.cache/divinium-verification/menu-approved-prologue-review-_4ts67nx/`.

Writer e renderer esistenti riusati: `build_main_menu.py --proposal` e render
con `--stem MainMenu --spec Audio/MainMenu/MainMenu_Track.json`.
Master correnti/manuali protetti anche da `--replace-generated`; mai rigenerare
implicitamente la versione approvata. Tutti i WAV nativi e gli export non usati
eliminati con `TemporaryDirectory`; restano un solo riferimento e il loop runtime.
Prossimo: riesame del Prologo e delle Celle, prima delle Vene.
