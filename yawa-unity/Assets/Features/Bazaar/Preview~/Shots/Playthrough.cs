using Yawa.Bazaar.Tests;

/// <summary>Yapay oyuncu, gördüğü anların karesini de çeker.</summary>
internal sealed class Playthrough : TouchPlayer
{
    private readonly string folder;
    private readonly string prefix;
    private int shot;

    public Playthrough(string folder, string? save, float height, string prefix, float aim = 0.93f, float spread = 0.03f, uint seed = 9) : base(save, height, aim, spread, seed)
    {
        this.folder = folder;
        this.prefix = prefix;
        Noticed = Shoot;
    }

    public void Shoot(string name)
    {
        Game.Paint();
        FrameFile.Write(Path.Combine(folder, $"{prefix}{shot++:00}-{name}.bin"), 360f, Height, Game.BackLayer, Game.FrontLayer, Game.DeskLayer, Game.TopLayer);
    }
}
