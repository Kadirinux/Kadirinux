using System;
using System.Collections.Generic;
using System.Linq;

namespace Yawa.Bazaar.Core
{
    public enum SeasonPhase { ChooseStreet, Stock, Selling, DayEnd, ChooseCharm, Won, Lost }

    /// <summary>
    /// Aynı kişi bir gün sınanmak, başka bir gün dinlenmek ister: kiralı sezon, kirasız sakin gün
    /// ve herkese aynı çarşının açıldığı günlük yarış.
    /// </summary>
    public enum GameMode { Season, Calm, Race }

    /// <summary>Toptancının bugünkü tek kalemi.</summary>
    public sealed class SupplyOffer
    {
        public SupplyOffer(GoodId good, int price, int left)
        {
            Good = good;
            Price = price;
            Left = left;
        }

        public GoodId Good { get; }
        public int Price { get; }
        public int Left { get; internal set; }
    }

    public readonly struct Sale
    {
        public Sale(HaggleResult result, int price, int limit, int bonus, int cost, CustomerKind kind, GoodId good)
        {
            Result = result;
            Price = price;
            Limit = limit;
            Bonus = bonus;
            Cost = cost;
            Kind = kind;
            Good = good;
        }

        public HaggleResult Result { get; }
        public int Price { get; }

        /// <summary>Müşterinin gerçekten ödeyeceği en yüksek fiyat.</summary>
        public int Limit { get; }
        public int Bonus { get; }
        public int Cost { get; }
        public CustomerKind Kind { get; }
        public GoodId Good { get; }
        public int Missed => Math.Max(0, Limit - Price);
    }

    public readonly struct StallItem
    {
        public StallItem(GoodId good, int cost)
        {
            Good = good;
            Cost = cost;
        }

        public GoodId Good { get; }
        public int Cost { get; }
    }

    /// <summary>
    /// Yedi günlük bir sezon: semt seç, mal al, pazarlık et, kirayı öde. Bütün kurallar buradadır;
    /// çizim ve dokunma bu sınıfı yalnızca okur ve çağırır.
    /// </summary>
    public sealed class Season
    {
        public const int DayCount = 7;
        public const int BaseSlots = 6;
        private const int StartMoney = 45;
        private const int AlbumMoney = 6;
        private const int CharmChoices = 3;
        private const int MaxStreakBonus = 6;
        private const float StreakBonus = 0.06f;
        private const float WantedBoost = 1.35f;
        private const float WishMissFactor = 0.72f;
        private const float RumourTruth = 0.75f;
        private const int CreditLoaves = 3;
        private const float RentGrowth = 0.45f;
        private const int RaceDay = 4;
        private const int RaceMoney = 320;

        private static readonly int[] RentDays = { 3, 5, 7 };
        private static readonly int[] Rents = { 90, 240, 700 };

        private readonly List<StallItem> stall = new List<StallItem>();
        private readonly List<CharmId> charms = new List<CharmId>();
        private readonly List<CharmId> charmOffers = new List<CharmId>();
        private readonly List<SupplyOffer> supply = new List<SupplyOffer>();
        private readonly List<Sale> sales = new List<Sale>();
        private readonly List<TreasureId> foundToday = new List<TreasureId>();
        private readonly HashSet<TreasureId> album;
        private readonly Queue<Customer> queue = new Queue<Customer>();
        private readonly Dice dice;
        private bool isEvilEyeUsed;

        public Season(int number, uint seed, IEnumerable<TreasureId> album)
        {
            Number = Math.Max(1, number);
            this.album = new HashSet<TreasureId>(album);
            dice = new Dice(seed);
            Money = StartMoney + (this.album.Count * AlbumMoney);
            Day = 1;
            Wanted = GoodId.Apple;
            Rumour = PickUnlocked(2);
            Phase = SeasonPhase.ChooseStreet;
        }

        /// <summary>Sakin gün: kira, yankesici ve acele yoktur; oyuncu istediği kadar sürdürür.</summary>
        public static Season CreateCalm(uint seed, IEnumerable<TreasureId> album) => new Season(1, seed, album) { Mode = GameMode.Calm };

