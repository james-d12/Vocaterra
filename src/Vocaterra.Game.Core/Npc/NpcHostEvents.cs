using System.Globalization;
using Vocaterra.Game.Core.Items;
using Vocaterra.Game.Core.Language.Phrases;
using Vocaterra.Game.Core.Language.Words;

namespace Vocaterra.Game.Core.Npc;

/// <summary>What a host event does to the world (the game's meaning of the core's opaque event names).</summary>
public enum NpcEffectKind
{
    /// <summary>Nothing happens in the world (the event is a note for the log, or for a later milestone).</summary>
    None,

    /// <summary>The NPC puts an item in the inventory: one, a fixed number, or the number the learner asked for (village-plan V02).</summary>
    GiveItem,

    /// <summary>The NPC sends the player to the nearest block of a noun: the beacon is set on it.</summary>
    PointAtNoun,

    /// <summary>The NPC sends the player to a named place of the scene, a point or a named prop (village-plan V02): the beacon is set on it.</summary>
    PointAtPlace,

    /// <summary>
    /// The NPC sends the player to the place the learner named, read from a slot of the verdict (village-plan V02, <c>place</c>): a word a label of the scene
    /// shows, or else a catalogue noun's nearest block (<see cref="Navigation.ScenePlaces"/>); a word that is neither is answered with <c>&lt;npc&gt;.unknown_place</c>.
    /// </summary>
    PointAtSlot,

    /// <summary>The NPC takes items from the inventory (village-plan V03), all of them or none.</summary>
    TakeItem,

    /// <summary>
    /// The NPC sells an item at a price in coins (village-plan V03): as many as the learner asked for (the verdict's <c>qty</c>; one with no number; no cap since V19, the
    /// coins and the bag are the bound) for that many times the price. Otherwise nothing changes hands, and the NPC says why (<see cref="NpcEffect.ExchangeMiss"/>): asked
    /// for another item (V15) <c>&lt;npc&gt;.wont_sell</c>, for none (<c>quiero cero panes</c>, V19) <c>&lt;npc&gt;.none_asked</c>, with too few coins
    /// <c>&lt;npc&gt;.cant_pay</c>, and with no room in the bag for the items (V19) <c>&lt;npc&gt;.no_room</c>.
    /// </summary>
    Sell,

    /// <summary>
    /// The NPC buys an item at a price in coins (village-plan V15, the stall's <see cref="Sell"/> turned round): the learner sells (<c>vendo madera</c>) and is paid the price
    /// for each item taken, as many as the learner said (<c>qty</c>, at most what the bag holds) or, with no number, every one the bag holds. Otherwise nothing changes
    /// hands, and the NPC says why (<see cref="NpcEffect.ExchangeMiss"/>): another item offered <c>&lt;npc&gt;.wont_buy</c>, none in the bag <c>&lt;npc&gt;.cant_sell</c>,
    /// none offered (<c>vendo cero bloques de madera</c>, V19) <c>&lt;npc&gt;.none_offered</c>, and no room in the bag for the coins (V19) <c>&lt;npc&gt;.no_room</c>.
    /// </summary>
    Buy,

    /// <summary>The learner asked the teacher at a station to play the instruction again (W08, <c>procedure_repeat</c>): the runner counts it and the station plays the row.</summary>
    ProcedureRepeat,

    /// <summary>The learner asked the teacher at a station for the slow recording (W08, <c>procedure_slower</c>).</summary>
    ProcedureSlower,

    /// <summary>The learner asked the teacher at a station for help (W08, <c>procedure_help</c>): what the H key does.</summary>
    ProcedureHelp,

    /// <summary>
    /// The teacher gives the ingredients the run still lacks (W08, <c>give_missing</c>, design decision 20): always for the first bake, and then once per in-game day. Otherwise nothing
    /// is given and the teacher says why (<see cref="NpcHostEvents.NothingMissing"/>, <see cref="NpcHostEvents.GiftUsed"/>, <see cref="NpcHostEvents.NoRoom"/>).
    /// </summary>
    GiveMissing,

    /// <summary>The teacher teaches a procedure (W08, <c>teach_recipe</c>): it joins the procedures the learner knows. With no <see cref="NpcEffect.Procedure"/> it is the one the NPC teaches.</summary>
    TeachRecipe,

    /// <summary>The learner accepted the offer to bake (W08, <c>start_procedure</c>): the station opens for the procedure the NPC teaches, and the teacher enters teaching. Nothing happens when the NPC teaches none.</summary>
    StartProcedure,

    /// <summary>The player is given lodging (Y05, <c>grant_lodging</c>): a sleep place whose access is <c>lodging</c> (the inn's bed) can be slept at from then on, for good. A second grant changes nothing.</summary>
    GrantLodging,

    /// <summary>
    /// The player buys the plot they marked (Y11, <c>sell_plot</c>): the price in coins (<see cref="Land.LandRules.PlotPrice"/>) goes, the plot is owned and the item (the camp kit) comes, all or nothing
    /// (<see cref="Session.VoxelSession.SellPlot"/>). The misses are <c>&lt;npc&gt;.already_owned</c>, <c>no_plot</c>, <c>no_stake</c>, <c>cant_pay</c> and <c>no_room</c> (<see cref="NpcEffect.PlotMiss"/>).
    /// </summary>
    SellPlot,
}

