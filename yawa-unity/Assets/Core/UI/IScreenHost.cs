using System;
using System.Threading.Tasks;
using UnityEngine.UIElements;
using Yawa.Core.Events;
using Yawa.Shared.Contracts;

namespace Yawa.Core.UI
{
    /// <summary>Özellik ekranlarının uygulama kabuğundan istediği hizmetler.</summary>
    public interface IScreenHost
    {
        IGameSession Session { get; }

        /// <summary>Oyun durumu değişti ve ekranı yenilemek güvenli (oyuncu o an bir şeye basmıyor).</summary>
        event Action Refreshed;

        void OpenSheet(VisualElement content);

        void CloseSheet();

        void ShowScreen(string screenId);

        /// <summary>
        /// İşlemi çalıştırır, sonucu oyuncuya gösterir ve olayı yayınlar.
        /// Aynı anda ikinci işlem kabul edilmez; çift dokunma iki kez satın almaz.
        /// </summary>
        void RunAction(Func<Task<ActionResult>> action, GameEventData successEvent, Action? onSuccess = null);

        void ShowMessage(string message, bool isError);
    }

    public static class ScreenIds
    {
        public const string Welcome = "welcome";
        public const string Shop = "shop";
        public const string Market = "market";
        public const string Storage = "storage";
        public const string Season = "season";
    }
}