        /// <summary>Günün yarışı: tek gün, herkese aynı tohum ve aynı para. Albüm üstünlük sağlamasın diye hesaba katılmaz.</summary>
        public static Season CreateRace(uint daySeed)
        {
            var race = new Season(1, daySeed, Array.Empty<TreasureId>()) { Mode = GameMode.Race, Day = RaceDay, Money = RaceMoney };
            race.Wanted = race.PickUnlocked(RaceDay);
            return race;
        }

        private Season(SeasonSave save)
        {
            Number = save.Number;
            album = new HashSet<TreasureId>(save.Album);
            dice = new Dice(save.DiceState);
            Money = save.Money;
            Day = save.Day;
            Wanted = save.Wanted;
            Rumour = save.Rumour;
            TotalEarned = save.TotalEarned;
            RivalEarned = save.RivalEarned;
            stall.AddRange(save.Stall);
            charms.AddRange(save.Charms);
            Phase = SeasonPhase.ChooseStreet;
        }

        public GameMode Mode { get; private set; }
        public int Number { get; }
        public int Day { get; private set; }
        public int Money { get; private set; }
        public SeasonPhase Phase { get; private set; }
        public StreetId Street { get; private set; }

        /// <summary>Bugün çarşının aradığı mal; değeri artar.</summary>
        public GoodId Wanted { get; private set; }

        /// <summary>Yarın aranacağı söylenen mal. Her zaman doğru çıkmaz.</summary>
        public GoodId Rumour { get; private set; }
        public int Streak { get; private set; }
        public int TotalEarned { get; private set; }

        /// <summary>Rakip tilkinin sezon kazancı.</summary>
        public int RivalEarned { get; private set; }
        public bool IsOnCredit { get; private set; }
        public int RivalToday { get; private set; }
        public int EarnedToday => sales.Sum(sale => sale.Price + sale.Bonus);
        public Customer? Current { get; private set; }
        public Haggle? Haggle { get; private set; }

        /// <summary>Tezgâhtan seçilen gözün sırası; alışta -1.</summary>
        public int ChosenSlot { get; private set; } = -1;
        public bool IsThiefHere { get; private set; }
        public int ThiefSlot { get; private set; } = -1;

        public IReadOnlyList<StallItem> Stall => stall;
        public IReadOnlyList<CharmId> Charms => charms;
        public IReadOnlyList<CharmId> CharmOffers => charmOffers;
        public IReadOnlyList<SupplyOffer> Supply => supply;
        public IReadOnlyList<Sale> SalesToday => sales;
        public IReadOnlyList<TreasureId> FoundToday => foundToday;
        public IReadOnlyCollection<TreasureId> Album => album;
        public IEnumerable<Customer> Waiting => queue;
        public int SlotCount => BaseSlots + (Has(CharmId.WideAwning) ? 2 : 0);

        public bool Has(CharmId charm) => charms.Contains(charm);

        // ---------------------------------------------------------------- kira

        public int NextRentDay => RentDays.First(day => day >= Math.Min(Day, DayCount));
        public int NextRent => GetRent(NextRentDay);
        public bool HasRent => Mode == GameMode.Season;
        public bool IsRentDue => HasRent && NextRentDay == Day;

        private int GetRent(int day) => (int)Math.Round(Rents[Array.IndexOf(RentDays, day)] * (1f + ((Number - 1) * RentGrowth)) / 5f) * 5;

        // ---------------------------------------------------------------- sabah

        public bool IsOpen(StreetId street) => Day >= Catalog.Get(street).FirstDay || Number > 1 || Mode == GameMode.Race;

