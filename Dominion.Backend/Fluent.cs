using System.Xml.Serialization;
using Dominion.Backend;

namespace Fluent;

public static class Fluent
{
  public static EffectSequence React(EffectSequence.ReactDelegate react) => new EffectSequence(react);
  public static EffectSequence Do(EffectSequence.DoDelegate @do) => new EffectSequence(@do);
  public static EffectSequence SelectCards(EffectSequence.DoSelectDelegate choiceFunc) => new EffectSequence(choiceFunc);
  public static EffectSequence SelectCards(PlayerSelectChoice choice) => new EffectSequence(choice);
  public static EffectSequence Then(this EffectSequence @this, EffectSequence.DoDelegate @do) => @this.Then(@do);
  public static EffectSequence Then(this EffectSequence @this, EffectSequence.ThenDelegate then) => @this.Then(then);
  public static EffectSequence ThenAfterSelect(this EffectSequence @this, EffectSequence.ThenAfterSelectDelegate then) => @this.Then(then);
  public static EffectSequence ThenSelect(this EffectSequence @this, EffectSequence.ThenSelectDelegate thenSelect) => @this.Then(thenSelect);
  public static EffectSequence ThenSelect(this EffectSequence @this, EffectSequence.DoSelectDelegate choiceFunc) => @this.Then(choiceFunc);

  public static EffectSequence ThenCategorize(this EffectSequence @this, EffectSequence.DoCategorizeDelegate categorizeFunc) => @this.Then(categorizeFunc);
  public static EffectSequence ThenCategorize(this EffectSequence @this, EffectSequence.ThenCategorizeDelegate categorizeFunc) => @this.Then(categorizeFunc);

  public static EffectSequence ThenArrange(this EffectSequence @this, EffectSequence.DoArrangeDelegate arrangeFunc) => @this.Then(arrangeFunc);
  public static EffectSequence ThenArrange(this EffectSequence @this, EffectSequence.ThenArrangeDelegate arrangeFunc) => @this.Then(arrangeFunc);

  public static EffectSequence Loop(Func<GameState, EffectContext, bool> loopCondition, EffectSequence effect) => effect with { LoopCondition = loopCondition };
  public static EffectSequence ForEach(EffectTarget effectTarget, EffectSequence effect) => effect with { Target = effectTarget };
}

public record EffectContext
{
  public required string PlayerId { get; init; }
}

public record PendingEffectResumeState(int EffectIndex, bool LogAdded, bool ReactionsTriggered, bool PostReactionsTriggered);
public record EffectSequenceResumeState(string[] PlayerIds, int PlayerIndex, int SubeffectIndex, PlayerChoice? LastChoice, PlayerChoiceResult? LastResult);

public record PendingEffect
{
  public string Id { get; } = Guid.NewGuid().ToString();
  public required string OwnerId { get; init; }
  public required EffectSequence[] Effects { get; init; }
  public string? TriggeringEffectId { get; init; }
  public CardInstance? PlayedCard { get; init; }
  public CardZone? PlayedCardLocation { get; init; }
  public CardInstance? ReactingCard { get; init; }
  public CardZone? ReactingCardLocation { get; init; }
  public string? LogMessage { get; init; }
  protected PendingEffectResumeState ResumeState { get; init; } = new PendingEffectResumeState(0, false, false, false);

  public (GameState Game, PendingEffect? NewEffect, bool Restart) Resolve(GameState game, PlayerChoiceResult? result)
  {
    var resumeState = ResumeState;

    if (!resumeState.LogAdded)
    {
      resumeState = resumeState with { LogAdded = true };

      if (LogMessage is not null)
      {
        game = game with { Log = [.. game.Log, LogMessage] };
      }
    }

    if (!resumeState.ReactionsTriggered)
    {
      resumeState = resumeState with { ReactionsTriggered = true };

      // Check for reactions
      if (PlayedCard is not null)
      {
        game = game.AddCardPlayedReactions(PlayedCard, PlayedCardLocation!.Value, Id, OwnerId);
        return (game, this with { ResumeState = resumeState }, true);
      }
    }

    if (!resumeState.PostReactionsTriggered)
    {
      resumeState = resumeState with { PostReactionsTriggered = true };

      if (PlayedCard is not null)
      {
        game = game.AddCardPlayedPostReactionTriggers(PlayedCard, OwnerId);
        return (game, this with { ResumeState = resumeState }, true);
      }
    }

    for (int i = resumeState.EffectIndex; i < Effects.Length; i++)
    {
      resumeState = resumeState with { EffectIndex = i };
      (game, var newEffect, bool restart) = Effects[i].Resolve(game, OwnerId, Id, TriggeringEffectId, ReactingCard, ReactingCardLocation, result);
      if (newEffect is not null)
      {
        return (game, this with { ResumeState = resumeState, Effects = [.. Effects.Take(i), newEffect, .. Effects.Skip(i + 1)] }, restart);
      }
    }

    return (game, null, false);
  }
}