/// <summary>
/// One entry of the host-event table: a world effect of a host event.
/// </summary>
/// <param name="Kind">What the effect does.</param>
/// <param name="Item">For <see cref="NpcEffectKind.GiveItem"/>, <see cref="NpcEffectKind.TakeItem"/>, <see cref="NpcEffectKind.Sell"/>, <see cref="NpcEffectKind.Buy"/> and <see cref="NpcEffectKind.SellPlot"/> (the camp kit that comes with the plot): the item.</param>
/// <param name="Noun">For <see cref="NpcEffectKind.PointAtNoun"/>: the catalogue noun the beacon goes to.</param>
/// <param name="Count">For <see cref="NpcEffectKind.GiveItem"/> and <see cref="NpcEffectKind.TakeItem"/>: how many, when <paramref name="CountSlot"/> does not say.</param>
/// <param name="CountSlot">For <see cref="NpcEffectKind.GiveItem"/> and <see cref="NpcEffectKind.TakeItem"/>: the slot of the verdict that says how many (<see cref="QuantitySlot"/>), or <see langword="null"/> for <paramref name="Count"/>.</param>
/// <param name="Place">For <see cref="NpcEffectKind.PointAtPlace"/>: the scene's name of the place (<c>stall</c>, <c>river</c>).</param>
/// <param name="Slot">For <see cref="NpcEffectKind.PointAtSlot"/>: the slot of the verdict that names the place (<c>place</c>).</param>
/// <param name="Price">For <see cref="NpcEffectKind.Sell"/> and <see cref="NpcEffectKind.Buy"/>: the price of one item, in coins.</param>
/// <param name="Instead">For a gift with <paramref name="Asked"/> (V21b): the catalogue nouns the NPC gives something else for, by the suffix of the host event it answers instead (the stall's <c>pan</c>: <c>give_bread</c>, so a request for bread gets the bread and no refusal).</param>
/// <param name="Procedure">For <see cref="NpcEffectKind.TeachRecipe"/> and <see cref="NpcEffectKind.StartProcedure"/> (W08): the procedure's id, or empty for the one the NPC teaches (so a bundle with no procedure can map the event and nothing happens).</param>
/// <param name="Prices">For <see cref="NpcEffectKind.Sell"/> and <see cref="NpcEffectKind.Buy"/> (W04, a price list): the price of one item in coins, by the catalogue noun the learner names in the <see cref="ItemSlot"/> slot (<c>pan</c>: 2, <c>harina</c>: 1); then <see cref="Item"/> and <see cref="Price"/> are unused and <see cref="For"/> gives the fixed effect of the item named. <see langword="null"/>: the one item and price of the entry.</param>
/// <param name="Asked">For <see cref="NpcEffectKind.GiveItem"/> (V21): the catalogue nouns whose request the NPC answers with the gift (the stall's <c>agua</c> and <c>botella</c>, the mayor's <c>pan</c>); a request for another noun is a miss, <c>&lt;npc&gt;.wont_sell</c>. <see langword="null"/>: the gift is not conditioned on the request. For <see cref="NpcEffectKind.GrantLodging"/> these are the room and bed lemmas in the lexicon.</param>
public sealed record NpcEffect(
    NpcEffectKind Kind,
    ItemId Item = ItemId.Wood,
    string Noun = "",
    int Count = 1,
    string? CountSlot = null,
    string Place = "",
    string Slot = "",
    int Price = 0,
    IReadOnlyList<string>? Asked = null,
    IReadOnlyDictionary<string, string>? Instead = null,
    string Procedure = "",
    IReadOnlyDictionary<string, int>? Prices = null)
{
    /// <summary>The verdict's slot of a number the learner said (<c>quiero dos panes</c>: <c>2</c>), the core's <c>[NUM:qty]</c>.</summary>
    public const string QuantitySlot = "qty";

    /// <summary>The verdict's slot of the item a line names (<c>vendo madera</c>: <c>madera</c>), the core's <c>[NOUN:item]</c>.</summary>
    public const string ItemSlot = "item";

    /// <summary>
    /// The most items a gift or a take by the number the learner said moves at once (<see cref="CountSlot"/>, a <c>give_item</c> or <c>take_item</c> whose count is
    /// <c>qty</c>; village-plan 3.7): a larger number is read as this many, so no talk makes items out of nothing. A purchase and a sale have no cap since V19 (the
    /// review's R9): their bound is the coins, the goods and the bag.
    /// </summary>
    public const int MaxQuantity = 5;

    /// <summary>The effect that gives <paramref name="count"/> of <paramref name="item"/> (one by default).</summary>
    public static NpcEffect Give(ItemId item, int count = 1) => new(NpcEffectKind.GiveItem, item, Count: count);

    /// <summary>The effect that gives as many of <paramref name="item"/> as the learner asked for (<see cref="Quantity"/>).</summary>
    public static NpcEffect GiveAsked(ItemId item) => new(NpcEffectKind.GiveItem, item, CountSlot: QuantitySlot);

    /// <summary>The effect that points at the nearest block of <paramref name="noun"/>.</summary>
    public static NpcEffect PointAt(string noun) => new(NpcEffectKind.PointAtNoun, Noun: noun);

    /// <summary>The effect that points at the scene's place <paramref name="place"/>.</summary>
    public static NpcEffect PointAtPlaceNamed(string place) => new(NpcEffectKind.PointAtPlace, Place: place);

    /// <summary>The effect that points at the place the verdict's slot <paramref name="slot"/> names.</summary>
    public static NpcEffect PointAtSlotNamed(string slot) => new(NpcEffectKind.PointAtSlot, Slot: slot);

    /// <summary>The effect that takes <paramref name="count"/> of <paramref name="item"/> (one by default).</summary>
    public static NpcEffect Take(ItemId item, int count = 1) => new(NpcEffectKind.TakeItem, item, Count: count);

    /// <summary>The effect that sells <paramref name="item"/> at <paramref name="price"/> coins each.</summary>
    public static NpcEffect SellAt(ItemId item, int price) => new(NpcEffectKind.Sell, item, Price: price);

    /// <summary>The effect that buys <paramref name="item"/> from the learner at <paramref name="price"/> coins each (village-plan V15).</summary>
    public static NpcEffect BuyAt(ItemId item, int price) => new(NpcEffectKind.Buy, item, Price: price);

    /// <summary>The effect that sells whatever <paramref name="prices"/> lists, by the noun the learner names (W04): each noun at its own price in coins.</summary>
    public static NpcEffect SellList(IReadOnlyDictionary<string, int> prices) => new(NpcEffectKind.Sell, Prices: prices);

    /// <summary>The effect that buys whatever <paramref name="prices"/> lists, by the noun the learner names (W04): each noun at its own price in coins.</summary>
    public static NpcEffect BuyList(IReadOnlyDictionary<string, int> prices) => new(NpcEffectKind.Buy, Prices: prices);

    /// <summary>
    /// The fixed effect a price list comes to for a noun (W04): the item the noun names (its first) at the noun's price, or <see langword="null"/> when this effect has no price
    /// list, the noun is not on it or names no item.
    /// </summary>
    /// <param name="noun">The catalogue noun the learner named.</param>
    public NpcEffect? Priced(NounEntry noun)
    {
        ArgumentNullException.ThrowIfNull(noun);
        return Prices is not null && Prices.TryGetValue(noun.Lemma, out var price) && noun.Items.Count > 0 ? this with { Item = noun.Items[0], Price = price, Prices = null } : null;
    }

    /// <summary>
    /// The effect to carry out for a verdict (W04): this one when it has no price list, else the fixed effect of the noun the item slot names (<see cref="Priced"/>), or this
    /// one when the line names none on the list (then <see cref="ExchangeMiss"/> answers <c>wont_sell</c> or <c>wont_buy</c> and nothing is carried out).
    /// </summary>
    /// <param name="slots">The verdict's slots.</param>
    /// <param name="nouns">The noun catalogue.</param>
    public NpcEffect For(IReadOnlyDictionary<string, string> slots, NounCatalog nouns)
    {
        ArgumentNullException.ThrowIfNull(slots);
        ArgumentNullException.ThrowIfNull(nouns);
        return Prices is null ? this : slots.TryGetValue(ItemSlot, out var word) && nouns.ForLemma(word) is { } noun && Priced(noun) is { } fixedEffect ? fixedEffect : this;
    }

    /// <summary>
    /// The verdict's slots as the host's effects read them (V15b): an indefinite article before the item (<c>vendo un bloque de madera</c>, <c>vendo una fruta</c>) counts
    /// one when the line names no number, since the core reads <c>un</c> as an article and fills no <see cref="QuantitySlot"/>. A purchase and a gift give one with no
    /// number anyway; a sale (<see cref="NpcEffectKind.Buy"/>) takes one instead of every one the bag holds. The verdict itself is unchanged.
    /// </summary>
    /// <param name="slots">The verdict's slots.</param>
    /// <param name="line">What the learner said.</param>
    /// <param name="words">The game's words (the indefinite articles that count one, <c>game/words.json</c>, quantityArticles).</param>
    public static IReadOnlyDictionary<string, string> CountedSlots(IReadOnlyDictionary<string, string> slots, string line, GameWords words)
    {
        ArgumentNullException.ThrowIfNull(slots);
        ArgumentNullException.ThrowIfNull(line);
        ArgumentNullException.ThrowIfNull(words);
        if (slots.ContainsKey(QuantitySlot) || !PhraseSheet.Plain(line).Split(' ').Any(w => words.Matching.QuantityArticles.Contains(w, StringComparer.Ordinal)))
        {
            return slots;
        }

        var counted = slots.ToDictionary(static s => s.Key, static s => s.Value, StringComparer.Ordinal);
        counted[QuantitySlot] = "1";
        return counted;
    }

    /// <summary>
    /// How many items a purchase from the learner takes (<see cref="NpcEffectKind.Buy"/>): the number the learner said (<c>vendo dos frutas</c>, <c>vendo tres bloques de
    /// madera</c>, <c>vendo un bloque de madera</c> through <see cref="CountedSlots"/>; none for <c>cero</c>) or, with no number, every one the bag holds (<c>vendo
    /// madera</c>: the wood the learner carries); never more than the bag holds.
    /// </summary>
    /// <param name="slots">The verdict's slots.</param>
    /// <param name="held">How many of the item the bag holds.</param>
    public int SaleCountFor(IReadOnlyDictionary<string, string> slots, int held)
    {
        ArgumentNullException.ThrowIfNull(slots);
        var asked = slots.ContainsKey(QuantitySlot) ? Quantity(slots) : held;
        return Math.Max(0, Math.Min(asked, held));
    }

    /// <summary>
    /// How many items the effect moves for a verdict: for a sale, the number the learner said (1 when the line had none, 0 for <c>cero</c>); for a count read from the
    /// slot, that number at most <see cref="MaxQuantity"/>; otherwise the fixed <see cref="Count"/>.
    /// </summary>
    /// <param name="slots">The verdict's slots.</param>
    public int CountFor(IReadOnlyDictionary<string, string> slots) =>
        Kind == NpcEffectKind.Sell ? Quantity(slots) : CountSlot is { } slot ? Math.Min(Quantity(slots, slot), MaxQuantity) : Count;

    /// <summary>
    /// Whether the learner's line names this effect's item (village-plan V15): its item slot is a catalogue noun of the item (<c>madera</c> the wood, <c>fruta</c> the fruit,
    /// <c>pan</c> the bread), or a word the catalogue lacks; a line with no item slot is read as asking for this effect's item too. A catalogue noun of another item, or of
    /// no item at all (V19, the review's R7: <c>quiero casa</c> at the bakery bought bread, <c>vendo piedra</c> to Domingo sold the wood), names another thing: the purchase
    /// or the sale changes nothing, and the NPC answers <c>&lt;npc&gt;.wont_sell</c> or <c>&lt;npc&gt;.wont_buy</c>.
    /// </summary>
    /// <param name="slots">The verdict's slots.</param>
    /// <param name="nouns">The noun catalogue.</param>
    public bool ItemSaidIn(IReadOnlyDictionary<string, string> slots, NounCatalog nouns)
    {
        ArgumentNullException.ThrowIfNull(slots);
        ArgumentNullException.ThrowIfNull(nouns);
        if (!slots.TryGetValue(ItemSlot, out var word) || nouns.ForLemma(word) is not { } noun)
        {
            return true;
        }

        return Asked is { } asked ? asked.Contains(noun.Lemma, StringComparer.Ordinal) : noun.Items.Contains(Item);
    }

    /// <summary>What a sale costs for a verdict: the price times the number asked for (<see cref="CountFor"/>, <see cref="PriceOf"/>); zero for any other effect.</summary>
    /// <param name="slots">The verdict's slots.</param>
    public int CostFor(IReadOnlyDictionary<string, string> slots) => Kind == NpcEffectKind.Sell ? PriceOf(CountFor(slots)) : 0;

    /// <summary>
    /// The price of <paramref name="count"/> items in coins: the price of one times the count, at most <see cref="int.MaxValue"/> (V19, the review's R9: a number of
    /// twelve digits said in a purchase overflows no sum; it costs more coins than any bag holds).
    /// </summary>
    /// <param name="count">How many items.</param>
    public int PriceOf(int count) => (int)Math.Min((long)Price * Math.Max(0, count), int.MaxValue);

    /// <summary>
    /// What the bag cannot do of a purchase (<see cref="NpcEffectKind.Sell"/>) or a sale (<see cref="NpcEffectKind.Buy"/>) for a verdict, as the miss its NPC answers
    /// (<see cref="NpcHostEvents.Of"/>), or <see langword="null"/> when the exchange can be made and for any other effect. The NPC's worker asks it of the turn's copy
    /// of the bag, and the session again of the bag itself before anything changes hands, so the NPC never says a success line for an exchange that is not made (V19,
    /// the review's R8). In order, a purchase: another item (<see cref="NpcHostEvents.WontSell"/>), none asked for (<see cref="NpcHostEvents.NoneAsked"/>, R10), too few
    /// coins (<see cref="NpcHostEvents.CantPay"/>), no room for the items once their coins are paid (<see cref="NpcHostEvents.NoRoom"/>, R8); a sale: another item
    /// (<see cref="NpcHostEvents.WontBuy"/>), none in the bag (<see cref="NpcHostEvents.CantSell"/>), none offered (<see cref="NpcHostEvents.NoneOffered"/>, R10), no room
    /// for the coins once the items are taken (<see cref="NpcHostEvents.NoRoom"/>).
    /// </summary>
    /// <param name="slots">The verdict's slots, counted (<see cref="CountedSlots"/>).</param>
    /// <param name="bag">The bag, or <see langword="null"/> for a turn that carries none (then it holds nothing).</param>
    /// <param name="nouns">The noun catalogue.</param>
    public string? ExchangeMiss(IReadOnlyDictionary<string, string> slots, Inventory? bag, NounCatalog nouns)
    {
        ArgumentNullException.ThrowIfNull(slots);
        ArgumentNullException.ThrowIfNull(nouns);
        bag ??= new Inventory(nouns.Items);
        if (Prices is not null)
        {
            // W04: a price list sells or buys what the line names when it is listed; any other item, and a line that names none, is the same refusal as another item at a fixed entry
            var listed = For(slots, nouns);
            return ReferenceEquals(listed, this) ? (Kind == NpcEffectKind.Sell ? NpcHostEvents.WontSell : NpcHostEvents.WontBuy) : listed.ExchangeMiss(slots, bag, nouns);
        }

        if (Kind == NpcEffectKind.GiveItem && Asked is not null)
        {
            // W04b: a word the catalogue does not know (an espada) is an item the NPC has not got, as a catalogue noun it does not give is; only a line that names no item at all is given the gift
            var unknown = slots.TryGetValue(ItemSlot, out var said) && !string.IsNullOrEmpty(said) && nouns.ForLemma(said) is null;
            if (!unknown && ItemSaidIn(slots, nouns))
            {
                return null;
            }

            // V21b: the noun the NPC has something else for (the stall's bread) is answered by that gift, never by a refusal
            return Instead is not null && slots.TryGetValue(ItemSlot, out var asked) && nouns.ForLemma(asked) is { } noun && Instead.TryGetValue(noun.Lemma, out var other) ? other : NpcHostEvents.WontSell; // V21: the stall and the mayor give what they have, whatever else is asked for
        }

        if (Kind == NpcEffectKind.Sell)
        {
            var count = CountFor(slots);
            var cost = CostFor(slots);
            return !ItemSaidIn(slots, nouns) ? NpcHostEvents.WontSell
                : count <= 0 ? NpcHostEvents.NoneAsked
                : bag.Count(ItemId.Coin) < cost ? NpcHostEvents.CantPay
                : !bag.CanExchange(ItemId.Coin, cost, Item, count) ? NpcHostEvents.NoRoom
                : null;
        }

        if (Kind == NpcEffectKind.Buy)
        {
            var held = bag.Count(Item);
            var count = SaleCountFor(slots, held);
            return !ItemSaidIn(slots, nouns) ? NpcHostEvents.WontBuy
                : held == 0 ? NpcHostEvents.CantSell
                : count <= 0 ? NpcHostEvents.NoneOffered
                : !bag.CanExchange(Item, count, ItemId.Coin, PriceOf(count)) ? NpcHostEvents.NoRoom
                : null;
        }

        return null;
    }

    /// <summary>
    /// What the world cannot do of the sale of the plot (<see cref="NpcEffectKind.SellPlot"/>, Y11), as the miss its NPC answers, or <see langword="null"/> when it can be made and for any other effect.
    /// The worker asks it of the turn's copy of the bag and the land, and the session asks again of the bag and the land themselves before anything changes hands
    /// (<see cref="Session.VoxelSession.SellPlot"/>). In order: the land is owned already (<see cref="NpcHostEvents.AlreadyOwned"/>); no plot is marked, or the marked one no longer
    /// passes the land rules (<see cref="NpcHostEvents.NoPlot"/> when the bag holds a stake, <see cref="NpcHostEvents.NoStake"/> when it holds none); too few coins
    /// (<see cref="NpcHostEvents.CantPay"/>); no room for the item once the coins are paid and the stake handed over (<see cref="NpcHostEvents.NoRoom"/>, Y15).
    /// </summary>
    /// <param name="bag">The bag, or <see langword="null"/> for a turn that carries none (then it holds nothing).</param>
    /// <param name="plot">The land's facts, or <see langword="null"/> for a world with no land (nothing is marked).</param>
    public string? PlotMiss(Inventory? bag, PlotFacts? plot)
    {
        if (Kind != NpcEffectKind.SellPlot)
        {
            return null;
        }

        plot ??= new PlotFacts(false, false, 0);
        return plot.Owned ? NpcHostEvents.AlreadyOwned
            : !plot.Marked ? ((bag?.Count(ItemId.Stake) ?? 0) > 0 ? NpcHostEvents.NoPlot : NpcHostEvents.NoStake)
            : (bag?.Count(ItemId.Coin) ?? 0) < plot.Price ? NpcHostEvents.CantPay
            : bag is not null && !RoomForKit(bag, plot.Price) ? NpcHostEvents.NoRoom
            : null;
    }

    // Y15: the mayor keeps the stake, so the stake's slots are free for the kit as well as the coins' (a full bag that holds the stake still takes the kit).
    private bool RoomForKit(Inventory bag, int price)
    {
        var after = bag.Copy();
        _ = after.Remove(ItemId.Coin, price);
        var stakes = after.Count(ItemId.Stake);
        if (stakes > 0)
        {
            _ = after.Remove(ItemId.Stake, stakes);
        }

        return after.CanAdd(Item, Count);
    }

    /// <summary>
    /// What the world cannot do of a gift for a verdict (N06): <see cref="ExchangeMiss"/>'s answer when it has one, else <see cref="NpcHostEvents.GiftUsed"/> when today's gift
    /// of this item by <paramref name="npc"/> is given already, and <see langword="null"/> when the gift can be made. The stall's bread asked for in place of the bottle
    /// (<see cref="Instead"/>) is the bread's gift too. Only gifts (<see cref="NpcEffectKind.GiveItem"/>) are judged here; any other effect answers as <see cref="ExchangeMiss"/>.
    /// </summary>
    /// <param name="npc">The agent id of the NPC that gives.</param>
    /// <param name="slots">The verdict's slots, counted (<see cref="CountedSlots"/>).</param>
    /// <param name="bag">The bag, or <see langword="null"/> for none.</param>
    /// <param name="nouns">The noun catalogue.</param>
    /// <param name="closedGifts">The keys (<see cref="Needs.GiftRule.Key"/>) of the gifts that are not to be given now, or <see langword="null"/> for none.</param>
    public string? GiftMiss(string npc, IReadOnlyDictionary<string, string> slots, Inventory? bag, NounCatalog nouns, IReadOnlySet<string>? closedGifts)
    {
        ArgumentNullException.ThrowIfNull(slots);
        ArgumentNullException.ThrowIfNull(nouns);
        var miss = ExchangeMiss(slots, bag, nouns);
        if (Kind != NpcEffectKind.GiveItem || closedGifts is not { Count: > 0 })
        {
            return miss;
        }

        if (miss is null)
        {
            return closedGifts.Contains(Needs.GiftRule.KeyOf(npc, nouns.Items.Get(Item).Name)) ? NpcHostEvents.GiftUsed : null;
        }

        var instead = Instead is not null && Instead.Values.Contains(miss) && slots.TryGetValue(ItemSlot, out var word) && word is not null ? nouns.ForLemma(word) : null;
        return instead is not null && instead.Items.Any(item => closedGifts.Contains(Needs.GiftRule.KeyOf(npc, nouns.Items.Get(item).Name))) ? NpcHostEvents.GiftUsed : miss;
    }

    /// <summary>
    /// The number a slot of the verdict holds (the core gives a number word as its digits, <c>dos</c> as <c>2</c>): 1 when the slot is missing or holds no number; 0 for
    /// <c>cero</c> (V19, the review's R10: it was read as one, so <c>quiero cero panes</c> bought a loaf); <see cref="int.MaxValue"/> for a number too large for an
    /// <see cref="int"/> (R9: no number said overflows a count). No cap: the callers bound it (<see cref="CountFor"/>, <see cref="SaleCountFor"/>).
    /// </summary>
    /// <param name="slots">The verdict's slots.</param>
    /// <param name="slot">The slot (<see cref="QuantitySlot"/>).</param>
    public static int Quantity(IReadOnlyDictionary<string, string> slots, string slot = QuantitySlot)
    {
        ArgumentNullException.ThrowIfNull(slots);
        if (!slots.TryGetValue(slot, out var value) || value.Length == 0 || !value.All(char.IsAsciiDigit))
        {
            return 1;
        }

        return int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var number) ? number : int.MaxValue; // digits only: just too large fails
    }
}