        public bool ChooseStreet(StreetId street)
        {
            if (Phase != SeasonPhase.ChooseStreet || !IsOpen(street))
            {
                return false;
            }

            Street = street;
            Phase = SeasonPhase.Stock;
            supply.Clear();
            // En iyi üç mal gelir: az ve büyük seçenek, uzun listeden daha kolay karar verdirir.
            foreach (Good good in Catalog.AllGoods.Where(item => item.FirstDay <= Day).Reverse().Take(CharmChoices).Reverse())
            {
                int price = Math.Max(1, (int)Math.Round(good.BaseValue * dice.Between(0.9f, 1.1f)));
                supply.Add(new SupplyOffer(good.Id, price, Catalog.GetSupply(good.Rarity)));
            }

            // En ucuz mal hep bulunur; parası biten oyuncu oyundan düşmez.
            if (supply[0].Good != GoodId.Bread && Money < supply[0].Price * 2)
            {
                supply[0] = new SupplyOffer(GoodId.Bread, Catalog.Get(GoodId.Bread).BaseValue, Catalog.GetSupply(Rarity.Common));
            }

            // Kirayı ödeyip beş parasız kalan oyuncu kilitlenmesin: Tombik veresiye ekmek bırakır.
            IsOnCredit = stall.Count == 0 && Money < supply[0].Price;
            for (int loaf = 0; IsOnCredit && loaf < CreditLoaves; loaf++)
            {
                stall.Add(new StallItem(GoodId.Bread, 0));
            }

            return true;
        }

        public bool CanBuy(int offerIndex) => Phase == SeasonPhase.Stock && offerIndex >= 0 && offerIndex < supply.Count
            && supply[offerIndex].Left > 0 && supply[offerIndex].Price <= Money && stall.Count < SlotCount;

        public bool Buy(int offerIndex)
        {
            if (!CanBuy(offerIndex))
            {
                return false;
            }

            SupplyOffer offer = supply[offerIndex];
            offer.Left--;
            Money -= offer.Price;
            stall.Add(new StallItem(offer.Good, offer.Price));
            return true;
        }

        /// <summary>Tezgâhı açmadan önce yanlış alınan mal aynı paraya geri verilir.</summary>
        public bool ReturnGood(int slot)
        {
            if (Phase != SeasonPhase.Stock || slot < 0 || slot >= stall.Count)
            {
                return false;
            }

            StallItem item = stall[slot];
            SupplyOffer? offer = supply.FirstOrDefault(candidate => candidate.Good == item.Good && candidate.Price == item.Cost);
            if (offer == null)
            {
                return false;
            }

            offer.Left++;
            Money += item.Cost;
            stall.RemoveAt(slot);
            return true;
        }

        public bool OpenStall()
        {
            if (Phase != SeasonPhase.Stock || stall.Count == 0)
            {
                return false;
            }

            Phase = SeasonPhase.Selling;
            sales.Clear();
            foundToday.Clear();
            queue.Clear();
            Streak = 0;
            isEvilEyeUsed = false;
            FillQueue();
            CallNext();
            return true;
        }

        private void FillQueue()
        {
            Street street = Catalog.Get(Street);
            var guests = new List<Customer>();
            for (int index = 0; index < street.Customers; index++)
            {
                guests.Add(CreateBuyer(street, index));
            }

            List<TreasureId> missing = Catalog.AllTreasures.Select(item => item.Id).Where(id => !album.Contains(id)).ToList();
            for (int index = 0; index < street.Sellers && missing.Count > 0; index++)
            {
                // Pahalı hazine, parası yetmeyen oyuncuya boşuna gösterilmez.
                List<TreasureId> affordable = missing.Where(id => Catalog.Get(id).Value * 0.8f <= Money).ToList();
                List<TreasureId> pool = affordable.Count > 0 ? affordable : missing;
                TreasureId treasure = pool[dice.Pick(pool.Count)];
                missing.Remove(treasure);
                Temper temper = Temper.Get(CustomerKind.Crow);
                guests.Insert(1 + dice.Pick(guests.Count), new Customer(CustomerKind.Crow, GoodId.Bread,
                    dice.Between(temper.MinGenerosity, temper.MaxGenerosity), temper.Tea, treasure));
            }

            foreach (Customer guest in guests)
            {
                queue.Enqueue(guest);
            }
        }

