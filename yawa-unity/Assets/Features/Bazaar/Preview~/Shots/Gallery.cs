using Yawa.Bazaar.Core;
using Yawa.Companions.Core;

/// <summary>Bütün eşya, müşteri ve semt çizimleri tek bakışta.</summary>
internal static class Gallery
{
    public static void Write(string folder)
    {
        var p = new Painter { PixelSize = 0.5f };
        p.RoundRect(0, 0, 900, 700, 0).Fill(Paint.Paper);
        int i = 0;
        foreach (Good g in Catalog.AllGoods) { Wares.Draw(p, g.Id, 70 + (i % 9 * 95), 70, 84); i++; }
        i = 0;
        foreach (Treasure t in Catalog.AllTreasures) { Wares.Draw(p, t.Id, 70 + (i % 9 * 95), 190, 84); i++; }
        i = 0;
        foreach (Charm c in Catalog.AllCharms) { Wares.Draw(p, c.Id, 70 + (i % 9 * 95), 310, 84); i++; }
        Lettering.Sign.DrawBold(p, "TEZGÂHI AÇ", 200, 440, 50, Paint.White, Paint.Line);
        Lettering.Sign.DrawBold(p, "128 Ğğİıiş", 600, 440, 50, Paint.Turmeric, Paint.Line);
        Lettering.Talk.Draw(p, "Karabaş dürüsttür: terlemeye başladıysa sınıra geldin. ĞğÜüŞşİıÖöÇç", 30, 500, 22, Paint.Line);
        FrameFile.Write(Path.Combine(folder, "g1.bin"), 900, 540, p);

        var q = new Painter { PixelSize = 0.5f };
        q.RoundRect(0, 0, 1000, 760, 0).Fill(Paint.Paper);
        for (int k = 0; k < 8; k++)
            for (int row = 0; row < 1; row++)
                DrawCustomer(q, k, 130 + (k % 4 * 245), 350 + (k / 4 * 370), k % 2 == 0 ? 0f : 0.9f);
        FrameFile.Write(Path.Combine(folder, "g2.bin"), 1000, 760, q);
        foreach (StreetId s in Enum.GetValues<StreetId>())
        {
            var b = new Painter { PixelSize = 0.5f };
            Backdrop.Draw(b, s, 780, 440);
            Console.WriteLine($"{s} {b.VertexCount}");
            FrameFile.Write(Path.Combine(folder, $"b{(int)s}.bin"), 360, 780, b);
        }
    }

    private static void DrawCustomer(Painter p, int k, float x, float y, float tension)
    {
        CustomerArtist artist = k == 7 ? CustomerArtist.CreateThief() : CustomerArtist.Create((CustomerKind)k);
        var motion = new CompanionAnimator(CharacterDefinition.Extra(1f, 1f, Reaction.Think));
        for (int f = 0; f < 20; f++) motion.Update(0.03f);
        artist.ApplyTell(motion.Pose, Temper.Get((CustomerKind)(k % 7)).Read(tension));
        p.Push().Move(x, y);
        artist.Draw(p, motion, false);
        p.Pop();
    }
}
