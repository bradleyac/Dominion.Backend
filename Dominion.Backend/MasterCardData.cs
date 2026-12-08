namespace Dominion.Backend;

using static Fluent.Fluent;
using static CardZone;
using static CardType;
using static Utils;
using Fluent;
using Microsoft.OpenApi.Any;
using Stateless.Graph;
using System.Diagnostics.Eventing.Reader;

public static class MasterCardData
{
  public static class CardIDs
  {
    public const int Copper = 5;
    public const int Silver = 6;
    public const int Gold = 7;
    public const int Estate = 8;
    public const int Duchy = 9;
    public const int Province = 10;
    public const int Curse = 11;
    public const int Cellar = 12;
    public const int Witch = 15;
    public const int Bandit = 17;
    public const int Remodel = 20;
    public const int Vassal = 22;
    public const int Bureaucrat = 23;
    public const int Harbinger = 25;
    public const int Militia = 26;
    public const int Sentry = 29;
    public const int ThroneRoom = 30;
    public const int Library = 32;
    public const int Moat = 33;
    public const int Merchant = 34;
    public const int Beggar = 35;
    public const int Trail = 36;
    public const int Clerk = 37;
    public const int Steward = 40;
    public const int Courtier = 44;
  }

  public static readonly (int, int)[] StartingPiles = [
    (CardIDs.Copper, 60),
    (CardIDs.Silver, 40),
    (CardIDs.Gold, 30),
    (CardIDs.Estate, 8),
    (CardIDs.Duchy, 8),
    (CardIDs.Province, 8),
    (CardIDs.Curse, 10)
  ];

  public static readonly (int, int)[] StartingDeck = [
    (CardIDs.Copper, 7),
    (CardIDs.Estate, 3),
  ];

