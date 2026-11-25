using System;
using System.Collections.Generic;
using System.Linq;
using DiviniumShardana.SaveSystem;

namespace DiviniumShardana.UI
{
    public enum LoadingTipUnlock { Always, Combat, Reserves, Vision, Support, AbilityWheel, Inn, FastTravel }

    public sealed class LoadingTip
    {
        public string Id { get; }
        public string English { get; }
        public string Italian { get; }
        public LoadingTipUnlock Unlock { get; }
        public LoadingTip(string id, string english, string italian, LoadingTipUnlock unlock = LoadingTipUnlock.Always)
        { Id = id; English = english; Italian = italian; Unlock = unlock; }
    }

    public static class LoadingTipCatalog
    {
        public static IReadOnlyList<LoadingTip> All { get; } = Array.AsReadOnly(new[] {
            new LoadingTip("controls", "Keyboard and controller bindings can be changed in Settings.", "Puoi personalizzare i comandi di tastiera e controller nelle impostazioni."),
            new LoadingTip("settings", "Apply changes before leaving a settings page.", "Applica le modifiche prima di lasciare una pagina delle impostazioni."),
            new LoadingTip("quest_details", "The Quests panel contains the full description of each objective.", "Nel pannello Missioni trovi la descrizione completa degli obiettivi."),
            new LoadingTip("quest_tracking", "Track a quest to keep its current objective close at hand.", "Tieni traccia di una missione per avere il suo obiettivo a portata di mano."),
            new LoadingTip("item_details", "Check an item's effect before using it.", "Controlla l'effetto di un oggetto prima di usarlo."),
            new LoadingTip("item_context", "Some items can be used while exploring; others are meant for battle.", "Alcuni oggetti si usano in esplorazione, altri durante gli scontri."),
            new LoadingTip("dialogue_log", "The dialogue log lets you reread lines you have already seen.", "Il registro del dialogo permette di rileggere le battute gi\u00e0 lette."),
            new LoadingTip("map_modes", "Switch between Zone and World in the Diary's Map panel.", "Nel pannello Mappa del Diario puoi alternare le viste Zona e Mondo."),
            new LoadingTip("map_discovery", "The zone map distinguishes explored areas from places you have not yet seen.", "La mappa della zona distingue gli spazi esplorati da quelli ancora sconosciuti."),
            new LoadingTip("dead_ends", "A dead end can still hide something useful.", "Anche un vicolo cieco pu\u00f2 nascondere qualcosa di utile."),
            new LoadingTip("side_rooms", "Take time to explore side rooms: not every passage is needed to move on.", "Esplora anche le stanze laterali: non tutti i passaggi servono per proseguire."),
            new LoadingTip("shop_prices", "Check the price, quantity and description before buying.", "Prima di acquistare, controlla prezzo, quantit\u00e0 e descrizione."),
            new LoadingTip("selling", "Before selling supplies, check how many you want to keep.", "Prima di vendere le scorte, controlla quante vuoi conservarne."),
            new LoadingTip("party_info", "Open a party member's details to inspect their statistics.", "Apri le informazioni di un membro del gruppo per consultarne le statistiche."),
            new LoadingTip("energy", "Energy accumulated in battle lets you use Techniques.", "L'Energia accumulata in battaglia permette di usare le Tecniche.", LoadingTipUnlock.Combat),
            new LoadingTip("defend", "Defending reduces incoming damage. Attacking is not always the best choice.", "Difendere riduce i danni subiti. Attaccare non \u00e8 sempre la scelta migliore.", LoadingTipUnlock.Combat),
            new LoadingTip("dodge", "Dodging improves your chance of avoiding a hit; it does not guarantee it.", "Schivare aumenta la possibilit\u00e0 di evitare un colpo, ma non lo garantisce.", LoadingTipUnlock.Combat),
            new LoadingTip("speed", "Speed and the chosen command both affect action order.", "La Velocit\u00e0 e il comando scelto influenzano l'ordine delle azioni.", LoadingTipUnlock.Combat),
            new LoadingTip("shared_bag", "The Bag is shared by the whole party.", "La Borsa \u00e8 condivisa da tutto il gruppo.", LoadingTipUnlock.Combat),
            new LoadingTip("bag_round", "The party can plan only one Bag action each round.", "Il gruppo pu\u00f2 pianificare una sola azione Borsa per round.", LoadingTipUnlock.Combat),
            new LoadingTip("technique_details", "Before choosing a Technique, check its cost and target.", "Prima di scegliere una Tecnica, controlla il costo e il bersaglio.", LoadingTipUnlock.Combat),
            new LoadingTip("status_info", "A combatant's details list all their active conditions.", "Le informazioni del combattente elencano tutti i suoi stati attivi.", LoadingTipUnlock.Combat),
            new LoadingTip("nature_element", "Nature and elemental resonance are different traits. Check both in a combatant's details.", "Natura e risonanza elementale sono caratteristiche distinte. Consulta entrambe nelle informazioni del combattente.", LoadingTipUnlock.Combat),
            new LoadingTip("healing_effects", "Healing does not always remove conditions. Check the item's effect.", "Una cura non rimuove necessariamente gli stati alterati. Controlla l'effetto dell'oggetto.", LoadingTipUnlock.Combat),
            new LoadingTip("escape", "Escape is not allowed in every encounter.", "Non tutti gli scontri consentono la fuga.", LoadingTipUnlock.Combat),
            new LoadingTip("switch_cost", "Switching uses the outgoing ally's command. The incoming ally acts next round.", "Il cambio consuma il comando di chi esce. Chi entra agisce dal round successivo.", LoadingTipUnlock.Reserves),
            new LoadingTip("switch_resources", "Switching does not restore Health or Energy, or reset battle limits.", "Il cambio non ripristina Salute o Energia e non azzera i limiti dello scontro.", LoadingTipUnlock.Reserves),
            new LoadingTip("reserve_info", "Check a reserve's Health and Energy before sending them into battle.", "Controlla Salute ed Energia di una riserva prima di mandarla in battaglia.", LoadingTipUnlock.Reserves),
            new LoadingTip("vision", "Abyssal Vision can reveal hidden traces and structures.", "La Vista Abissale pu\u00f2 rivelare tracce e strutture nascoste.", LoadingTipUnlock.Vision),
            new LoadingTip("vision_time", "The marks revealed by Abyssal Vision last only a few moments. Use it again to look once more.", "I segni della Vista Abissale durano pochi istanti. Puoi richiamarla per osservare di nuovo.", LoadingTipUnlock.Vision),
            new LoadingTip("support", "Jonah can use Support to open certain blocked passages.", "Con Sostenere, Jonah pu\u00f2 aprire alcuni passaggi bloccati.", LoadingTipUnlock.Support),
            new LoadingTip("support_hold", "You do not need to keep holding the button while Jonah uses Support.", "Non serve tenere premuto il comando mentre Jonah usa Sostenere.", LoadingTipUnlock.Support),
            new LoadingTip("ability_wheel", "Open the ability wheel to choose the power you want to use while exploring.", "Apri la ruota delle abilit\u00e0 per scegliere il potere da usare nell'esplorazione.", LoadingTipUnlock.AbilityWheel),
            new LoadingTip("inn", "Resting at an inn restores the party's Health and conditions. Check the price before resting.", "Riposare in locanda ripristina Salute e condizioni del gruppo. Controlla il prezzo prima di riposare.", LoadingTipUnlock.Inn),
            new LoadingTip("fast_travel", "Fast travel can take you only to unlocked destinations with an available route.", "Il viaggio rapido porta solo a destinazioni sbloccate con un collegamento disponibile.", LoadingTipUnlock.FastTravel),
            new LoadingTip("inn_travel", "Visiting an inn makes it known to the world map. Fast travel must also be unlocked.", "Visitare una locanda la rende nota alla mappa del mondo. Serve anche lo sblocco del viaggio rapido.", LoadingTipUnlock.FastTravel)
        });