/// <summary>
/// The names of the NPCs' host events the game's code reacts to (S6). The core knows the events as opaque strings in the agents' files (<c>agents/*.json</c>);
/// what an event does in the world (a bottle, a bread, the beacon on the river) is data since C08, <c>game/host-events.json</c> (<see cref="HostEventTable"/>).
/// The names here are the ones the code itself waits for (the guide's offer, the shopkeeper's later visits); an NPC's ordinary opening event is its NPC file's
/// (<see cref="NpcEntry.Opening"/>, village-plan V01).
/// </summary>
public static class NpcHostEvents
{
    /// <summary>The shopkeeper opens with "¿Qué necesitas?" (host turn).</summary>
    public const string ShopkeeperAsk = "shopkeeper.ask";

    /// <summary>The shopkeeper hands over the bottle without a request (the fail-forward host turn).</summary>
    public const string ShopkeeperGive = "shopkeeper.give";

    /// <summary>The shopkeeper repeats the bread offer when the player comes back to a pending offer (host turn).</summary>
    public const string ShopkeeperOffer = "shopkeeper.offer";

    /// <summary>The shopkeeper hands over the empty bottle (raised by a request, or by <see cref="ShopkeeperGive"/>).</summary>
    public const string GiveWater = "stall.give_water";

    /// <summary>The shopkeeper hands over the bread.</summary>
    public const string GiveBread = "stall.give_bread";