        private Customer CreateBuyer(Street street, int index)
        {
            // İlk gün huylar tek tek tanıtılır, sonra karışık gelir.
            CustomerKind kind = IsFirstLesson
                ? new[] { CustomerKind.Dog, CustomerKind.Mouse, CustomerKind.Dog, CustomerKind.Goat, CustomerKind.Mouse, CustomerKind.Bear }[index % 6]
                : PickKind(street.Id);
            Temper temper = Temper.Get(kind);

            // İstek çoğunlukla tezgâhtaki maldan seçilir; bazen olmayan bir şey ister ve oyuncuyu ikna etmeye zorlar.
            GoodId wish = (IsFirstLesson && index == 0) || dice.Chance(0.78f) ? stall[dice.Pick(stall.Count)].Good : dice.Chance(0.5f) ? Wanted : PickUnlocked(Day);
            int tea = Math.Max(1, temper.Tea + street.ExtraTea + (Has(CharmId.Teapot) ? 1 : 0) + (Mode == GameMode.Calm ? 1 : 0));
            return new Customer(kind, wish, dice.Between(temper.MinGenerosity, temper.MaxGenerosity) * street.Generosity, tea);
        }

        private bool IsFirstLesson => Mode == GameMode.Season && Day == 1 && Number == 1;

        private CustomerKind PickKind(StreetId street)
        {
            CustomerKind[] pool = street switch
            {
                StreetId.Neighbourhood => new[] { CustomerKind.Dog, CustomerKind.Dog, CustomerKind.Mouse, CustomerKind.Goat, CustomerKind.Bear, CustomerKind.Hen },
                StreetId.Harbour => new[] { CustomerKind.Cat, CustomerKind.Cat, CustomerKind.Bear, CustomerKind.Bear, CustomerKind.Hen, CustomerKind.Goat },
                _ => new[] { CustomerKind.Cat, CustomerKind.Goat, CustomerKind.Dog, CustomerKind.Bear },
            };
            return pool[dice.Pick(pool.Length)];
        }

        // ---------------------------------------------------------------- satış

        /// <summary>Müşterinin bu mala biçtiği piyasa değeri; bugün aranan mal daha değerlidir.</summary>
        public int GetValue(GoodId good) => (int)Math.Round(Catalog.Get(good).BaseValue * (good == Wanted ? WantedBoost : 1f));

        public bool Offer(int slot)
        {
            if (Phase != SeasonPhase.Selling || Current == null || Current.IsSeller || Haggle != null || IsThiefHere || slot < 0 || slot >= stall.Count)
            {
                return false;
            }

            GoodId good = stall[slot].Good;
            int value = GetValue(good);
            float match = good == Current.Wish ? (Has(CharmId.Pomegranate) ? 1.3f : 1f) : WishMissFactor;
            ChosenSlot = slot;
            Haggle = new Haggle(value, Math.Max(1f, value * Current.Generosity * match), Current.Tea, false, PerfectRatio);
            return true;
        }

        private float PerfectRatio => Has(CharmId.GoldTooth) ? 0.82f : Core.Haggle.PerfectRatio;

        /// <summary>Hazine getiren satıcıyla fiyat kırmaya başlar.</summary>
        public bool AskForTreasure()
        {
            if (Phase != SeasonPhase.Selling || Current?.Treasure == null || Haggle != null)
            {
                return false;
            }

            int value = Catalog.Get(Current.Treasure.Value).Value;
            Haggle = new Haggle(value, value * Current.Generosity, Current.Tea, true, PerfectRatio);
            return true;
        }

        /// <summary>Fiyat söylenmeden mal geri alınabilir; içilen çay geri gelmez.</summary>
        public bool TakeBack()
        {
            if (Haggle == null || Current == null)
            {
                return false;
            }

            Current.Tea = Haggle.Tea;
            Haggle = null;
            ChosenSlot = -1;
            return true;
        }

