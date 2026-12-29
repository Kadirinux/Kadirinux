namespace Yawa.Feedback.Core
{
    public enum SoundCue
    {
        Tap,
        TabTap,
        Coins,
        CoinTick,
        Goods,
        Stamp,
        Paper,
        DoorBell,
        Follow,
        SmallLoss,
        BigLoss,
        Pencil,
        Reject,
        Seal,
        Fanfare,

        /// <summary>Müzik ve pazarlık için tek saz teli (La, 220 Hz); perdeyi çalan taraf değiştirir.</summary>
        SazString,

        /// <summary>Darbukanın pes vuruşu.</summary>
        DrumLow,

        /// <summary>Darbukanın tiz vuruşu.</summary>
        DrumHigh,

        /// <summary>Tam isabet: iki tel ve para çınlaması.</summary>
        Perfect,

        /// <summary>Bekçi düdüğü.</summary>
        Whistle,

        /// <summary>Dökülen çay ve bardak tıkırtısı.</summary>
        TeaSpill,

        /// <summary>İnen ya da kalkan kepenk.</summary>
        Shutter,
    }
}