    /// <summary>The mayor points at the river.</summary>
    public const string MayorPoint = "mayor.point";

    /// <summary>The mayor gives bread.</summary>
    public const string MayorGive = "mayor.give";

    /// <summary>The guide makes the transfer offer "¿Quieres agua?" (host turn).</summary>
    public const string GuideOffer = "guide.offer";

    /// <summary>The guide's offer was made (raised by the offer's line).</summary>
    public const string GuideOffered = "guide.offered";

    /// <summary>The player accepted the guide's offer: she gives water.</summary>
    public const string GuideGiveWater = "guide.give_water";

    /// <summary>
    /// What an NPC answers when its gift is given already today (N06, <c>gifts</c> in <c>game/needs.json</c>): the host event <c>&lt;npc&gt;.gift_used</c>, raised to its agent as a
    /// host turn (<see cref="Of"/>) in place of the gift, which is then not made. A lesson step that requires the gift is never answered so.
    /// </summary>
    public const string GiftUsed = "gift_used";

    /// <summary>
    /// What an NPC is asked to answer when its directions name a place the scene does not have (village-plan V02, <see cref="NpcEffectKind.PointAtSlot"/>): the host
    /// event <c>&lt;npc&gt;.unknown_place</c>, raised to its agent as a host turn (<see cref="Of"/>).
    /// </summary>
    public const string UnknownPlace = "unknown_place";

