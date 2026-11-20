using System; using System.Collections.Generic;
namespace Assets.Resources.Scripts.Quest.Domain
{
    public sealed class QuestProgressLine { public string Label = ""; public double Current, Target; public bool IsBool, Done; }
    public sealed class QuestCardView { public string Id = "", DisplayId = "", Title = "", Summary = ""; public QuestCategory Category; public QuestLifecycle Lifecycle; public bool IsNew, IsTracked, CanAccept, CanClaim, CanTrack, Repeatable; public int ClaimCount; public IReadOnlyList<QuestProgressLine> Progress; public IReadOnlyList<QuestRewardV2> Rewards; public IReadOnlyList<QuestTurnIn> TurnIn; public QuestAction Action; public QuestPin Pin; public bool PinOnMap; }
    public sealed class QuestCategoryView { public QuestCategory Category; public bool Visible, RedDot; public int Completable, Queued; public IReadOnlyList<QuestCardView> Cards; public IReadOnlyList<QuestCardView> Claimed; }
    public interface IQuestBoard { event Action Changed; QuestCategoryView GetCategory(QuestCategory c); IReadOnlyList<QuestCardView> GetTracked(); QuestCardView GetMainHeadline(); QuestCommandResult TryAccept(string id); QuestCommandResult TryClaim(string id); QuestCommandResult SetTracked(string id, bool on); void MarkCategorySeen(QuestCategory c); void RefreshAll(); }
}