        public static bool IsAvailable(LoadingTip tip, GameSaveData data)
        {
            bool pact = HasFlag(data, GameProgressFlags.PactActive);
            bool vision = pact && HasDialogue(data, "gf01_first_battito_discovery");
            bool support = HasFlag(data, GameProgressFlags.JonahJoined) &&
                data?.party?.members?.Any(m => m != null && m.isAvailable && string.Equals(m.characterId, "jonah", StringComparison.OrdinalIgnoreCase)) == true &&
                HasDialogue(data, "gf01_first_support_approach");
            switch (tip.Unlock)
            {
                case LoadingTipUnlock.Always: return true;
                case LoadingTipUnlock.Combat: return pact;
                case LoadingTipUnlock.Reserves: return pact && data?.party?.members != null &&
                    data.party.activeCharacterIds != null && data.party.activeCharacterIds.Count > 0 &&
                    data.party.members.Any(m => m != null && m.isAvailable && !string.IsNullOrWhiteSpace(m.characterId) &&
                        !data.party.activeCharacterIds.Contains(m.characterId, StringComparer.OrdinalIgnoreCase));
                case LoadingTipUnlock.Vision: return vision;
                case LoadingTipUnlock.Support: return support;
                case LoadingTipUnlock.AbilityWheel: return vision || support;
                case LoadingTipUnlock.Inn: return HasFlag(data, GameProgressFlags.SaDomuFound);
                case LoadingTipUnlock.FastTravel: return HasFlag(data, GameProgressFlags.FastTravelUnlocked);
                default: return false;
            }
        }

        public static int NextIndex(GameSaveData data, int previousIndex)
        {
            var eligible = new List<int>();
            for (int i = 0; i < All.Count; i++) if (IsAvailable(All[i], data)) eligible.Add(i);
            if (eligible.Count > 1) eligible.Remove(previousIndex);
            return eligible[UnityEngine.Random.Range(0, eligible.Count)];
        }

        private static bool HasFlag(GameSaveData data, string flag) => data?.unlockedFlags?.Any(f =>
            string.Equals(GameProgressFlags.Canonicalize(f), flag, StringComparison.OrdinalIgnoreCase)) == true;
        // Read only the destination snapshot; never infer discoveries from the departing scene.
        private static bool HasDialogue(GameSaveData data, string id) => data?.customData?.Any(e =>
            e != null && e.key == "dialogue.completed." + id && e.value == "1") == true;
    }
}