    /// <summary>What an NPC is asked to answer when the learner's coins do not cover a purchase (village-plan V03, <see cref="NpcEffectKind.Sell"/>): <c>&lt;npc&gt;.cant_pay</c>.</summary>
    public const string CantPay = "cant_pay";

    /// <summary>
    /// The suffix of an NPC's answer to a purchase the coins do not cover while a lesson keeps back the order that would bring them (V21, QA-progression-4:
    /// "Primero, la lección"): <c>&lt;npc&gt;.cant_pay_wait</c>. An agent without a state that takes it says <see cref="CantPay"/> instead.
    /// </summary>
    public const string CantPayWait = "cant_pay_wait";

    /// <summary>What an NPC that sells is asked to answer when the learner asks it for another item than the one it sells (village-plan V15): <c>&lt;npc&gt;.wont_sell</c>.</summary>
    public const string WontSell = "wont_sell";

    /// <summary>What an NPC that buys is asked to answer when the learner offers its item and the bag holds none (village-plan V15, <see cref="NpcEffectKind.Buy"/>): <c>&lt;npc&gt;.cant_sell</c>.</summary>
    public const string CantSell = "cant_sell";

    /// <summary>What an NPC that buys is asked to answer when the learner offers another item than the one it buys (village-plan V15): <c>&lt;npc&gt;.wont_buy</c>.</summary>
    public const string WontBuy = "wont_buy";

