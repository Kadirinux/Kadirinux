#nullable enable
using System.Collections.Generic;
using System.Linq;

namespace Yawa.Economy
{
    /// <summary>
    /// Haberin yolu: söylenti çıkar, bir gün sonra ya olay olur ya da neden boşa çıktığı anlatılır.
    /// Olay kendiliğinden gelseydi oyuncu hazırlanamazdı ve haber okumak kazandırmazdı.
    /// </summary>
    public sealed partial class EconomyEngine
    {
        /// <summary>
        /// Haberlerin ve söylentilerin birlikte beklettiği yön. Söylenti, söyleyenin güvenilirliği kadar sayılır.
        /// </summary>
        public decimal GetExpectedFactor(string productId)
        {
            decimal factor = GetNewsFactor(productId);
            decimal averageImpact = (Config.MinNewsImpact + Config.MaxNewsImpact) / 2m;
            foreach (Rumor rumor in State.Rumors.Where(rumor => rumor.ProductId == productId))
            {
                factor += GetPriceDirection(rumor.Kind) * averageImpact * rumor.Reliability;
            }

            return Clamp(factor, Config.MinNewsFactor, Config.MaxNewsFactor);
        }

        private void SpreadRumorIfDue()
        {
            if (State.Hour % Config.NewsIntervalHours != 0)
            {
                return;
            }

            // Aynı mal için iki söz birden dolaşmaz; oyuncu hangisine bakacağını bilemezdi.
            List<NewsTemplate> candidates = NewsCatalog.Templates
                .Where(template => template.ProductId == null || !IsTalkedAbout(template.ProductId))
                .ToList();
            NewsTemplate picked = candidates[random.NextInt(candidates.Count)];
            if (picked.ProductId == null)
            {
                Publish(picked.Headline, null, NewsKind.Neutral, 0m);
                return;
            }

            bool isExpert = random.Chance(Config.ExpertRumorShare) || AreRumorsTrusted();
            var rumor = new Rumor
            {
                Id = CreateId("rumor"),
                ProductId = picked.ProductId,
                Kind = picked.Kind,
                SourceName = isExpert ? NewsCatalog.GetExpert(picked.ProductId) : "",
                Reliability = isExpert ? Config.ExpertReliability : Config.GossipReliability,
                StartHour = State.Hour,
                DueHour = State.Hour + Config.RumorLeadHours,
            };
            State.Rumors.Add(rumor);
            Emit(EconomyEventType.RumorHeard, null, rumor.ProductId, subjectId: rumor.Id);
        }

        private void ResolveRumors()
        {
            State.News.RemoveAll(news => !IsActive(news));
            foreach (Rumor rumor in State.Rumors.Where(rumor => rumor.DueHour <= State.Hour).ToList())
            {
                State.Rumors.Remove(rumor);
                NewsTemplate template = NewsCatalog.Find(rumor.ProductId, rumor.Kind);
                if (random.Chance(rumor.Reliability))
                {
                    decimal impact = decimal.Round(random.NextBetween(Config.MinNewsImpact, Config.MaxNewsImpact), 2);
                    Publish(template.Headline, rumor.ProductId, rumor.Kind, impact);
                }
                else
                {
                    Publish(template.FalseAlarm, rumor.ProductId, NewsKind.Neutral, 0m);
                }
            }
        }

        private void Publish(string headline, string? productId, NewsKind kind, decimal impact)
        {
            var published = new NewsItem
            {
                Id = CreateId("news"),
                Headline = headline,
                ProductId = productId,
                Kind = kind,
                Impact = impact,
                StartHour = State.Hour,
            };
            State.News.Add(published);
            Emit(EconomyEventType.NewsPublished, null, productId, subjectId: published.Id);
        }

        private bool IsTalkedAbout(string productId) =>
            State.Rumors.Exists(rumor => rumor.ProductId == productId)
            || State.News.Exists(news => news.ProductId == productId && news.Kind != NewsKind.Neutral && IsActive(news));
    }
}