public record EffectSequence
{
  public delegate GameState DoDelegate(GameState gameState, EffectContext context);
  public delegate GameState ThenDelegate(GameState gameState, PlayerChoice choice, PlayerChoiceResult result, EffectContext context);
  public delegate GameState ThenAfterSelectDelegate(GameState gameState, PlayerSelectChoice choice, PlayerSelectChoiceResult result, EffectContext context);
  public delegate GameState ReactDelegate(GameState gameState, string triggeringEffectId, string triggeredCardInstanceId, CardZone triggeredCardLocation, EffectContext context);
  public delegate PlayerSelectChoice ThenSelectDelegate(GameState gameState, PlayerChoice choice, PlayerChoiceResult result, EffectContext context);
  public delegate PlayerSelectChoice DoSelectDelegate(GameState gameState, EffectContext context);
  public delegate PlayerCategorizeChoice DoCategorizeDelegate(GameState gameState, EffectContext context);
  public delegate PlayerCategorizeChoice ThenCategorizeDelegate(GameState gameState, PlayerChoice choice, PlayerChoiceResult result, EffectContext context);
  public delegate PlayerArrangeChoice DoArrangeDelegate(GameState gameState, EffectContext context);
  public delegate PlayerArrangeChoice ThenArrangeDelegate(GameState gameState, PlayerChoice choice, PlayerChoiceResult result, EffectContext context);

  public Func<GameState, EffectContext, bool>? LoopCondition { get; init; }
  public EffectTarget Target { get; init; } = EffectTarget.Me;
  public List<EffectLike> Effects { get; set; } = [];

  public union EffectLike(DoDelegate,
    ThenDelegate,
    ReactDelegate,
    DoSelectDelegate,
    ThenSelectDelegate,
    ThenAfterSelectDelegate,
    DoCategorizeDelegate,
    ThenCategorizeDelegate,
    DoArrangeDelegate,
    ThenArrangeDelegate,
    PlayerChoice);

  public EffectSequence(EffectLike effect)
  {
    Effects.Add(effect);
  }

  public EffectSequence Then(EffectLike effect)
  {
    Effects.Add(effect);
    return this;
  }

  protected EffectSequenceResumeState? ResumeState { get; init; }

