# Correnti sotto Atlantide - Vene

16 novembre 2026. Brano originale approvato all'ascolto dall'autore con
"Si, integrala nelle Vene". Approvazione limitata a questo master/riferimento,
non ai nuovi effetti ambientali o a un collaudo acustico dentro Unity.

- `Veins.fur`: unico master canonico editabile con Furnace 0.6.8.3, YMZ280B.
- `Veins_Reference.wav`: esatta proposta ascoltata e approvata, 96 secondi.
- `Veins_Track.json`, `Veins_Verification.json`, `Approval.json`: partitura,
  fonti, misure e hash che distinguono approvazione e verifica tecnica.
- `../../Assets/Audio/Music/Veins/Veins_Loop.wav`: ciclo runtime di 76,8 secondi,
  PCM16 stereo 44100 Hz; nessun fade o normalizzazione applicati all'export.

Viole e violoncello, arpa rada, organo discreto e risposte di flauto; niente
piano, percussioni, voce o drone sintetico. Campioni CC0 VCSL/VSCO e accordatura
relativa approvati, con provenienza nel manifesto `../Studies/Samples/Sources.json`.
Strumenti generici, non registrazioni sarde autenticate. Composizione assistita
da Codex sotto la direzione dell'autore; nessuna melodia preesistente copiata.

Un solo rilascio delle macro, nessuna coda ripetuta. Rendering e rilettura
tramite la vera CLI Furnace in profilo separato. Picco -16,97 dBFS, RMS del
ciclo -32,09 dBFS, zero campioni saturi e discontinuita numerica di loop 0/0.
Queste misure non sono un giudizio sul mix in cuffia o su altoparlanti.

Il ciclo accompagna esplorazione, dialoghi ordinari e pausa; sfuma all'avvio
della musica di battaglia e riparte dal ciclo dopo vittoria o fuga, non durante
il risultato e non nel Game Over. L'uscita committata dalle Vene lo ferma;
caricare un salvataggio gia all'esterno non lo avvia. La cerimonia dell'Arena
mantiene il proprio comportamento, senza ripresa dopo l'Ordalia.

Non rigenerare sopra il master approvato o modificato a mano. Gli export
intermedi si producono in cache e si eliminano dopo verifica, mantenendo solo
master, riferimento scelto, ciclo runtime e rapporti.