        /// <summary>Parmak kalktı: ekrandaki fiyat teklif edilir.</summary>
        public Sale Release()
        {
            if (Haggle == null || Current == null)
            {
                throw new InvalidOperationException("Süren bir pazarlık yok.");
            }

            Haggle haggle = Haggle;
            // Parası yetmeyen oyuncu hazineyi alamaz; satıcı bekler, çay azalmaz.
            if (haggle.IsBuying && haggle.Price > Money)
            {
                return new Sale(HaggleResult.Refused, haggle.Price, haggle.LimitPrice, 0, 0, Current.Kind, Current.Wish);
            }

            HaggleResult result = haggle.Release();
            int price = haggle.IsBuying || result != HaggleResult.Refused ? haggle.Price : 0;
            StallItem item = ChosenSlot >= 0 ? stall[ChosenSlot] : default;
            if (result == HaggleResult.Refused || result == HaggleResult.WalkedAway)
            {
                if (Has(CharmId.EvilEye) && !isEvilEyeUsed)
                {
                    isEvilEyeUsed = true;
                    Current.Tea = haggle.Tea + 1;
                    Haggle = new Haggle(haggle.IsBuying ? Catalog.Get(Current.Treasure!.Value).Value : GetValue(item.Good), haggle.Limit,
                        Current.Tea, haggle.IsBuying, PerfectRatio);
                    return new Sale(HaggleResult.Refused, price, haggle.LimitPrice, 0, item.Cost, Current.Kind, item.Good);
                }

                Current.Tea = haggle.Tea;
                Streak = 0;
                if (result == HaggleResult.WalkedAway)
                {
                    Haggle = null;
                    ChosenSlot = -1;
                }

                return new Sale(result, price, haggle.LimitPrice, 0, item.Cost, Current.Kind, item.Good);
            }

            Streak = result == HaggleResult.Perfect ? Streak + 1 : result == HaggleResult.Cheap ? 0 : Streak;
            Haggle = null;
            if (haggle.IsBuying)
            {
                Money -= price;
                TreasureId treasure = Current.Treasure!.Value;
                album.Add(treasure);
                foundToday.Add(treasure);
                return new Sale(result, price, haggle.LimitPrice, 0, 0, Current.Kind, Current.Wish);
            }

            int bonus = result == HaggleResult.Perfect ? GetStreakBonus(price) : 0;
            var sale = new Sale(result, price, haggle.LimitPrice, bonus, item.Cost, Current.Kind, item.Good);
            sales.Add(sale);
            Money += price + bonus;
            stall.RemoveAt(ChosenSlot);
            ChosenSlot = -1;
            return sale;
        }

        /// <summary>İkinci tam isabetten başlayarak her halka biraz daha ikramiye getirir.</summary>
        private int GetStreakBonus(int price)
        {
            if (Streak < 2)
            {
                return 0;
            }

            float rate = Math.Min(Streak, MaxStreakBonus) * StreakBonus * (Has(CharmId.Drum) ? 2f : 1f);
            return Math.Max(1, (int)Math.Round(price * rate));
        }

        /// <summary>Müşteri tezgâhtan ayrılır, sıradaki gelir. Sıra ya da mal bitince gün kapanır.</summary>
        public void CallNext()
        {
            if (Phase != SeasonPhase.Selling)
            {
                return;
            }

            bool isFirst = Current == null;
            Haggle = null;
            ChosenSlot = -1;
            if (!isFirst && Mode != GameMode.Calm && !IsThiefHere && stall.Count > 0 && queue.Count > 0 && dice.Chance(Catalog.Get(Street).ThiefChance))
            {
                IsThiefHere = true;
                ThiefSlot = dice.Pick(stall.Count);
                Current = null;
                return;
            }

            IsThiefHere = false;
            ThiefSlot = -1;
            while (queue.Count > 0)
            {
                Current = queue.Dequeue();
                if (stall.Count > 0 || Current.IsSeller)
                {
                    return;
                }
            }

            Current = null;
            CloseDay();
        }

