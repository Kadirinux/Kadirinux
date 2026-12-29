using UnityEngine.UIElements;
using Yawa.Core.UI;
using Yawa.Shared.Contracts;
using Yawa.Shared.Text;

namespace Yawa.Features.Storage
{
    /// <summary>Depo ve marka atölyesi.</summary>
    public sealed class StorageScreen : GameScreen
    {
        private readonly IScreenHost host;

        public StorageScreen(IScreenHost host)
            : base(ScreenIds.Storage)
        {
            this.host = host;
        }

        public override void Refresh(GameSnapshot snapshot)
        {
            Content.Clear();
            Content.Add(Ui.Title("Depo"));
            Content.Add(Ui.Text($"Ürünlerin değeri {YawaFormat.Money(snapshot.InventoryValue)}", "muted"));

            if (snapshot.Inventory.Count == 0)
            {
                Content.Add(Ui.EmptyState("Depon boş. İlk ürününü pazardan al."));
            }

            foreach (InventoryView item in snapshot.Inventory)
            {
                ProductView? product = snapshot.FindProduct(item.ProductId);
                if (product != null)
                {
                    Content.Add(CreateItemCard(item, product));
                }
            }

            Content.Add(Ui.SectionTitle("Marka atölyesi"));
            Content.Add(CreateWorkshopCard(snapshot));
        }

        private VisualElement CreateItemCard(InventoryView item, ProductView product) => Ui.Card(Ui.Row(
            new ProductIcon(product.IconKey),
            Ui.Column(
                Ui.Text(product.Name, "strong"),
                Ui.Text($"{item.Quantity} tane, alış {YawaFormat.Amount(item.AverageCost)}", "muted")),
            new LipButton("Sat", LipTone.Gold, () => host.OpenSheet(new SellSheet(host, item, product)))
                .WithClass("lip-button--compact")));

        private VisualElement CreateWorkshopCard(GameSnapshot snapshot)
        {
            BrandTerms terms = snapshot.BrandTerms;
            if (snapshot.Balance >= terms.RequiredBalance)
            {
                return Ui.Card(
                    Ui.Text("Atölyen hazır!", "strong"),
                    Ui.Text($"Kuruluş {YawaFormat.Money(terms.Cost)} tutuyor.", "muted"),
                    new LipButton("Marka kur", LipTone.Purple, () => host.OpenSheet(new BrandSheet(host))));
            }

            var progress = new ProgressPill();
            progress.SetProgress((float)(snapshot.Balance / terms.RequiredBalance));
            return Ui.Card(
                Ui.Text("Kendi markan için biriktir", "strong", "wrap"),
                progress,
                Ui.Text($"{YawaFormat.Amount(snapshot.Balance)} / {YawaFormat.Money(terms.RequiredBalance)}", "muted"));
        }
    }
}
