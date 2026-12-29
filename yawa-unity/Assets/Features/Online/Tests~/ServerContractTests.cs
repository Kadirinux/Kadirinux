using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using NUnit.Framework;
using Yawa.Economy;

namespace Yawa.Online.Tests
{
    /// <summary>Sunucudaki SQL ile oyundaki C# birbirinden ayrışırsa burada kırılır.</summary>
    public sealed class ServerContractTests
    {
        private static readonly string Migrations = string.Concat(Directory
            .GetFiles(Path.Combine(GetFolder(), "../../../../supabase/migrations"), "*.sql")
            .OrderBy(path => path, StringComparer.Ordinal)
            .Select(File.ReadAllText));

        [Test]
        public void Should_UseTheSameBalanceNumbers_When_PlayingOnlineOrOffline()
        {
            var config = new EconomyConfig();
            var shared = new List<string>();
            foreach (PropertyInfo property in typeof(EconomyConfig).GetProperties().Where(property => property.CanWrite))
            {
                string key = Regex.Replace(property.Name, "(?<!^)([A-Z])", "_$1").ToLowerInvariant();
                Match row = Regex.Match(Migrations, $@"\('{key}', ([\d.]+)\)");
                if (row.Success)
                {
                    shared.Add(key);
                    Assert.That(Parse(row.Groups[1].Value), Is.EqualTo(Convert.ToDecimal(property.GetValue(config))), key);
                }
            }

            Assert.That(shared, Has.Count.GreaterThan(40));
        }

        [Test]
        public void Should_SellTheSameProducts_When_PlayingOnlineOrOffline()
        {
            foreach (ProductDefinition product in new EconomyConfig().Products)
            {
                string category = product.IsCollectible ? "collectible" : "basic";
                string expected = FormattableString.Invariant(
                    $"('{product.Id}', '{product.Name}', '{category}', {product.BasePrice}, {product.DailyCustomersPerTrader}, {product.DailyWholesaleQuota})");
                Assert.That(Migrations, Does.Contain(expected));
            }

            foreach (NewsTemplate news in NewsCatalog.Templates)
            {
                Assert.That(Migrations, Does.Contain($"'{news.Headline}'"));
            }
        }

        [Test]
        public void Should_ExplainEveryServerError()
        {
            string fallback = OnlineMessages.Describe("bilinmeyen");
            IEnumerable<string> errors = Regex.Matches(Migrations, @"yawa\.fail\('(\w+)'\)|'error', '(\w+)'|'(Invalid\w+)'")
                .SelectMany(match => match.Groups.Cast<Group>().Skip(1))
                .Where(group => group.Success)
                .Select(group => group.Value)
                .Append("NotOwner")
                .Append("CollectiblesClosed")
                .Distinct();
            foreach (string error in errors.Where(error => error != "InvalidRequest"))
            {
                Assert.That(OnlineMessages.Describe(error), Is.Not.EqualTo(fallback), error);
            }
        }

        private static decimal Parse(string text) => decimal.Parse(text, CultureInfo.InvariantCulture);

        private static string GetFolder([CallerFilePath] string path = "") => Path.GetDirectoryName(path)!;
    }
}