        /// <returns>Yakalandıysa bahşiş, kaçtıysa 0.</returns>
        public int ResolveThief(bool isCaught)
        {
            if (!IsThiefHere)
            {
                return 0;
            }

            int tip = 0;
            if (isCaught)
            {
                tip = Math.Max(2, (int)Math.Round(stall[ThiefSlot].Cost * (Has(CharmId.Whistle) ? 0.8f : 0.4f)));
                Money += tip;
            }
            else
            {
                stall.RemoveAt(ThiefSlot);
            }

            ThiefSlot = -1;
            // CallNext aynı hırsızı yeniden çağırmasın diye bayrak o ana dek açık kalır.
            CallNext();
            return tip;
        }

        // ---------------------------------------------------------------- akşam

        private void CloseDay()
        {
            Phase = SeasonPhase.DayEnd;
            TotalEarned += EarnedToday;
            // Tilki malın pahalandığı günlerde o da daha çok kazanır; oran ortalama bir oyuncuya denktir.
            // Yarışta oyuncunun parası günün olağanından çoktur; tilkininki de öyle.
            float purse = Mode == GameMode.Race ? 1.5f : 1f;
            RivalToday = (int)Math.Round(purse * (38f + (22f * Day * Day * 0.62f)) * dice.Between(0.8f, 1.2f) * (1f + ((Number - 1) * RentGrowth)));
            RivalEarned += RivalToday;
        }

        /// <summary>Kasayı kapatır: gerekiyorsa kira ödenir, sonra uğur seçimine ya da sezon sonuna geçilir.</summary>
        public void FinishDay()
        {
            if (Phase != SeasonPhase.DayEnd)
            {
                return;
            }

            if (Mode == GameMode.Race)
            {
                Phase = SeasonPhase.Won;
                return;
            }

            if (IsRentDue)
            {
                if (Money < NextRent)
                {
                    Phase = SeasonPhase.Lost;
                    return;
                }

                Money -= NextRent;
                if (Day == DayCount)
                {
                    Phase = SeasonPhase.Won;
                    return;
                }
            }

            charmOffers.Clear();
            List<CharmId> pool = Catalog.AllCharms.Select(charm => charm.Id).Where(id => !Has(id)).ToList();
            while (charmOffers.Count < CharmChoices && pool.Count > 0)
            {
                int index = dice.Pick(pool.Count);
                charmOffers.Add(pool[index]);
                pool.RemoveAt(index);
            }

            Phase = SeasonPhase.ChooseCharm;
            if (charmOffers.Count == 0)
            {
                StartNextDay();
            }
        }

        public bool ChooseCharm(CharmId charm)
        {
            if (Phase != SeasonPhase.ChooseCharm || !charmOffers.Contains(charm))
            {
                return false;
            }

            charms.Add(charm);
            StartNextDay();
            return true;
        }

        private void StartNextDay()
        {
            Day++;
            GoodId promised = Rumour;
            bool isTrue = Has(CharmId.Newspaper) || dice.Chance(RumourTruth);
            Wanted = isTrue ? promised : PickOther(promised);
            Rumour = PickUnlocked(Math.Min(DayCount, Day + 1));
            Phase = SeasonPhase.ChooseStreet;
        }

        private GoodId PickOther(GoodId except)
        {
            GoodId[] pool = Catalog.AllGoods.Where(good => good.FirstDay <= Day && good.Id != except).Select(good => good.Id).ToArray();
            return pool[dice.Pick(pool.Length)];
        }

        private GoodId PickUnlocked(int day)
        {
            GoodId[] pool = Catalog.AllGoods.Where(good => good.FirstDay <= day).Reverse().Take(3).Select(good => good.Id).ToArray();
            return pool[dice.Pick(pool.Length)];
        }

        // ---------------------------------------------------------------- kayıt

        /// <summary>Kayıt yalnızca sabahları alınır; gün ortasında çıkan oyuncu o güne baştan başlar.</summary>
        public SeasonSave CreateSave() => new SeasonSave(Number, Day, Money, Wanted, Rumour, TotalEarned, RivalEarned, dice.State,
            stall.ToArray(), charms.ToArray(), album.ToArray());

        public static Season Load(SeasonSave save) => new Season(save);
    }
}