    /// <summary>
    /// What an NPC that sells or buys is asked to answer when the bag has no room for what the exchange brings (V19, the review's R8): the items of a purchase once their
    /// coins are paid, or the coins of a sale once its items are taken: <c>&lt;npc&gt;.no_room</c>.
    /// </summary>
    public const string NoRoom = "no_room";

    /// <summary>What an NPC that sells is asked to answer when the learner asks for none of its item (V19, the review's R10: <c>quiero cero panes</c>): <c>&lt;npc&gt;.none_asked</c>.</summary>
    public const string NoneAsked = "none_asked";

    /// <summary>What an NPC that buys is asked to answer when the learner offers none of its item (V19, the review's R10: <c>vendo cero bloques de madera</c>): <c>&lt;npc&gt;.none_offered</c>.</summary>
    public const string NoneOffered = "none_offered";

    /// <summary>What the NPC that sells the plot is asked to answer when the land is the player's already (Y11, <see cref="NpcEffectKind.SellPlot"/>): <c>&lt;npc&gt;.already_owned</c>.</summary>
    public const string AlreadyOwned = "already_owned";

    /// <summary>What the NPC that sells the plot is asked to answer when no plot is marked, or the marked one no longer passes the land rules, and the bag holds a stake (Y11): <c>&lt;npc&gt;.no_plot</c>.</summary>
    public const string NoPlot = "no_plot";