  // TODO: Major refactor. This has gotten out of hand.
  public (GameState, EffectSequence?, bool Restart) Resolve(GameState game, string ownerId, string currentEffectId, string? triggeringEffectId, CardInstance? reactingCard, CardZone? reactingCardLocation, PlayerChoiceResult? result)
  {
    bool veryFirstTime = ResumeState is null;
    var resumeState = ResumeState ?? new EffectSequenceResumeState(game.GetTargets(ownerId, Target), 0, 0, null, null);

    if (result is not null)
    {
      resumeState = resumeState with { LastResult = result };
    }

    bool continuing = false;

    if (resumeState.LastChoice is PlayerChoice choice)
    {
      if (resumeState.LastResult?.IsDeclined ?? false)
      {
        EffectContext context = new EffectContext { PlayerId = resumeState.PlayerIds[resumeState.PlayerIndex] };
        game = choice.OnDecline(game, choice, resumeState.LastResult, context);
        bool continueWithCurrentPlayer = LoopCondition?.Invoke(game, context) ?? false;
        // If we're in a loop and should continue with the current player, then leave the playerIndex alone.
        // Set SubeffectIndex to -1 because it will be incremented by 1 later.
        resumeState = resumeState with { LastChoice = null, PlayerIndex = resumeState.PlayerIndex + (continueWithCurrentPlayer ? 0 : 1), SubeffectIndex = -1 };
      }
      else
      {
        // Always loop at least once when we're returning from a choice, even if the LoopCondition would prevent it.
        continuing = true;
      }
    }

    for (int playerIndex = resumeState.PlayerIndex; playerIndex < resumeState.PlayerIds.Length; playerIndex++)
    {
      EffectContext context = new EffectContext { PlayerId = resumeState.PlayerIds[playerIndex] };

      // If the active player is immune to this effect, continue to the next player.
      var activePlayer = game.GetPlayer(context.PlayerId);
      if (activePlayer.ImmuneToEffectIds.Contains(currentEffectId))
      {
        continue;
      }

      bool loopedOnce = false;

      while (((LoopCondition is null || continuing) && !loopedOnce) || (LoopCondition?.Invoke(game, context) ?? false))
      {
        game = game with { ActivePlayerId = resumeState.PlayerIds[playerIndex] };
        resumeState = resumeState with { PlayerIndex = playerIndex, SubeffectIndex = loopedOnce || veryFirstTime ? 0 : resumeState.SubeffectIndex + 1 };

        loopedOnce = true;

        for (int subeffectIndex = resumeState.SubeffectIndex; subeffectIndex < Effects.Count; subeffectIndex++)
        {
          resumeState = resumeState with { SubeffectIndex = subeffectIndex };
          EffectLike currentEffect = Effects[subeffectIndex];

          if (currentEffect is DoDelegate @do)
          {
            game = @do(game, context);
          }
          else if (currentEffect is ThenDelegate then)
          {
            game = then(game, resumeState.LastChoice!, resumeState.LastResult, context);
          }
          else if (currentEffect is ThenAfterSelectDelegate thenAfterSelect)
          {
            game = thenAfterSelect(game, (PlayerSelectChoice)resumeState.LastChoice!, resumeState.LastResult as PlayerSelectChoiceResult, context);
          }
          else if (currentEffect is ReactDelegate react)
          {
            game = react(game, triggeringEffectId, reactingCard.Id, reactingCardLocation.Value, context);
            return (game, null, false);
          }
          else if (currentEffect.Value is EvaluableDelegate evaluable)
          {
            var (newChoice, forcedResult) = EvalChoiceDelegate(game, resumeState, context, evaluable);
            resumeState = resumeState with { LastChoice = newChoice, LastResult = null };
            return forcedResult switch
            {
              null => (game.UpdatePlayerChoice(context, newChoice), this with { ResumeState = resumeState }, false),
              _ => (this with { ResumeState = resumeState }).Resolve(game, ownerId, currentEffectId, triggeringEffectId, reactingCard, reactingCardLocation, forcedResult)
            };
          }
          else if (currentEffect.Value is SingleChoice singleChoice)
          {
            resumeState = resumeState with { LastChoice = singleChoice, LastResult = null };
            if (IsTrivial(singleChoice, game, context))
            {
              return (this with { ResumeState = resumeState }).Resolve(game, ownerId, currentEffectId, triggeringEffectId, reactingCard, reactingCardLocation, TrivialResult(singleChoice, game, context));
            }
            else
            {
              return (game.UpdatePlayerChoice(context, singleChoice), this with { ResumeState = resumeState }, false);
            }
          }
          else if (currentEffect is PlayerReactChoice reactChoice)
          {
            if (resumeState.LastResult is PlayerReactChoiceResult reactResult)
            {
              game = game with { EffectStack = [.. game.EffectStack, new PendingEffect { ReactingCard = reactResult.ChosenReaction, ReactingCardLocation = reactChoice.EffectReferences.FirstOrDefault(effectRef => effectRef.CardInstance.InstanceId == reactResult.ChosenReaction.Id)?.CardInstance.Location, OwnerId = context.PlayerId, TriggeringEffectId = reactChoice.TriggeringEffectId, Effects = reactResult.ChosenReaction.Card.ReactionEffects }] };
              var newChoice = reactChoice with { Id = Guid.NewGuid().ToString(), EffectReferences = [.. reactChoice.EffectReferences.Where(e => e.CardInstance.InstanceId != reactResult.ChosenReaction.Id)] };
              return (game, this with
              {
                ResumeState = resumeState with { LastResult = null }, // Clear last result since we consumed it already and we'll be back.
                Effects = [.. Effects, newChoice]
              }, true);
            }
            else
            {
              // Remove reactions whose cards have moved.
              reactChoice = reactChoice with { EffectReferences = [.. reactChoice.EffectReferences.Where(eref => game.IsCardInZone(context.PlayerId, eref.CardInstance.InstanceId, eref.CardInstance.Location))] };
              if (reactChoice.EffectReferences.Any())
              {
                resumeState = resumeState with { LastChoice = reactChoice };
                return (game.UpdatePlayerChoice(context, reactChoice), this with { ResumeState = resumeState, Effects = [.. Effects, reactChoice with { Id = Guid.NewGuid().ToString() }] }, false);
              }
              else
              {
                return (game, null, false);
              }
            }
          }
          else
          {
            throw new NotImplementedException();
          }

          // If this effect isn't at the top of the stack anymore (because Reactions or similar) then leave this here and go back to the top.
          if (game.EffectStack.Last().Id != currentEffectId)
          {
            return (game, this with { ResumeState = resumeState }, true);
          }
        }
      }
    }
    return (game, null, false);
  }

