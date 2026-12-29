using System;
using UnityEngine;

namespace Yawa.Core.Events
{
    public enum GameEventKind
    {
        ScreenChanged,
        ItemPurchased,
        ListingCreated,
        BrandCreated,
        PlayerFollowed,
        PlayerUnfollowed,
        LossTaken,
        ActionRejected,
        ListingCancelled,
        ItemSold,
        OrderCompleted,
        RoyaltyReceived,
        TaxPaid,
        AidReceived,
        NewsPublished,
        SeasonEnded,
        SellSheetOpened,
        FollowerGained,
    }

    public readonly struct GameEventData
    {
        public GameEventData(GameEventKind kind, string subject = "", string message = "")
        {
            Kind = kind;
            Subject = subject;
            Message = message;
        }

        public GameEventKind Kind { get; }

        /// <summary>Ürün, tüccar veya ekran kimliği.</summary>
        public string Subject { get; }

        /// <summary>Oyuncuya gösterilen metin; yoksa boş.</summary>
        public string Message { get; }
    }

    /// <summary>Eşlikçi, ses ve animasyonların ekranlara bağlanmadan dinlediği olaylar.</summary>
    public static class GameEvents
    {
        public static event Action<GameEventData>? Raised;

        public static void Raise(GameEventData gameEvent) => Raised?.Invoke(gameEvent);

        // Domain Reload kapalıyken eski dinleyiciler bir sonraki oynatmaya sızmasın.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetListeners() => Raised = null;
    }
}