    /// <summary>What the NPC that sells the plot is asked to answer when no plot is marked and the bag holds no stake (Y11): <c>&lt;npc&gt;.no_stake</c>; its answer gives the stake.</summary>
    public const string NoStake = "no_stake";

    /// <summary>The host event of the offer of the stake when the talk opens (Y11): <c>&lt;npc&gt;.offer_stake</c>. The agent asks (a yes-or-no question) and waits in <see cref="StakeOfferState"/>.</summary>
    public const string OfferStake = "offer_stake";

    /// <summary>The host event of the offer of the plot when the talk opens and a plot is marked (Y11): <c>&lt;npc&gt;.offer_plot</c>. The agent says the price and waits in <see cref="PlotOfferState"/>.</summary>
    public const string OfferPlot = "offer_plot";

    /// <summary>The state of the seller's agent file in which it waits for a yes or a no to its offer of the stake (Y11).</summary>
    public const string StakeOfferState = "offering_stake";

    /// <summary>The state of the seller's agent file in which it waits for a yes or a no to its offer of the plot (Y11).</summary>
    public const string PlotOfferState = "offering_plot";

    /// <summary>
    /// What an NPC is asked to say when the player opens a talk with it for the first time (Z06c, <see cref="Session.GuideSession.HasMet"/> false): <c>&lt;npc&gt;.meet</c>, tried before the
    /// NPC's other openings and raised once an NPC. An agent whose state has no transition for it opens as usual.
    /// </summary>
    public const string Meet = "meet";

    /// <summary>
    /// What an NPC is asked to say when the learner brings the goods of its order (village-plan V03, an objective with <c>deliverTo</c>): <c>&lt;npc&gt;.delivered</c>,
    /// raised as the opening of the talk; its thanks are the NPC's own line and its reward is that line's host event (a <c>give_item</c>).
    /// </summary>
    public const string Delivered = "delivered";

    /// <summary>
    /// What an NPC is asked to say when the learner walks up with the goods of an order handed over in Spanish (issue #42, an objective with <c>handOver</c>):
    /// <c>&lt;npc&gt;.order_ready</c>, raised as the opening of the talk; its agent asks for them and waits in <see cref="ReceivingState"/>.
    /// </summary>
    public const string OrderReady = "order_ready";

    /// <summary>The host turn that takes an NPC out of <see cref="ReceivingState"/> when the talk opens and the goods are gone (issue #42): <c>&lt;npc&gt;.order_gone</c>.</summary>
    public const string OrderGone = "order_gone";

    /// <summary>
    /// The host event an NPC's agent raises in <see cref="ReceivingState"/> on a <c>hand_over</c> line (issue #42): <c>&lt;npc&gt;.hand_over</c>. The session checks the line
    /// names the goods and then raises <see cref="Delivered"/>; the event itself changes nothing in the world.
    /// </summary>
    public const string HandOver = "hand_over";

    /// <summary>The state of an NPC's agent file in which it waits for the learner to hand over the goods of its order (issue #42).</summary>
    public const string ReceivingState = "receiving";

    /// <summary>
    /// The host event of an NPC's offer of its order when the talk opens (issue #54): <c>&lt;npc&gt;.offer_order</c>. Its agent asks for the goods (a yes-or-no question) and waits in
    /// <see cref="OrderOfferState"/>; the order is shown, counted and delivered only once given.
    /// </summary>
    public const string OfferOrder = "offer_order";

    /// <summary>The host event an NPC's agent raises in <see cref="OrderOfferState"/> on a «sí» (issue #54): <c>&lt;npc&gt;.accept_order</c>. The session gives the order offered.</summary>
    public const string AcceptOrder = "accept_order";

    /// <summary>The host event an NPC's agent raises in <see cref="OrderOfferState"/> on a «no» (issue #54): <c>&lt;npc&gt;.decline_order</c>. The NPC does not offer it again that day.</summary>
    public const string DeclineOrder = "decline_order";

    /// <summary>The host turn that takes an NPC out of <see cref="OrderOfferState"/> when the talk opens and the offer was left unanswered (issue #54): <c>&lt;npc&gt;.offer_gone</c>.</summary>
    public const string OfferGone = "offer_gone";

    /// <summary>The state of an NPC's agent file in which it waits for a yes or a no to its offer of an order (issue #54).</summary>
    public const string OrderOfferState = "offering_order";

    /// <summary>What an NPC is asked to answer when the learner asks it for the ingredients and the run lacks none (W08, <see cref="NpcEffectKind.GiveMissing"/>): <c>&lt;npc&gt;.nothing_missing</c>.</summary>
    public const string NothingMissing = "nothing_missing";

    /// <summary>The host turn that puts a teacher in its <c>teaching</c> state when a procedure with it as teacher starts at a station (W08, design 10.14): <c>&lt;npc&gt;.teach_start</c>.</summary>
    public const string TeachStart = "teach_start";

    /// <summary>The host turn that takes a teacher out of its <c>teaching</c> state when the procedure ends or the learner leaves the station (W08): <c>&lt;npc&gt;.teach_end</c>.</summary>
    public const string TeachEnd = "teach_end";

