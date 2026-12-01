using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;
using MintySpire2.MintySpire2Code.util;

namespace MintySpire2.MintySpire2Code.relicreminders.cardreward;

public static class CardRewardRelicReminderService
{
    private static readonly Dictionary<Type, Func<RelicModel, bool>> Rules = new();

    static CardRewardRelicReminderService()
    {
        Register<BingBong>();
        Register<BookOfFiveRings>(WouldHeal);
        Register<LuckyFysh>();
    }

    public static void Register<T>(Func<T, bool>? showWhen = null) where T : RelicModel
    {
        Rules[typeof(T)] = relic => showWhen == null || showWhen((T)relic);
    }

    public static bool Unregister<T>() where T : RelicModel
    {
        return Rules.Remove(typeof(T));
    }

    public static IEnumerable<RelicModel> GetReminders(Player player)
    {
        return player.Relics.Where(relic => !Wiz.IsDisabled(relic) && Rules.TryGetValue(relic.GetType(), out var showWhen) && showWhen(relic));
    }

    private static bool WouldHeal(BookOfFiveRings book)
    {
        var creature = book.Owner.Creature;
        if (creature.IsDead || creature.CurrentHp >= creature.MaxHp || book.DynamicVars.Heal.BaseValue <= 0)
            return false;

        // Consider BingBong doubling
        var cardsAdded = 1 + book.Owner.Relics.OfType<BingBong>().Count(relic => !Wiz.IsDisabled(relic));
        return book.CardsAddedSinceLastTrigger + cardsAdded >= book.DynamicVars.Cards.IntValue;
    }
}