using System;
using Yawa.Companions.Core;
using Yawa.Shared.Contracts;
using Yawa.Shared.Text;

namespace Yawa.Feedback.Core
{
    /// <summary>Kendiliğinden olan oyun haberlerini efekte ve üstünde yazacak gerçek değerlere çevirir.</summary>
    public static class NoticeFeedback
    {
        public static FeedbackCue Describe(SessionNotice notice, GameSnapshot snapshot, FeedbackScene scene)
        {
            scene.IconKey = snapshot.FindProduct(notice.ProductId)?.IconKey ?? string.Empty;
            scene.AmountText = notice.Amount > 0m ? YawaFormat.Amount(notice.Amount) : string.Empty;
            switch (notice.Kind)
            {
                case SessionNoticeKind.SoldWithProfit:
                    return FeedbackCue.Sold;
                case SessionNoticeKind.SoldWithLoss:
                    scene.AmountText = YawaFormat.Amount(-notice.Profit);

                    // Zararın büyüklüğüne eşlikçi karar verir; söz ile görüntü birbirini tutsun.
                    return CompanionCues.FromNotice(notice, snapshot, out _) == CompanionEvent.BigLoss
                        ? FeedbackCue.BigLoss
                        : FeedbackCue.SmallLoss;
                case SessionNoticeKind.RoyaltyReceived:
                case SessionNoticeKind.TruckReturned:
                    return FeedbackCue.RoyaltyReceived;
                case SessionNoticeKind.TaxPaid:
                    return FeedbackCue.TaxPaid;
                case SessionNoticeKind.AidReceived:
                    return FeedbackCue.AidReceived;
                case SessionNoticeKind.RumorHeard:
                case SessionNoticeKind.ChapterOpened:
                case SessionNoticeKind.NewsPublished:
                    return FeedbackCue.NewsPublished;
                case SessionNoticeKind.SeasonEnded:
                    scene.Title = "Yeni sezon!";
                    return FeedbackCue.SeasonEnded;
                case SessionNoticeKind.ChapterCompleted:
                    scene.Title = "Dilek yerine geldi!";
                    return FeedbackCue.SeasonEnded;
                case SessionNoticeKind.DreamCompleted:
                    scene.Title = "Hayal gerçek oldu!";
                    return FeedbackCue.SeasonEnded;
                case SessionNoticeKind.FollowerGained:
                    scene.Title = notice.PersonName;
                    return FeedbackCue.FollowerGained;
                default:
                    throw new ArgumentOutOfRangeException(nameof(notice), notice.Kind, "Bilinmeyen haber türü.");
            }
        }
    }
}