    /// <summary>The host event of a teacher's offer to bake when the talk opens (W08, design 10.14): <c>&lt;npc&gt;.offer_bake</c>.</summary>
    public const string OfferBake = "offer_bake";

    /// <summary>The host event of a teacher's offer to bake as the answer to «¿cómo hago pan?» (W08): <c>&lt;npc&gt;.offer_craft</c>; its action teaches the recipe.</summary>
    public const string OfferCraft = "offer_craft";

    /// <summary>The state of an NPC's agent file in which it waits for a yes or a no to its offer to bake (W08).</summary>
    public const string OfferingState = "offering_bake";

    /// <summary>The state of an NPC's agent file in which it listens at the teaching prompt (W08).</summary>
    public const string TeachingState = "teaching";

    /// <summary>The host event <paramref name="what"/> of an NPC: <c>mayor.unknown_place</c>.</summary>
    /// <param name="npc">The NPC's agent id.</param>
    /// <param name="what">What it answers: <see cref="UnknownPlace"/>, <see cref="CantPay"/>, <see cref="WontSell"/>, <see cref="CantSell"/>, <see cref="WontBuy"/>,
    /// <see cref="NoRoom"/>, <see cref="NoneAsked"/>, <see cref="NoneOffered"/> or <see cref="Delivered"/>.</param>
    public static string Of(string npc, string what) => npc + "." + what;
}

/// <summary>
/// The phrase sheet's ids (<c>content/PHRASES.md</c>) as the game resolves them: a phrase is found from the intent the core resolved, the prompt
/// it was said at and the slots. The phrases in play and the row the prompt teaches come first (<c>PhraseSheet.PhraseFor</c>, village-plan V12b); this is the
/// fixed mapping after them (<see cref="For"/>). A test reads the sheet and checks that every id here is a row of it.
/// </summary>
public static class PhraseIds
{
    /// <summary>"Quiero agua, por favor." and its family of requests.</summary>
    public const string RequestWater = "pedir-agua";

    /// <summary>"Sí, por favor."</summary>
    public const string YesPlease = "si-por-favor";

    /// <summary>"No, gracias."</summary>
    public const string NoThanks = "no-gracias";

    /// <summary>"¿Dónde está el río?"</summary>
    public const string WhereIsTheRiver = "donde-esta-el-rio";

    /// <summary>"Hola."</summary>
    public const string Hello = "hola";

    /// <summary>"Gracias."</summary>
    public const string Thanks = "gracias";

    /// <summary>"Adiós."</summary>
    public const string Goodbye = "adios";

    /// <summary>"¿Qué tal?" (PR #48: small talk, said to anyone at any point of a conversation since #35).</summary>
    public const string HowAreYou = "que-tal";

    /// <summary>"Muy bien." (PR #48: the answer to ¿qué tal?).</summary>
    public const string VeryWell = "muy-bien";

    /// <summary>"No sé."</summary>
    public const string DontKnow = "no-se";

    /// <summary>"Ayuda."</summary>
    public const string Help = "ayuda";

    /// <summary>"Sí." (S17: the lesson's yes; a lesson step has it in play, and the plain "sí" is otherwise <see cref="YesPlease"/>).</summary>
    public const string Yes = "si";

    /// <summary>"No." (S17: the lesson's no; otherwise <see cref="NoThanks"/>).</summary>
    public const string No = "no";

    /// <summary>"¿Qué es esto?" (S17).</summary>
    public const string WhatIsThis = "que-es-esto";

    /// <summary>"Otra vez, por favor." (S17).</summary>
    public const string AgainPlease = "otra-vez";

    /// <summary>"Más despacio, por favor." (S17).</summary>
    public const string SlowerPlease = "mas-despacio";

    /// <summary>Every phrase id the game can log, in ordinal order.</summary>
    public static IReadOnlyList<string> All { get; } =
        new[] { RequestWater, YesPlease, NoThanks, WhereIsTheRiver, Hello, Thanks, Goodbye, HowAreYou, VeryWell, DontKnow, Help, Yes, No, WhatIsThis, AgainPlease, SlowerPlease }.Order(StringComparer.Ordinal).ToList();

    /// <summary>
    /// The sheet's id of the phrase a communicated turn used, or <see langword="null"/> when the turn is not one of the sheet's phrases (a
    /// question about a tree, a recipe). A request is the phrase of <see cref="RequestWater"/> whatever the item: the chunk "quiero X, por favor"
    /// is the phrase, the item is the detail. A question about a place is <see cref="WhereIsTheRiver"/> only when the place is the river.
    /// </summary>
    /// <param name="intent">The intent the core resolved.</param>
    /// <param name="slots">The slots the core filled.</param>
    /// <param name="river">The river's noun (<c>río</c>, <c>game/words.json</c>).</param>
    public static string? For(string intent, IReadOnlyDictionary<string, string> slots, string river)
    {
        ArgumentNullException.ThrowIfNull(intent);
        ArgumentNullException.ThrowIfNull(slots);
        ArgumentNullException.ThrowIfNull(river);
        return intent switch
        {
            "request_item" => RequestWater,
            "confirm" => YesPlease,
            "deny" => NoThanks,
            "ask_directions" => slots.TryGetValue("place", out var place) && string.Equals(place, river, StringComparison.Ordinal) ? WhereIsTheRiver : null,
            "greet" => Hello,
            "thank" => Thanks,
            "farewell" => Goodbye,
            "ask_wellbeing" => HowAreYou,
            "state_wellbeing" => VeryWell,
            "dont_know" => DontKnow,
            "ask_help" => Help,
            _ => null,
        };
    }
}
