using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Yawa.Bazaar.Core
{
    public sealed class SeasonSave
    {
        public SeasonSave(int number, int day, int money, GoodId wanted, GoodId rumour, int totalEarned, int rivalEarned, uint diceState,
            StallItem[] stall, CharmId[] charms, TreasureId[] album)
        {
            Number = number;
            Day = day;
            Money = money;
            Wanted = wanted;
            Rumour = rumour;
            TotalEarned = totalEarned;
            RivalEarned = rivalEarned;
            DiceState = diceState;
            Stall = stall;
            Charms = charms;
            Album = album;
        }

        public int Number { get; }
        public int Day { get; }
        public int Money { get; }
        public GoodId Wanted { get; }
        public GoodId Rumour { get; }
        public int TotalEarned { get; }
        public int RivalEarned { get; }
        public uint DiceState { get; }
        public StallItem[] Stall { get; }
        public CharmId[] Charms { get; }
        public TreasureId[] Album { get; }
    }

    /// <summary>Sezonlar arasında kalan her şey: albüm, müşteri defteri, rekor ve yarım kalan sezon.</summary>
    public sealed class Profile
    {
        private const string Header = "yawa1";
        private const int MeetingsToKnow = 2;

        private readonly Dictionary<CustomerKind, int> meetings = new Dictionary<CustomerKind, int>();

        public HashSet<TreasureId> Album { get; } = new HashSet<TreasureId>();
        public int SeasonNumber { get; set; } = 1;
        public int BestEarned { get; set; }
        public bool HasSeenTutorial { get; set; }
        public bool IsSoundOff { get; set; }

        /// <summary>Günün yarışı: hangi günün rekoru olduğu (1970'ten beri gün) ve rekor.</summary>
        public int RaceDate { get; private set; }
        public int RaceBest { get; private set; }
        public SeasonSave? Unfinished { get; set; }

        public int GetRaceBest(int date) => date == RaceDate ? RaceBest : 0;

        /// <returns>Bugünün rekoru kırıldıysa doğru.</returns>
        public bool RecordRace(int date, int earned)
        {
            if (earned <= GetRaceBest(date))
            {
                return false;
            }

            RaceDate = date;
            RaceBest = earned;
            return true;
        }

        public void Meet(CustomerKind kind) => meetings[kind] = GetMeetings(kind) + 1;

        public int GetMeetings(CustomerKind kind) => meetings.TryGetValue(kind, out int count) ? count : 0;

        /// <summary>İkinci karşılaşmadan sonra müşterinin sırrı deftere yazılır.</summary>
        public bool Knows(CustomerKind kind) => GetMeetings(kind) >= MeetingsToKnow;

        public string Write()
        {
            var fields = new List<string>
            {
                Header, Text(SeasonNumber), Text(BestEarned), Join(new[] { HasSeenTutorial ? 1 : 0, IsSoundOff ? 1 : 0, RaceDate, RaceBest }), Join(Album.Select(id => (int)id)),
                Join(Temper.Everyone.Select(temper => GetMeetings(temper.Kind))),
            };
            if (Unfinished != null)
            {
                SeasonSave save = Unfinished;
                fields.Add(Join(new[] { save.Number, save.Day, save.Money, (int)save.Wanted, (int)save.Rumour, save.TotalEarned, save.RivalEarned }));
                fields.Add(save.DiceState.ToString(CultureInfo.InvariantCulture));
                fields.Add(Join(save.Stall.SelectMany(item => new[] { (int)item.Good, item.Cost })));
                fields.Add(Join(save.Charms.Select(id => (int)id)));
            }

            return string.Join(";", fields);
        }

        /// <summary>Bozuk ya da tanınmayan kayıtta boş profil döner; oyun hiçbir zaman açılışta takılmaz.</summary>
        public static Profile Read(string? text)
        {
            var profile = new Profile();
            string[] fields = (text ?? string.Empty).Split(';');
            if (fields.Length < 6 || fields[0] != Header)
            {
                return profile;
            }

            try
            {
                profile.SeasonNumber = Math.Max(1, Number(fields[1]));
                profile.BestEarned = Math.Max(0, Number(fields[2]));
                int[] marks = Numbers(fields[3]);
                profile.HasSeenTutorial = marks[0] == 1;
                profile.IsSoundOff = marks[1] == 1;
                profile.RaceDate = marks[2];
                profile.RaceBest = Math.Max(0, marks[3]);
                foreach (int id in Numbers(fields[4]))
                {
                    profile.Album.Add(Check((TreasureId)id));
                }

                int[] counts = Numbers(fields[5]);
                for (int index = 0; index < Math.Min(counts.Length, Temper.Everyone.Count); index++)
                {
                    profile.meetings[(CustomerKind)index] = counts[index];
                }

                if (fields.Length >= 10)
                {
                    profile.Unfinished = ReadSeason(fields, profile);
                }

                return profile;
            }
            catch (Exception exception) when (exception is FormatException || exception is OverflowException || exception is IndexOutOfRangeException)
            {
                return new Profile();
            }
        }

        private static SeasonSave ReadSeason(string[] fields, Profile profile)
        {
            int[] head = Numbers(fields[6]), stall = Numbers(fields[8]);
            if (head[1] < 1 || head[1] > Season.DayCount || head[2] < 0)
            {
                throw new FormatException("Gün ya da para aralık dışında.");
            }

            StallItem[] items = Enumerable.Range(0, stall.Length / 2).Select(index => new StallItem(Check((GoodId)stall[index * 2]), stall[(index * 2) + 1])).ToArray();
            return new SeasonSave(head[0], head[1], head[2], Check((GoodId)head[3]), Check((GoodId)head[4]), head[5], head[6],
                uint.Parse(fields[7], CultureInfo.InvariantCulture), items, Numbers(fields[9]).Select(id => Check((CharmId)id)).ToArray(), profile.Album.ToArray());
        }

        private static T Check<T>(T value) where T : struct, Enum =>
            Enum.IsDefined(typeof(T), value) ? value : throw new FormatException($"Tanınmayan kimlik: {value}");

        private static string Text(int value) => value.ToString(CultureInfo.InvariantCulture);
        private static string Join(IEnumerable<int> values) => string.Join(",", values.Select(Text));
        private static int Number(string text) => int.Parse(text, CultureInfo.InvariantCulture);
        private static int[] Numbers(string text) => text.Length == 0 ? Array.Empty<int>() : text.Split(',').Select(Number).ToArray();
    }
}
