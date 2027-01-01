#nullable enable
using System.Collections.Generic;
using System.Linq;

namespace Yawa.Economy
{
    /// <summary>Oyuncu ve botların birlikte yaşadığı yerel pazar. Unity tarafının başlangıç noktasıdır.</summary>
    public sealed class SinglePlayerWorld
    {
        public const string PLAYER_ID = "player";

        // Botların zarları piyasanınkinden ayrı akar; tohum oyun durumundan türediği için
        // kayıttan dönünce aynı sonuç alınır.
        private const ulong BOT_SEED_SALT = 0xB07B07B07B07UL;

        private readonly IReadOnlyList<BotPersonality> personalities;

        private SinglePlayerWorld(EconomyEngine engine, IReadOnlyList<BotPersonality> personalities)
        {
            Engine = engine;
            this.personalities = personalities;
            foreach (Trader trader in engine.State.Traders)
            {
                trader.HasTown = trader.Id == PLAYER_ID;
            }
        }

        public EconomyEngine Engine { get; }

        public Trader Player => Engine.FindTrader(PLAYER_ID)!;

        public static SinglePlayerWorld CreateNew(string playerName, ulong seed, EconomyConfig? config = null)
        {
            var engine = new EconomyEngine(config ?? new EconomyConfig(), seed);
            CommandResult playerResult = engine.AddTrader(PLAYER_ID, playerName);
            if (!playerResult.IsSuccess)
            {
                throw new System.ArgumentException("Oyuncu adı geçersiz.", nameof(playerName));
            }

            foreach (BotPersonality personality in BotRoster.Default)
            {
                engine.AddTrader(personality.TraderId, personality.Name);
            }

            return new SinglePlayerWorld(engine, BotRoster.Default);
        }

        public static SinglePlayerWorld Load(EconomyState state, EconomyConfig? config = null)
        {
            var engine = new EconomyEngine(config ?? new EconomyConfig(), state);
            if (engine.FindTrader(PLAYER_ID) == null)
            {
                throw new System.ArgumentException("Kayıtta oyuncu yok.", nameof(state));
            }

            return new SinglePlayerWorld(engine, BotRoster.Default);
        }

        /// <summary>
        /// Oyuncu gelmeden pazarı ısıtır ve ona ucuz, parasının yettiği bir kelepir bırakır.
        /// </summary>
        public void OpenMarket(int hours)
        {
            for (int hour = 0; hour < hours; hour++)
            {
                AdvanceHour();
            }

            var botRandom = new DeterministicRandom(Engine.State.RandomState ^ BOT_SEED_SALT);
            _ = personalities.Any(personality => new BotTrader(Engine, personality, botRandom)
                .TryPostClearance(ProductIds.APPLE, Engine.Config.OpeningBargainQuantity));
        }

        /// <summary>Bir oyun saati: önce botlar davranır, sonra pazar ilerler.</summary>
        public void AdvanceHour()
        {
            var botRandom = new DeterministicRandom(Engine.State.RandomState ^ BOT_SEED_SALT);

            // Sıra her saat döner, böylece ucuz ilanı hep aynı bot kapmaz.
            int offset = Engine.State.Hour % personalities.Count;
            foreach (BotPersonality personality in personalities.Skip(offset).Concat(personalities.Take(offset)))
            {
                var bot = new BotTrader(Engine, personality, botRandom);
                bot.Answer();
                bot.Act();
            }

            Engine.AdvanceHour();
        }
    }
}
