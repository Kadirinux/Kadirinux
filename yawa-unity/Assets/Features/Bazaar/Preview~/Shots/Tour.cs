using Yawa.Bazaar.Core;

/// <summary>Denetlenecek oyunlar: ilk açılış, ileri bir sezon, kaybeden bir oyuncu ve yarış.</summary>
internal static class Tour
{
    public static void Run(string folder, string which, float height)
    {
        Playthrough play;
        switch (which)
        {
            case "ilk":
                play = new Playthrough(folder, null, height, "a");
                play.Shoot("acilis");
                play.PlayUntil(() => play.Game.Scene is ResultScene);
                play.Run(1.4f);
                play.Shoot("bitti");
                break;
            case "kayip":
                play = new Playthrough(folder, new Profile { HasSeenTutorial = true }.Write(), height, "k", 0.62f, 0.05f);
                play.PlayUntil(() => play.Game.Scene is ResultScene);
                play.Run(1.4f);
                play.Shoot("bitti");
                break;
            case "ileri":
                play = new Playthrough(folder, CreateLateSave(), height, "b", 0.97f, 0.12f);
                play.Shoot("acilis");
                play.TapOn("choice2", 1f);
                play.Shoot("vitrin");
                play.TapOn("back", 1f);
                play.TapOn("choice3", 1f);
                play.Shoot("defter");
                play.TapOn("back", 1f);
                play.PlayUntil(() => play.Game.Scene is ResultScene);
                play.Run(1.4f);
                play.Shoot("bitti");
                break;
            default:
                throw new ArgumentException($"Tanınmayan oyun: {which}");
        }

        Console.WriteLine($"{which}: en çok köşe {play.MostVertices}, para {play.Game.Stage.ShownMoney}");
    }

    private static string CreateLateSave()
    {
        var profile = new Profile { HasSeenTutorial = true, SeasonNumber = 2, BestEarned = 900 };
        profile.Album.UnionWith(new[] { TreasureId.Saz, TreasureId.MagicLamp, TreasureId.OldMap });
        foreach (CustomerKind kind in new[] { CustomerKind.Dog, CustomerKind.Goat, CustomerKind.Cat, CustomerKind.Dog, CustomerKind.Goat, CustomerKind.Cat }) profile.Meet(kind);
        profile.Unfinished = new SeasonSave(2, 5, 760, GoodId.Gold, GoodId.Car, 640, 700, 4242u, new[] { new StallItem(GoodId.Computer, 58) },
            new[] { CharmId.Scales, CharmId.GoldTooth, CharmId.WideAwning }, profile.Album.ToArray());
        return profile.Write();
    }
}
