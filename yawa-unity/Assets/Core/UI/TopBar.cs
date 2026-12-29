using UnityEngine.UIElements;
using Yawa.Shared.Contracts;
using Yawa.Shared.Text;

namespace Yawa.Core.UI
{
    /// <summary>
    /// Her ekranda görünen kese, takipçi ve gün bilgisi. Alışveriş hangi ekranda olursa olsun
    /// oyuncu parasının değiştiğini burada görür; paralar buradan çıkar, buraya girer.
    /// </summary>
    public sealed class TopBar : VisualElement
    {
        /// <summary>Artan para, uçan paralar keseye varınca saymaya başlar.</summary>
        private const float IncomeDelaySeconds = 0.42f;

        /// <summary>Takipçi sayacı, yürüyen kişi varınca artar.</summary>
        private const float FollowerDelaySeconds = 2.45f;

        private readonly CountingLabel balance;
        private readonly CountingLabel followers;
        private readonly Label day = Ui.Text(string.Empty, "top-bar__text");
        private decimal shownBalance;

        public TopBar(GameSnapshot snapshot)
        {
            shownBalance = snapshot.Balance;
            balance = new CountingLabel(YawaFormat.Amount, snapshot.Balance).WithClass("top-bar__text", "top-bar__balance");
            followers = new CountingLabel(FormatFollowers, snapshot.FollowerCount).WithClass("top-bar__text");
            Purse = CreateChip(new VisualElement().WithClass("coin").WithChildren(new VisualElement().WithClass("coin__face")), balance)
                .WithClass("top-bar__chip--purse");
            Followers = CreateChip(followers);
            AddToClassList("top-bar");
            this.WithChildren(Purse, new VisualElement().WithClass("top-bar__space"), Followers, CreateChip(day));
            Refresh(snapshot);
        }

        public VisualElement Purse { get; }

        public VisualElement Followers { get; }

        public void Refresh(GameSnapshot snapshot)
        {
            balance.SetValue(snapshot.Balance, snapshot.Balance > shownBalance ? IncomeDelaySeconds : 0f);
            shownBalance = snapshot.Balance;
            followers.SetValue(snapshot.FollowerCount, FollowerDelaySeconds);
            day.text = $"{snapshot.Season.Day}. gün";
        }

        private static string FormatFollowers(decimal count) => $"{count:0} takipçi";

        private static VisualElement CreateChip(params VisualElement[] children) =>
            new VisualElement { pickingMode = PickingMode.Ignore }.WithClass("top-bar__chip").WithChildren(children);
    }
}