  union EvaluableDelegate(DoSelectDelegate, DoArrangeDelegate, DoCategorizeDelegate, ThenSelectDelegate, ThenArrangeDelegate, ThenCategorizeDelegate);
  (PlayerChoice NewChoice, PlayerChoiceResult? ForcedResult) EvalChoiceDelegate(GameState game, EffectSequenceResumeState resumeState, EffectContext context, EvaluableDelegate func) => func switch
  {
    DoSelectDelegate @do => @do(game, context) is var c ? IsTrivial(c, game, context) ? (c, TrivialResult(c, game, context)) : (c, null) : throw new InvalidOperationException("Created PlayerChoice was null"),
    ThenSelectDelegate @do => @do(game, resumeState.LastChoice, resumeState.LastResult, context) is var c ? IsTrivial(c, game, context) ? (c, TrivialResult(c, game, context)) : (c, null) : throw new InvalidOperationException("Created PlayerChoice was null"),
    DoArrangeDelegate @do => @do(game, context) is var c ? IsTrivial(c, game, context) ? (c, TrivialResult(c, game, context)) : (c, null) : throw new InvalidOperationException("Created PlayerChoice was null"),
    ThenArrangeDelegate @do => @do(game, resumeState.LastChoice, resumeState.LastResult, context) is var c ? IsTrivial(c, game, context) ? (c, TrivialResult(c, game, context)) : (c, null) : throw new InvalidOperationException("Created PlayerChoice was null"),
    DoCategorizeDelegate @do => @do(game, context) is var c ? IsTrivial(c, game, context) ? (c, TrivialResult(c, game, context)) : (c, null) : throw new InvalidOperationException("Created PlayerChoice was null"),
    ThenCategorizeDelegate @do => @do(game, resumeState.LastChoice, resumeState.LastResult, context) is var c ? IsTrivial(c, game, context) ? (c, TrivialResult(c, game, context)) : (c, null) : throw new InvalidOperationException("Created PlayerChoice was null"),
  };

  bool IsTrivial(SingleChoice choice, GameState game, EffectContext context) => choice switch
  {
    PlayerSelectChoice sel => !game.DoAnyCardsMatch(sel.Filter, context.PlayerId),
    PlayerArrangeChoice arr => game.CardsInZone(arr.ZoneToArrange, context.PlayerId).Length <= 1,
    PlayerCategorizeChoice cat => game.CardsInZone(cat.ZoneToCategorize, context.PlayerId).Length == 0
  };

  PlayerChoiceResult TrivialResult(SingleChoice choice, GameState game, EffectContext context) => choice switch
  {
    PlayerSelectChoice sel => new PlayerSelectChoiceResult { SelectedCards = [] },
    PlayerArrangeChoice arr => new PlayerArrangeChoiceResult { ArrangedCards = game.CardsInZone(arr.ZoneToArrange, context.PlayerId) },
    PlayerCategorizeChoice cat => new PlayerCategorizeChoiceResult { CategorizedCards = [] }
  };
}