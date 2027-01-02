using System;
using System.Collections.Generic;
using System.Linq;

namespace Yawa.Shared.Contracts
{
    public sealed class DreamNeedView
    {
        public DreamNeedView(string productId, int needed, int given)
        {
            ProductId = productId;
            Needed = needed;
            Given = given;
        }

        public string ProductId { get; }

        public int Needed { get; }

        public int Given { get; }

        public int Missing => Math.Max(0, Needed - Given);
    }

    /// <summary>Açılan yerin yaptığı iş.</summary>
    public enum PlaceWorkKind { None, Bake, Swap, CallWholesaler, HandOutFlyers, DeclareDay, SendTruck, WorkTwice }

    public enum DeedViewKind { SellGoods, EarnProfit, DeliverOrders, StrikeDeals }

    /// <summary>Bir yeri açan ticaret işi ve ne kadarının yapıldığı.</summary>
    public sealed class DeedView
    {
        public DeedView(DeedViewKind kind, string productId, int target, int done)
        {
            Kind = kind;
            ProductId = productId;
            Target = target;
            Done = done;
        }

        public DeedViewKind Kind { get; }

        /// <summary>Boşsa her mal sayılır.</summary>
        public string ProductId { get; }

        public int Target { get; }

        public int Done { get; }

        public int Left => Math.Max(0, Target - Done);
    }

    /// <summary>Bir iş için seçilebilecek mal ve seçilirse ne olacağı.</summary>
    public sealed class WorkChoiceView
    {
        public WorkChoiceView(string productId, int quantity, decimal before, decimal after)
        {
            ProductId = productId;
            Quantity = quantity;
            Before = before;
            After = after;
        }

        public string ProductId { get; }

        /// <summary>Kamyona yüklenecek adet; ötekilerde 1.</summary>
        public int Quantity { get; }

        /// <summary>Santralde bugünkü toptan fiyat, kamyonda malın piyasa değeri, ilan gününde bugünkü fiyat.</summary>
        public decimal Before { get; }

        /// <summary>İşten sonraki karşılığı.</summary>
        public decimal After { get; }
    }

    /// <summary>Açılan yerin işi: neye yarar, bugün kaç hakkı kaldı, hangi mallarla yapılabilir.</summary>
    public sealed class WorkView
    {
        public static readonly WorkView None = new WorkView(PlaceWorkKind.None, 0, 0m, 0m, 0, Array.Empty<WorkChoiceView>());

        public WorkView(PlaceWorkKind kind, int usesLeft, decimal amount, decimal cost, int hoursLeft, IReadOnlyList<WorkChoiceView> choices)
        {
            Kind = kind;
            UsesLeft = usesLeft;
            Amount = amount;
            Cost = cost;
            HoursLeft = hoursLeft;
            Choices = choices;
        }

        public PlaceWorkKind Kind { get; }

        public int UsesLeft { get; }

        /// <summary>Fırında ekmek, manavda elma adedi; ötekilerde 0 ile 1 arası fayda oranı.</summary>
        public decimal Amount { get; }

        /// <summary>Manavda verilecek ekmek; ötekilerde 0.</summary>
        public decimal Cost { get; }

        /// <summary>Süren etkinin ya da yoldaki kamyonun kalan oyun saati; yoksa 0.</summary>
        public int HoursLeft { get; }

        public IReadOnlyList<WorkChoiceView> Choices { get; }
    }

    /// <summary>Bir kasabalının hayali, gerçekleşmesi için yapılanlar ve açılan yerin işi.</summary>
    public sealed class DreamView
    {
        public DreamView(string id, string personName, string placeName, WorkView work, IReadOnlyList<DeedView> deeds, IReadOnlyList<DreamNeedView> needs, bool isOpen, bool isCompleted, string placeDreamId = "", decimal points = 0m)
        {
            Id = id;
            PersonName = personName;
            PlaceName = placeName;
            Work = work;
            Deeds = deeds;
            Needs = needs;
            IsOpen = isOpen;
            IsCompleted = isCompleted;
            PlaceDreamId = placeDreamId;
            Points = points;
        }

        public string Id { get; }

        public string PersonName { get; }

        public string PlaceName { get; }

        public WorkView Work { get; }

        /// <summary>Yeri açan işler; devam dileğinde boş.</summary>
        public IReadOnlyList<DeedView> Deeds { get; }

        /// <summary>Devam dileğinin istediği mallar; ilk hayalde boş.</summary>
        public IReadOnlyList<DreamNeedView> Needs { get; }

        /// <summary>Hayal yapılmayı bekliyor; açılmış yer için <see cref="IsCompleted"/> geçerlidir.</summary>
        public bool IsOpen { get; }

        public bool IsCompleted { get; }

        /// <summary>Devam dileğinde, açılmış yerin hayali; ilk hayalde boş.</summary>
        public string PlaceDreamId { get; }

        /// <summary>Hepsi verilince kazanılacak sevgi puanı; yalnızca devam dileğinde.</summary>
        public decimal Points { get; }

        /// <summary>0 ile 1 arası. Her iş ve her mal eşit sayılır; yoksa büyük sayı küçüğün emeğini gizler.</summary>
        public float Progress
        {
            get
            {
                float[] shares = Deeds.Select(deed => deed.Done / (float)deed.Target)
                    .Concat(Needs.Select(need => need.Given / (float)need.Needed))
                    .ToArray();
                return shares.Length == 0 ? 0f : shares.Average(share => Math.Min(1f, share));
            }
        }

        /// <summary>Bu mal hayalin kalan işine yarıyor mu?</summary>
        public bool Wants(string productId) => Deeds.Any(deed => deed.Left > 0 && deed.ProductId == productId) || Needs.Any(need => need.Missing > 0 && need.ProductId == productId);
    }
}