  public static readonly Dictionary<int, CardData> AllCards = new CardData[] {
    new() { Id = 1, Name = "Village", Cost = 3, Types = [Action], Effects = [Do(DoActivePlayer(p => p.GainActions(2).DrawCards(1)))]},
    new() { Id = 2, Name = "Laboratory", Cost = 5, Types = [Action], Effects = [Do(DoActivePlayer(p => p.GainActions(1).DrawCards(2)))]},
    new() { Id = 3, Name = "Festival", Cost = 5, Types = [Action ], Effects = [Do(DoActivePlayer(p => p.GainActions(2).GainBuys(1).GainCoins(2)))]},
    new() { Id = 4, Name = "Market", Cost = 5, Types = [Action], Effects = [Do(DoActivePlayer(p => p.GainActions(1).DrawCards(1).GainBuys(1).GainCoins(1)))]},
    new() { Id = 5, Name = "Copper", Cost = 0, CoinValue = 1, Types = [Treasure], Effects = [Do(DoActivePlayer(p => p.GainCoins(1)))]},
    new() { Id = 6, Name = "Silver", Cost = 3, CoinValue = 2, Types = [Treasure], Effects=[Do(DoActivePlayer(p => p.GainCoins(2)))]},
    new() { Id = 7, Name = "Gold", Cost = 6, CoinValue = 3, Types = [Treasure], Effects=[Do(DoActivePlayer(p => p.GainCoins(3)))]},
    new() { Id = 8, Name = "Estate", Cost = 2, PointValue = 1, Types = [Victory], Effects = [] },
    new() { Id = 9, Name = "Duchy", Cost = 5, PointValue = 3, Types = [Victory], Effects = [] },
    new() { Id = 10, Name = "Province", Cost = 8, PointValue = 6, Types = [Victory], Effects = []},
    new() { Id = 11, Name = "Curse", Cost = 0, PointValue = -1, Types = [Curse], Effects = []},
    new() { Id = 12, Name = "Cellar", Cost = 2, Types = [Action], Effects = [
      Do(DoActivePlayer(p => p.GainActions(1)))
      .Then(new PlayerSelectChoice { Filter = new CardFilter { From = Hand }, Prompt="Select cards to discard" })
      .MoveSelectedCardsTo(Discard)
      .ThenAfterSelect((state, choice, result, ctx) => state.UpdatePlayer(ctx.PlayerId, player => player.DrawCards(result.SelectedCards.Length)))]},
    new() { Id = 13, Name = "Artisan", Cost = 6, Types = [Action], Effects = [
      SelectCards(new PlayerSelectChoice { Filter = new CardFilter { From = Supply, MaxCost = 5, ExactCount = 1 }, Prompt = "Select a card to gain to your hand" })
      .GainSelectedCards(to: Hand)
      .Then(new PlayerSelectChoice { Filter = new CardFilter { From = Hand, ExactCount = 1 }, Prompt = "Select a card to put on top of your deck" })
      .MoveSelectedCardsTo(Deck)]},
    new() { Id = 14, Name = "Chapel", Cost = 2, Types = [Action], Effects = [
      SelectCards(new PlayerSelectChoice { Filter=new CardFilter { From = Hand, MaxCount = 4 }, Prompt = "Select cards to trash" })
      .MoveSelectedCardsTo(Trash)]},
    new() { Id = 15, Name = "Witch", Cost = 5, Types = [Action, Attack], Effects = [
      Do(DoActivePlayer(p => p.DrawCards(2))),
      ForEach(EffectTarget.Opps, Do((state, ctx) => state.GainCardFromSupply(CardIDs.Curse)))]},
    new() { Id = 16, Name = "Workshop", Cost = 3, Types = [Action], Effects = [
      SelectCards(new PlayerSelectChoice { Filter = new CardFilter { From = Supply, MaxCost = 4, ExactCount = 1 }, Prompt = "Select a card to gain" })
      .GainSelectedCards()]},
    new (){ Id = 17, Name = "Bandit", Cost = 5, Types = [Action, Attack], Effects = [
      Do((state, ctx) => state.GainCardFromSupply(CardIDs.Gold)),
        ForEach(EffectTarget.Opps,
          Do(RevealTopN(2))
          .Then(new PlayerSelectChoice { Filter = new CardFilter{ From = Reveal, NotId = CardIDs.Copper, Types = [Treasure], ExactCount = 1 }, Prompt = "Select a treasure to trash" })
          .MoveSelectedCardsTo(Trash)
          .MoveRevealedCardsTo(Discard))]},
    new () { Id = 18, Name = "Forge", Cost = 7, Types = [Action], Effects = [
      SelectCards(new PlayerSelectChoice { Filter = new CardFilter { From = Hand }, Prompt = "Select cards to trash" })
      .MoveSelectedCardsTo(Trash)
      .ThenSelect((state, filter, result, ctx) => new()
      {
        Filter = new CardFilter
        {
          From = Supply,
          ExactCount = 1,
          ExactCost = ((PlayerSelectChoiceResult)result).SelectedCards.Sum(card => card.Card.EffectiveCost(state)),
        },
        Prompt = "Select a card to gain",
      }).MoveSelectedCardsTo(Discard)] },
    new () { Id = 19, Name = "Mine", Cost = 5, Types = [Action], Effects = [
      SelectCards(new PlayerSelectChoice { Filter = new CardFilter { From = Hand, Types = [Treasure], ExactCount = 1 }, Prompt = "Select a treasure to upgrade", IsForced = false })
      .MoveSelectedCardsTo(Trash)
      .ThenSelect((state, filter, result, ctx) => new()
      {
        Filter = new CardFilter
        {
          From = Supply,
          ExactCount = ((PlayerSelectChoiceResult)result).SelectedCards.Any() ? 1 : 0,
          MinCost = 0,
          MaxCost = ((PlayerSelectChoiceResult)result).SelectedCards.SingleOrDefault()?.Card.EffectiveCost(state) + 3,
          Types = [Treasure]
        },
        Prompt = "Select a treasure to gain to your hand"
      }).MoveSelectedCardsTo(Hand)]},
    new () { Id = 20, Name = "Remodel", Cost = 4, Types = [Action], Effects = [
      SelectCards(new PlayerSelectChoice { Filter = new CardFilter { From = Hand, ExactCount = 1 }, Prompt = "Select a card to trash" })
      .MoveSelectedCardsTo(Trash)
      .ThenSelect((state, filter, result, ctx) => new()
      {
        Filter = new CardFilter
        {
          From = Supply,
          ExactCount = 1,
          MinCost = 0,
          MaxCost = ((PlayerSelectChoiceResult)result).SelectedCards.Single().Card.EffectiveCost(state) + 2,
        },
        Prompt = "Select a card to gain"
      }).MoveSelectedCardsTo(Discard)]},
    new () { Id = 21, Name = "Smithy", Cost = 4, Types = [Action], Effects = [Do(DoActivePlayer(p => p.DrawCards(3)))]},
    new () { Id = 22, Name = "Vassal", Cost = 3, Types = [Action], Effects = [
      Do(DoActivePlayer(p => p.GainCoins(2)))
      .Then((state, ctx) => {
        var topCard = state.GetPlayer(ctx.PlayerId).Deck.FirstOrDefault();
        if (topCard != null)
        {
          if (topCard.Card.Types.Contains(Action)) {
            return state.RevealCardsFromDeck(ctx.PlayerId, 1);
          }
          else {
            return state.DiscardCardsFromDeck(ctx.PlayerId, 1);
          }
        }
        return state;
      }).Then(new PlayerSelectChoice { Filter = new CardFilter { From = Reveal, Types = [Action], ExactCount = 1 }, Prompt = "Select an action to play", IsForced = false,
        OnDecline = (state, choice, result, ctx) => state.MoveAllFromZone(Reveal, Discard, ctx.PlayerId)
      }).ThenIfAnySelected((state, choice, result, ctx) => GameLogic.PlayCard(state, ctx.PlayerId, result.SelectedCards[0].Id, Reveal, ignoreCostsAndPhases: true, afterCurrentEffect: true).Item1)]},
    new () { Id = 23, Name = "Bureaucrat", Cost = 4, Types = [Action, Attack], Effects = [
      Do((state, ctx) => state.GainCardFromSupply(CardIDs.Silver, to: Deck)),
      ForEach(EffectTarget.Opps,
        SelectCards(new PlayerSelectChoice { Filter = new CardFilter { From = Hand, Types = [Victory], ExactCount = 1 }, Prompt = "Select a Victory card to put on top of your deck" })
        .ThenIfAnySelected((state, choice, result, ctx) => state.MoveBetweenZones(choice.Filter.From, Deck, ctx.PlayerId, result.SelectedCards)))]},
    new () { Id = 24, Name = "Council Room", Cost = 5, Types = [Action], Effects = [
      Do(DoActivePlayer(p => p.DrawCards(4).GainBuys(1))),
      ForEach(EffectTarget.Opps, Do(DoActivePlayer(p => p.DrawCards(1))))]},
    new () { Id = 25, Name = "Harbinger", Cost = 3, Types = [Action], Effects = [
      Do(DoActivePlayer(p => p.DrawCards(1).GainActions(1)))
      .Then((state, ctx) => state.MoveAllFromZone(Discard, PrivateReveal, ctx.PlayerId))
      .Then(new PlayerSelectChoice { Filter = new CardFilter { From = PrivateReveal, ExactCount = 1 }, Prompt = "Select a card to put on top of your deck", IsForced = false,
        OnDecline = (state, choice, result, ctx) => state.MoveAllFromZone(PrivateReveal, Discard, ctx.PlayerId) })
      .MoveSelectedCardsTo(Deck)
      .MoveRevealedCardsTo(Discard, true, skipReactions: true)]},
    new () { Id = 26, Name = "Militia", Cost = 4, Types = [Action, Attack], Effects = [
      Do(DoActivePlayer(p => p.GainCoins(2))),
      ForEach(EffectTarget.Opps, SelectCards((state, ctx) => new PlayerSelectChoice { Filter = new CardFilter { From = Hand, ExactCount = Math.Max(0, state.GetPlayer(ctx.PlayerId).Hand.Length - 3) }, Prompt = "Discard down to 3 cards in hand" })
        .MoveSelectedCardsTo(Discard))]},
    new () { Id = 27, Name = "Moneylender", Cost = 4, Types = [Action], Effects = [
      SelectCards(new PlayerSelectChoice { Filter = new CardFilter { From = Hand, CardId = CardIDs.Copper, ExactCount = 1 }, Prompt = "Select a Copper to trash", IsForced = false })
      .MoveSelectedCardsTo(Trash)
      .ThenIfAnySelected(ThenActivePlayer(p => p.GainCoins(3)))]},
    new () { Id = 28, Name = "Poacher", Cost = 4, Types = [Action], Effects = [
      Do(DoActivePlayer(p => p.DrawCards(1).GainActions(1).GainCoins(1))),
      SelectCards((state, ctx) =>
      {
        var player = state.GetPlayer(ctx.PlayerId);
        int discardCount = Math.Min(player.Hand.Length, state.KingdomCards.Count(pile => pile.Remaining == 0));
        return new PlayerSelectChoice { Filter = new CardFilter { From = Hand, ExactCount = discardCount }, Prompt = $"Discard {discardCount} card{(discardCount == 1 ? "" : "s")}" };
      }).MoveSelectedCardsTo(Discard)]},
    new () { Id = 29, Name = "Sentry", Cost = 5, Types = [Action], Effects = [
      Do(DoActivePlayer(p => p.DrawCards(1).GainActions(1))),
      Do(RevealTopN(2, privateReveal: true))
      .Then(new PlayerCategorizeChoice { ZoneToCategorize = PrivateReveal, Categories = ["Put Back", "Trash", "Discard"], DefaultCategory="Put Back", Prompt = "Choose cards to trash, discard, or put back" })
      .Then((state, choice, result, ctx) => {
        var actualResult = (PlayerCategorizeChoiceResult)result;
        var actualChoice = (PlayerCategorizeChoice)choice;

        return actualResult.CategorizedCards.Aggregate(state, (stateAccumulator, next) => next.Key == "Put Back" ? stateAccumulator : stateAccumulator.MoveBetweenZones(actualChoice.ZoneToCategorize, findTargetZone(next.Key), ctx.PlayerId, next.Value));

        CardZone findTargetZone(string category) => category switch {
          "Trash" => Trash,
          "Discard" => Discard,
          _ => throw new NotImplementedException()
        };
      })
      .Then( new PlayerArrangeChoice { ZoneToArrange = PrivateReveal, Prompt = "Choose the order in which to put back the cards" })
      .Then((state, choice, result, ctx) => state.MoveBetweenZones(((PlayerArrangeChoice)choice).ZoneToArrange, Deck, ctx.PlayerId, ((PlayerArrangeChoiceResult)result).ArrangedCards))]},
    new () { Id = 30, Name = "Throne Room", Cost = 4, Types = [Action], Effects = [
      SelectCards(new PlayerSelectChoice { Filter = new CardFilter { Types = [Action], From = Hand, ExactCount = 1 }, IsForced = false, Prompt = "Select an Action to play twice" })
      .ThenIfAnySelected((state, choice, result, ctx) => GameLogic.PlayCard(state, ctx.PlayerId, result.SelectedCards[0].Id, Hand, ignoreCostsAndPhases: true, count: 2, afterCurrentEffect: true).Item1)]},
    new () { Id = 31, Name = "Gardens", Cost = 4, ValueFunc = (state, playerId) => state.GetPlayer(playerId).Deck.Length / 10, Types = [Victory], Effects = []},
    new () { Id = 32, Name = "Library", Cost = 5, Types = [Action], Effects = [
      Loop((state, ctx) => state.GetPlayer(ctx.PlayerId) is var player && player.Hand.Length < 7 && (player.Deck.Length + player.Discard.Length > 0),
        Do(RevealTopN(1, true))
        .Then(new PlayerSelectChoice { Filter = new CardFilter{ From = PrivateReveal, Types = [Action], ExactCount = 1 }, Prompt = "Select an action to set aside", IsForced = false, OnDecline = (state, choice, result, ctx) => state.MoveAllFromZone(PrivateReveal, Hand, ctx.PlayerId) })
        .MoveSelectedCardsTo(Reveal)
        .MoveRevealedCardsTo(Hand, true)),
      Do((state, ctx) => state.MoveAllFromZone(Reveal, Discard, ctx.PlayerId))]},
    new () { Id = 33, Name = "Moat", Cost = 2, Types = [Action, Reaction], Effects = [Do(DoActivePlayer(p => p.DrawCards(2)))],
      CanReact = (ctx) => ctx.Trigger == ReactionTrigger.Play && ctx.TriggerCard!.Card.Types.Contains(Attack) && ctx.ReactingPlayerId != ctx.TriggerOwnerId,
      ReactionIsIdempotent = true,
      ReactionPrompt = "Reveal Moat",
      ReactionEffects = [new EffectSequence((EffectSequence.ReactDelegate)((state, triggeringEffectId, triggeredCardInstanceId, triggeredCardLocation, ctx) => state.UpdatePlayer(ctx.PlayerId, p => p with { ImmuneToEffectIds = [.. p.ImmuneToEffectIds, triggeringEffectId] })))]},
    new () { Id = 34, Name = "Merchant", Cost = 3, Types = [Action], Effects = [
      Do(DoActivePlayer(p => p.DrawCards(1).GainActions(1))),
      // TODO: THIS IS WRONG! Should be based on actual count of played silvers and not based on # of silvers in play,
      // you could play the same silver twice and this should only give one. This may not have any practical effect, however, since the trigger is consumed on use.
      // If you somehow played another merchant between two plays of the same silver, then this would be broken.
      Do(DoActivePlayer(p => p with { AmbientTriggers = [.. p.AmbientTriggers, new AmbientTrigger
        {
          CanTrigger = (state, ctx) => ctx.Trigger == ReactionTrigger.Play && ctx.TriggerCard.Card.Id == CardIDs.Silver && state.GetPlayer(ctx.ReactingPlayerId).Play.Count(c => c.Card.Id == CardIDs.Silver) == 1,
          Effects = [Do(DoActivePlayer(p => p.GainCoins(1)))]
        } ]}))] },
    new () { Id = 35, Name = "Beggar", Cost = 2, Types = [Action, Reaction], Effects = [Do((state, ctx) => state.GainCardsFromSupply([CardIDs.Copper, CardIDs.Copper, CardIDs.Copper], to: Hand))],
      CanReact = (ctx) => ctx.Trigger == ReactionTrigger.Play && ctx.TriggerCard!.Card.Types.Contains(Attack) && ctx.ReactingPlayerId != ctx.TriggerOwnerId,
      ReactionPrompt = "Discard Beggar",
      ReactionEffects = [new EffectSequence((EffectSequence.ReactDelegate)((state, triggeringEffectId, triggeredCardInstanceId, triggeredCardLocation, ctx) => state
        .GainCardFromSupply(CardIDs.Silver, to: Deck)
        .GainCardFromSupply(CardIDs.Silver)
        .MoveBetweenZones(Hand, Discard, ctx.PlayerId, [CardInstance.GetCardInstance(ctx.PlayerId, triggeredCardInstanceId, Hand, state)])))]},
    new () { Id = 36, Name = "Trail", Cost = 4, Types = [Action, Reaction], Effects = [Do(DoActivePlayer(p => p.DrawCards(1).GainActions(1)))],
      CanReact = (ctx) => ctx.Trigger is ReactionTrigger.Discard or ReactionTrigger.Trash or ReactionTrigger.Gain && ctx.TriggerOwnerId == ctx.ReactingPlayerId && ctx.ReactingCardId == ctx.TriggerCard.Id,
      ReactionPrompt = "Play Trail",
      ReactionEffects = [new EffectSequence((EffectSequence.ReactDelegate)((state, triggeringEffectId, triggeredCardInstanceId, triggeredCardLocation, ctx) =>
        GameLogic.PlayCard(state, ctx.PlayerId, triggeredCardInstanceId, triggeredCardLocation, ignoreCostsAndPhases: true, afterCurrentEffect: true).Item1))]},
    new () { Id = 37, Name = "Clerk", Cost = 4, Types = [Action, Reaction, Attack], Effects = [
      Do(DoActivePlayer(p => p.GainCoins(2))),
      ForEach(EffectTarget.Opps, SelectCards((state, ctx) => new PlayerSelectChoice { Filter = new CardFilter { From = Hand, ExactCount = state.GetPlayer(ctx.PlayerId).Hand.Length >= 5 ? 1 : 0 }, Prompt = "Select a card to put onto your deck" })
        .MoveSelectedCardsTo(Deck))],
      CanReact = (ctx) => ctx.Trigger == ReactionTrigger.StartOfTurn,
      ReactionPrompt = "Play Clerk",
      ReactionEffects = [new EffectSequence((EffectSequence.ReactDelegate)((state, triggeringEffectId, triggeredCardInstanceId, triggeredCardLocation, ctx) =>
        GameLogic.PlayCard(state, ctx.PlayerId, triggeredCardInstanceId, triggeredCardLocation, ignoreCostsAndPhases: true, afterCurrentEffect: true).Item1))]},
    new() { Id = 38, Name = "Harem", Cost = 6, PointValue = 2, CoinValue = 2, Types = [Victory, Treasure], Effects = [Do(DoActivePlayer(p => p.GainCoins(2)))]},
    new() { Id = 39, Name = "Baron", Cost = 4, Types = [Action], Effects = [
      Do(DoActivePlayer(p => p.GainBuys(1))),
      SelectCards(new PlayerSelectChoice { Filter = new CardFilter { CardId = 8, From = Hand, ExactCount = 1 }, IsForced = false, Prompt = "Select an Estate to discard", OnDecline = (state, choice, result, ctx) => state.GainCardFromSupply(8, ctx.PlayerId) })
        .ThenAfterSelect((state, choice, result, ctx) => result.SelectedCards.Length switch {
          0 => state.GainCardFromSupply(8, ctx.PlayerId),
          _ => state.MoveBetweenZones(choice.Filter.From, Discard, ctx.PlayerId, result.SelectedCards).UpdatePlayer(ctx.PlayerId, p => p.GainCoins(4))})]},
    new() { Id = 40, Name = "Steward", Cost = 3, Types = [Action], Effects = [
      new EffectSequence(new PlayerEffectChoice { Prompt = "Choose One", CardId = CardIDs.Steward, Options = [
        new(1, "+2 Cards"),
        new(2, "+2 Coins"),
        new(3, "Trash 2 cards from hand")
      ]})
      .Then((state, choice, result, ctx) =>
      {
        if (result is PlayerEffectChoiceResult ecr) {
          if (ecr.ChosenEffectIndices is [1]) {
            return state.UpdatePlayer(ctx.PlayerId, p => p.DrawCards(2));
          }
          else if (ecr.ChosenEffectIndices is [2]) {
            return state.UpdatePlayer(ctx.PlayerId, p => p.GainCoins(2));
          }
          else if (ecr.ChosenEffectIndices is [3]) {
            return state with { EffectStack = [..state.EffectStack, new PendingEffect{ OwnerId = ctx.PlayerId, Effects = [new EffectSequence(new PlayerSelectChoice { Prompt = "Trash 2 cards from hand", Filter = new CardFilter{ From = Hand, ExactCount = 2 } }).MoveSelectedCardsTo(Trash)]}]};
          }
        }
        return state;
      })]},
    // 41: Secret Passage (maybe not worth it?)
    new() { Id = 42, Name = "Minion", Cost = 5, Types = [Action, Attack], Effects = [
      Do(DoActivePlayer(p => p.GainActions(1))),
      new EffectSequence(new PlayerEffectChoice { Prompt = "Choose One", CardId = 42, Options = [
        new(1, "+2 Coins"),
        new(2, "Discard your hand...")
      ]})
      .Then((state, choice, result, ctx) =>
      {
        if (result is PlayerEffectChoiceResult ecr) {
          if (ecr.ChosenEffectIndices is [1]) {
            return state.UpdatePlayer(ctx.PlayerId, p => p.GainCoins(2));
          }
          else if (ecr.ChosenEffectIndices is [2]) {
            var player = state.GetPlayer(ctx.PlayerId);
            state = state
              .MoveAllFromZone(Hand, Discard, ctx.PlayerId)
              .UpdatePlayer(ctx.PlayerId, p => p.DrawCards(4));
            return state with { EffectStack = [..state.EffectStack, new PendingEffect{ OwnerId = ctx.PlayerId, Effects = [ForEach(EffectTarget.Opps, Do((state, ctx) =>
            {
              var player = state.GetPlayer(ctx.PlayerId);
              if (player.Hand.Length >= 5) {
                state = state
                  .MoveAllFromZone(Hand, Discard, ctx.PlayerId)
                  .UpdatePlayer(ctx.PlayerId, p => p.DrawCards(4));
              }
              return state;
            }
            ))]}]};
          }
        }
        return state;
      })]},
      new() { Id = 43, Name = "Swindler", Cost = 3, Types=[Action, Attack], Effects =
      [
        Do(DoActivePlayer(p => p.GainCoins(2))),
        ForEach(EffectTarget.Opps, Do((state, ctx) => {
          var player = state.GetPlayer(ctx.PlayerId);
          if (player.Deck.Any()) {
            int cost = player.Deck.First().Card.EffectiveCost(state);
            state = state.MoveBetweenZones(Deck, Trash, ctx.PlayerId, [player.Deck.First()]);
            state = state with { EffectStack = [..state.EffectStack,
              new PendingEffect{ OwnerId = ctx.OwnerId, Effects = [
                new EffectSequence(
                  new PlayerSelectChoice{ Filter = new() { ExactCount = 1, ExactCost = cost, From = Supply }, Prompt = $"Select a card costing {cost} for {player.Id} to gain"})
                .ThenAfterSelect((state, choice, result, ctx) => state.GainCardFromSupply(result.SelectedCards.Single().Card.Id, player.Id))]}]};
          }
          return state;
        }))
      ]},
      new() { Id = 44, Name = "Courtier", Cost = 5, Types=[Action], Effects =
      [
        new EffectSequence(new PlayerSelectChoice { Filter = new() { From = Hand, ExactCount = 1 }, Prompt = "Reveal a card from your hand" })
          .ThenAfterSelect((state, choice, result, ctx) =>
          {
            int selectionCount = Math.Min(4, result.SelectedCards.First().Card.Types.Length);
            string englishCount = selectionCount switch {
              1 => "one",
              2 => "two",
              3 => "three",
              4 => "four",
              _ => throw new InvalidOperationException("Impossible selection")
            };
            return state with { EffectStack = [.. state.EffectStack,
              new PendingEffect { OwnerId = ctx.PlayerId, Effects = [new EffectSequence(new PlayerEffectChoice { CardId = CardIDs.Courtier, MinCount = selectionCount, MaxCount = selectionCount, Prompt = $"Choose {englishCount}",
                Options =
                [
                  new CardEffectOption(1, "+1 Action"),
                  new CardEffectOption(2, "+1 Buy"),
                  new CardEffectOption(3, "+3 Coins"),
                  new CardEffectOption(4, "Gain a Gold")
                ]
              }).Then((state, choice, result, ctx) => {
                if (result is PlayerEffectChoiceResult ecr) {
                  if (ecr.ChosenEffectIndices.Contains(1)) {
                    state = state.UpdatePlayer(ctx.PlayerId, p => p.GainActions(1));
                  }
                  if (ecr.ChosenEffectIndices.Contains(2)) {
                    state = state.UpdatePlayer(ctx.PlayerId, p => p.GainBuys(1));
                  }
                  if (ecr.ChosenEffectIndices.Contains(3)) {
                    state = state.UpdatePlayer(ctx.PlayerId, p => p.GainCoins(3));
                  }
                  if (ecr.ChosenEffectIndices.Contains(4)) {
                    state = state.GainCardFromSupply(CardIDs.Gold, ctx.PlayerId);
                  }
                }
                return state;
              })]}
            ]};
          })
      ]},
      new() { Id = 45, Name = "Bridge", Cost = 4, Types = [Action], Effects = [
        Do((state, ctx) => state.UpdatePlayer(ctx.PlayerId, p => p.GainBuys(1).GainCoins(1)) with { CostReduction = state.CostReduction + 1})
      ]},
  }.ToDictionary(card => card.Id, card => card);
}