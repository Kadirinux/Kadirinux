using System;
using System.Collections.Generic;
using System.Linq;
using Yawa.Shared.Contracts;

namespace Yawa.Feed.Core
{
    /// <summary>Oyuncu dönünce kasabalıların bıraktığı not. Beklemekten söz eder, sitem etmez.</summary>
    public static class AwayNotes
    {
        private const string HostName = "Tombik";
        private const string AllDone = "Kasaba iyi, merak etme. Meydanda çayın hazır, ne zaman istersen.";

        // Anahtar, açık hayalin ya da devam dileğinin kimliğidir.
        private static readonly Dictionary<string, string> Notes = new Dictionary<string, string>
        {
            ["firin"] = "Tezgâhına göz kulak oldum evladım. Ekmekler satılınca ocağı yakarız, acelesi yok.",
            ["manav"] = "Gelene geçene senin tezgâhı gösterdim. Benim kepenk de bir gün kalkar elbet.",
            ["santral"] = "Tezgâhının önünden geçtim, her şey yerindeydi. Telefon hattını da konuşuruz bir ara.",
            ["okul"] = "Çocuklar seni sordu, \"yakında gelir\" dedim. Haklı çıktım!",
            ["belediye"] = "Yokluğunda kasabaya sahip çıktık. Belediye işi seni bekler, telaşa gerek yok.",
            ["garaj"] = "Yolda gözüm sendeydi. Garaj için ne zaman istersen uğra.",
            ["meydan"] = "Sofra örtüsünü ütüledim bile. Sen gelmeden şenlik olmaz.",
            ["firin_kurabiye"] = "Kurabiye için hamur mayalandı evladım, elma bulursan haber ver.",
            ["firin_telefon"] = "Yusuf'un numarasını buldum, defterin arasındaymış. Uğrarsan anlatırım.",
            ["firin_yusuf"] = "Dükkânına uğradım ama yoktun. Annem selam söyledi, kurabiye bıraktım.",
            ["manav_sepet"] = "Senin tezgâhtan elma aşıran olmadı, ben baktım. Sepet işini konuşalım.",
            ["manav_okul"] = "Çocuklar meyve saatini bekliyor. Gelince bana bir uğra.",
            ["manav_terazi"] = "Teraziyi sildim, parlattım. Eksik kefeyi birlikte buluruz.",
        };

        /// <summary>En çok emek verilmiş açık dileğin sahibi yazar; oyuncu kaldığı yeri hatırlar. Eşitlikte yeni öykü öne geçer.</summary>
        public static (string Person, string Text) Write(GameSnapshot snapshot)
        {
            DreamView? next = snapshot.Dreams.Where(dream => dream.IsOpen)
                .OrderByDescending(dream => dream.Progress)
                .ThenByDescending(dream => dream.PlaceDreamId.Length > 0)
                .FirstOrDefault();
            return next == null ? (HostName, AllDone) : (next.PersonName, Get(next.Id));
        }

        public static string Get(string dreamId) => Notes.TryGetValue(dreamId, out string? note)
            ? note
            : throw new ArgumentException($"Dönüş notu yazılmamış dilek: {dreamId}", nameof(dreamId));
    }
}
