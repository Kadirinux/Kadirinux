using System.Collections.Generic;
using static Yawa.Companions.Core.Channel;

namespace Yawa.Companions.Core
{
    public enum Reaction
    {
        Appear, Leave, Greet, Poke, Buy, Sell, ListItem, Wave, Followed, Shrug, Loss, Tax, Reject, Brand,
        NewsUp, NewsDown, Offer, SeasonEnd, Sleep, WakeUp, PointUp, PointDown, Think,
        FidgetCheeks, FidgetFeathers, FidgetGlasses, FidgetCoin
    }

    /// <summary>
    /// Bütün tepkiler. Ortak kurgu: çok kısa hazırlık (en çok 0,1 sn, dokunuşa gecikmesiz cevap
    /// hissi için), güçlü bir ana poz, sonra yavaş toparlanma.
    /// </summary>
    public static class ClipLibrary
    {
        private static readonly Dictionary<Reaction, Clip> Clips = Build();

        public static Clip Get(Reaction reaction) => Clips[reaction];

        private static Dictionary<Reaction, Clip> Build()
        {
            var clips = new Dictionary<Reaction, Clip>();

            clips[Reaction.Appear] = new Clip("Appear", 0.95f)
                .Keys(Y, 0f, 330f, 0.26f, -46f, 0.42f, 0f, 0.54f, -10f, 0.64f, 0f)
                .Keys(Squash, 0f, -0.18f, 0.28f, -0.08f, 0.42f, 0f, 0.48f, 0.2f, 0.62f, -0.06f, 0.78f, 0f)
                .Keys(EyeOpen, 0f, 0.1f, 0.3f, 1.25f, 0.8f, 1f)
                .Keys(Smile, 0f, 0.4f, 0.4f, 1f, 0.95f, 0.8f)
                .Keys(LeftHandX, 0f, -0.9f, 0.3f, -1.4f, 0.7f, -1.02f)
                .Keys(LeftHandY, 0f, 0.3f, 0.3f, 0.75f, 0.7f, 0.2f)
                .Keys(RightHandX, 0f, 0.9f, 0.3f, 1.4f, 0.7f, 1.02f)
                .Keys(RightHandY, 0f, 0.3f, 0.3f, 0.75f, 0.7f, 0.2f);

            clips[Reaction.Leave] = new Clip("Leave", 0.42f)
                .Keys(Y, 0f, 0f, 0.12f, -18f, 0.42f, 340f)
                .Keys(Squash, 0f, 0f, 0.07f, 0.1f, 0.2f, -0.12f)
                .Hold(Smile, 0.5f);

            clips[Reaction.Greet] = new Clip("Greet", 1.9f)
                .Keys(RightHandX, 0f, 1.02f, 0.18f, 1.25f, 0.34f, 1.48f, 0.52f, 1.15f, 0.7f, 1.48f, 0.88f, 1.15f,
                    1.06f, 1.45f, 1.5f, 1.2f, 1.9f, 1.02f)
                .Keys(RightHandY, 0f, 0.2f, 0.22f, 0.98f, 1.3f, 0.95f, 1.9f, 0.2f)
                .Keys(HeadTilt, 0f, 0f, 0.3f, 0.14f, 1.3f, 0.12f, 1.9f, 0f)
                .Keys(EyeHappy, 0f, 0f, 0.24f, 1f, 1.1f, 1f, 1.3f, 0f)
                .Keys(Smile, 0f, 0.5f, 0.2f, 1f, 1.6f, 1f, 1.9f, 0.5f)
                .Keys(BrowRaise, 0f, 0f, 0.2f, 0.8f, 1.5f, 0.5f, 1.9f, 0f)
                .Keys(Y, 0f, 0f, 0.1f, 0f, 0.22f, -20f, 0.36f, 0f)
                .Keys(Squash, 0f, 0f, 0.07f, 0.09f, 0.2f, -0.07f, 0.38f, 0.08f, 0.52f, 0f)
                .Keys(Ears, 0f, 0f, 0.25f, 1f, 1.9f, 0f);

            // Oyuncu karaktere dokunduğunda: gıdıklanma.
            clips[Reaction.Poke] = new Clip("Poke", 0.85f)
                .Keys(Squash, 0f, 0f, 0.06f, 0.24f, 0.2f, -0.12f, 0.34f, 0.08f, 0.5f, -0.03f, 0.65f, 0f)
                .Keys(EyeHappy, 0f, 0f, 0.06f, 1f, 0.6f, 1f, 0.75f, 0f)
                .Keys(Mouth, 0f, 0f, 0.1f, 0.7f, 0.5f, 0.5f, 0.8f, 0f)
                .Keys(Smile, 0f, 0.6f, 0.1f, 1f, 0.85f, 0.6f)
                .Keys(Lean, 0f, 0f, 0.1f, 0.06f, 0.25f, -0.06f, 0.4f, 0.04f, 0.6f, 0f)
                .Keys(Blush, 0f, 0f, 0.15f, 1f, 0.85f, 0.2f);

            clips[Reaction.Buy] = new Clip("Buy", 2.1f)
                .Keys(Y, 0f, 0f, 0.09f, 0f, 0.27f, -84f, 0.47f, 0f, 0.58f, 0f, 0.7f, -26f, 0.84f, 0f)
                .Keys(Squash, 0f, 0f, 0.09f, 0.22f, 0.22f, -0.15f, 0.38f, -0.05f, 0.5f, 0.2f, 0.64f, -0.07f, 0.88f, 0.09f, 1.02f, 0f)
                .Keys(LeftHandX, 0f, -0.9f, 0.09f, -0.8f, 0.26f, -1.35f, 1.1f, -1.3f, 1.5f, -0.45f, 2.1f, -0.7f)
                .Keys(LeftHandY, 0f, 0.2f, 0.09f, 0.12f, 0.26f, 1.02f, 1f, 0.95f, 1.45f, 0.4f, 2.1f, 0.3f)
                .Keys(RightHandX, 0f, 0.9f, 0.09f, 0.8f, 0.26f, 1.35f, 1.1f, 1.3f, 1.5f, 0.45f, 2.1f, 0.7f)
                .Keys(RightHandY, 0f, 0.2f, 0.09f, 0.12f, 0.26f, 1.02f, 1f, 0.95f, 1.45f, 0.4f, 2.1f, 0.3f)
                .Keys(EyeCoin, 0f, 0f, 0.12f, 1f, 1.05f, 1f, 1.15f, 0f)
                .Keys(EyeOpen, 0f, 1f, 0.15f, 1.3f, 1f, 1.2f, 2f, 1f)
                .Keys(EyeHappy, 0f, 0f, 1.12f, 0f, 1.25f, 1f, 1.9f, 1f, 2.05f, 0f)
                .Keys(Mouth, 0f, 0f, 0.15f, 0.95f, 0.95f, 0.75f, 1.25f, 0f)
                .Hold(Smile, 1f)
                .Keys(BrowRaise, 0f, 0f, 0.15f, 1f, 1.2f, 0.6f, 2.1f, 0.2f)
                .Keys(Cheeks, 0f, 0f, 1.05f, 0f, 1.25f, 1f, 1.9f, 0.8f, 2.1f, 0f)
                .Keys(Ears, 0f, 0f, 0.2f, 1f, 1.4f, 0.6f, 2.1f, 0f)
                .Keys(Tail, 0f, 0f, 0.3f, 1f, 2.1f, 0.3f)
                .Effect(0.2f, EffectKind.Coins);

            clips[Reaction.Sell] = new Clip("Sell", 2f)
                .Keys(RightHandX, 0f, 1.02f, 0.1f, 0.6f, 0.24f, 0.95f, 1.3f, 0.95f, 2f, 1.02f)
                .Keys(RightHandY, 0f, 0.2f, 0.1f, 0.15f, 0.24f, 1.12f, 0.4f, 1.02f, 0.56f, 1.14f, 0.72f, 1.02f, 1.2f, 1.06f, 2f, 0.2f)
                .Keys(LeftHandX, 0f, -1.02f, 0.24f, -0.82f, 1.4f, -0.82f, 2f, -1.02f)
                .Keys(LeftHandY, 0f, 0.2f, 0.24f, 0.3f, 1.4f, 0.3f, 2f, 0.2f)
                .Keys(Lean, 0f, 0f, 0.1f, -0.06f, 0.26f, 0.09f, 1.2f, 0.05f, 2f, 0f)
                .Keys(Y, 0f, 0f, 0.1f, 0f, 0.25f, -34f, 0.42f, 0f)
                .Keys(Squash, 0f, 0f, 0.09f, 0.14f, 0.24f, -0.1f, 0.44f, 0.12f, 0.6f, 0f)
                .Keys(Smile, 0f, 0.5f, 0.2f, 1f, 2f, 0.7f)
                .Keys(Mouth, 0f, 0f, 0.2f, 0.6f, 0.9f, 0.3f, 1.3f, 0f)
                .Keys(EyeHappy, 0f, 0f, 0.45f, 0f, 0.58f, 1f, 1.5f, 1f, 1.65f, 0f)
                .Keys(BrowRaise, 0f, 0f, 0.2f, 0.9f, 2f, 0f)
                .Keys(Tail, 0f, 0f, 0.3f, 0.8f, 2f, 0f)
                .Effect(0.22f, EffectKind.Coins);

            clips[Reaction.ListItem] = new Clip("ListItem", 1.7f)
                .Keys(RightHandX, 0f, 1.02f, 0.2f, 1.55f, 1.1f, 1.5f, 1.7f, 1.02f)
                .Keys(RightHandY, 0f, 0.2f, 0.2f, 0.55f, 0.34f, 0.46f, 1.1f, 0.5f, 1.7f, 0.2f)
                .Keys(HeadTilt, 0f, 0f, 0.25f, 0.12f, 1.1f, 0.1f, 1.7f, 0f)
                .Keys(Yaw, 0f, 0f, 0.2f, 0.7f, 1.1f, 0.6f, 1.7f, 0f)
                .Keys(GazeX, 0f, 0f, 0.15f, 1f, 1f, 0.8f, 1.4f, 0f)
                .Keys(BrowRaise, 0f, 0f, 0.25f, 0.8f, 1.3f, 0.3f, 1.7f, 0f)
                .Keys(Smile, 0f, 0.5f, 0.3f, 0.9f, 1.7f, 0.5f)
                .Effect(0.3f, EffectKind.Smoke);

            clips[Reaction.Wave] = new Clip("Wave", 1.4f)
                .Keys(RightHandX, 0f, 1.02f, 0.2f, 1.42f, 0.38f, 1.12f, 0.56f, 1.42f, 0.74f, 1.12f, 1f, 1.3f, 1.4f, 1.02f)
                .Keys(RightHandY, 0f, 0.2f, 0.2f, 0.95f, 0.9f, 0.92f, 1.4f, 0.2f)
                .Keys(HeadTilt, 0f, 0f, 0.25f, -0.1f, 1f, -0.08f, 1.4f, 0f)
                .Keys(Smile, 0f, 0.5f, 0.2f, 1f, 1.4f, 0.6f);

            clips[Reaction.Followed] = new Clip("Followed", 2.4f)
                .Keys(EyeOpen, 0f, 1f, 0.1f, 1.4f, 0.7f, 1.3f, 0.9f, 1f)
                .Keys(EyeHappy, 0f, 0f, 0.85f, 0f, 1f, 1f, 2f, 1f, 2.15f, 0f)
                .Keys(BrowRaise, 0f, 0f, 0.1f, 1.2f, 0.8f, 0.8f, 2.4f, 0.1f)
                .Keys(Mouth, 0f, 0f, 0.12f, 0.55f, 0.7f, 0.5f, 0.95f, 0f)
                .Keys(MouthWide, 0f, 0f, 0.12f, -0.7f, 0.7f, -0.7f, 0.95f, 0f)
                .Keys(Smile, 0f, 0.4f, 0.6f, 0.4f, 0.95f, 1f, 2.4f, 0.6f)
                .Keys(LeftHandX, 0f, -1.02f, 0.75f, -1.02f, 1f, -0.28f, 2f, -0.25f, 2.4f, -1.02f)
                .Keys(LeftHandY, 0f, 0.2f, 0.75f, 0.2f, 1f, 0.5f, 2f, 0.5f, 2.4f, 0.2f)
                .Keys(RightHandX, 0f, 1.02f, 0.75f, 1.02f, 1f, 0.28f, 2f, 0.25f, 2.4f, 1.02f)
                .Keys(RightHandY, 0f, 0.2f, 0.75f, 0.2f, 1f, 0.5f, 2f, 0.5f, 2.4f, 0.2f)
                .Keys(Y, 0f, 0f, 0.1f, -22f, 0.24f, 0f)
                .Keys(Squash, 0f, 0f, 0.1f, -0.1f, 0.26f, 0.1f, 0.42f, 0f)
                .Keys(HeadTilt, 0f, 0f, 0.8f, 0f, 1.1f, 0.16f, 1.6f, -0.1f, 2.1f, 0.08f, 2.4f, 0f)
                .Keys(Blush, 0f, 0f, 0.8f, 0f, 1.1f, 1f, 2.4f, 0.3f)
                .Keys(Ears, 0f, 0f, 0.1f, 1.2f, 1f, 0.5f, 2.4f, 0f)
                .Keys(Tail, 0f, 0f, 0.8f, 0.2f, 1.2f, 1f, 2.4f, 0.2f)
                .Effect(0.06f, EffectKind.FollowerBadge)
                .Effect(1f, EffectKind.Hearts);

            // Önce kısa şok, sonra çöküş, en sonda toparlanıp teselli.
            clips[Reaction.Loss] = new Clip("Loss", 3f)
                .Keys(Shake, 0f, 0f, 0.05f, 1f, 0.35f, 0.5f, 0.55f, 0f)
                .Keys(Squash, 0f, 0f, 0.06f, 0.18f, 0.3f, -0.03f, 0.7f, 0.13f, 2.1f, 0.12f, 2.5f, 0f)
                .Keys(HeadY, 0f, 0f, 0.5f, 0f, 0.9f, 12f, 2.1f, 12f, 2.5f, 0f)
                .Keys(HeadTilt, 0f, 0f, 0.06f, -0.12f, 0.6f, -0.05f, 0.9f, 0.14f, 1.4f, -0.1f, 1.9f, 0.08f, 2.5f, 0f)
                .Keys(EyeOpen, 0f, 1f, 0.06f, 1.4f, 0.5f, 1.3f, 0.85f, 0.5f, 2f, 0.55f, 2.4f, 1f)
                .Keys(BrowRaise, 0f, 0f, 0.06f, 1.2f, 0.8f, 0.5f, 2.4f, 0.3f)
                .Keys(BrowAngle, 0f, 0f, 0.1f, -0.9f, 2.2f, -1f, 2.7f, -0.2f)
                .Keys(Smile, 0f, 0f, 0.08f, -0.9f, 2.1f, -0.8f, 2.6f, 0.4f)
                .Keys(Mouth, 0f, 0f, 0.08f, 0.8f, 0.5f, 0.6f, 0.8f, 0f)
                .Keys(LeftHandX, 0f, -1.02f, 0.14f, -0.72f, 1.9f, -0.72f, 2.4f, -1.02f)
                .Keys(LeftHandY, 0f, 0.2f, 0.14f, 0.86f, 0.9f, 0.8f, 1.9f, 0.78f, 2.4f, 0.2f)
                .Keys(RightHandX, 0f, 1.02f, 0.14f, 0.72f, 1.9f, 0.72f, 2.4f, 1.02f)
                .Keys(RightHandY, 0f, 0.2f, 0.14f, 0.86f, 0.9f, 0.8f, 1.9f, 0.78f, 2.4f, 0.2f)
                .Keys(Ears, 0f, 0f, 0.1f, 0.8f, 0.6f, -1f, 2.2f, -1f, 2.8f, 0f)
                .Keys(GazeY, 0f, 0f, 0.8f, 0.7f, 2f, 0.7f, 2.4f, 0f)
                .Keys(Tuck, 0f, 0f, 0.1f, 0.75f, 0.5f, 0.2f, 0.9f, 0.45f, 2.1f, 0.4f, 2.6f, 0f)
                .Effect(0.05f, EffectKind.CoinsLost)
                .Effect(0.9f, EffectKind.Sweat);

            // Küçük zararda omuz silkme; abartılı üzüntü oyuncuyu gereksiz yere cezalandırır.
            clips[Reaction.Shrug] = new Clip("Shrug", 1.8f)
                .Keys(LeftHandX, 0f, -1.02f, 0.25f, -1.35f, 1f, -1.33f, 1.8f, -1.02f)
                .Keys(LeftHandY, 0f, 0.2f, 0.25f, 0.46f, 1f, 0.44f, 1.8f, 0.2f)
                .Keys(RightHandX, 0f, 1.02f, 0.25f, 1.35f, 1f, 1.33f, 1.8f, 1.02f)
                .Keys(RightHandY, 0f, 0.2f, 0.25f, 0.46f, 1f, 0.44f, 1.8f, 0.2f)
                .Keys(HeadY, 0f, 0f, 0.25f, 9f, 1f, 8f, 1.4f, 0f)
                .Keys(HeadTilt, 0f, 0f, 0.3f, 0.15f, 1.1f, 0.12f, 1.8f, 0f)
                .Keys(BrowRaise, 0f, 0f, 0.25f, 0.9f, 1.1f, 0.7f, 1.8f, 0f)
                .Keys(BrowAngle, 0f, 0f, 0.25f, -0.7f, 1.2f, -0.6f, 1.8f, 0f)
                .Keys(EyeOpen, 0f, 1f, 0.3f, 0.7f, 1.2f, 0.7f, 1.8f, 1f)
                .Keys(Smile, 0f, 0.2f, 0.25f, -0.35f, 1.1f, -0.25f, 1.8f, 0.3f)
                .Keys(Ears, 0f, 0f, 0.3f, -0.6f, 1.2f, -0.5f, 1.8f, 0f);

            clips[Reaction.Sleep] = new Clip("Sleep", 3.6f, true)
                .Hold(EyeOpen, 0f).Hold(Smile, 0.3f).Hold(Ears, -0.7f)
                .Keys(HeadY, 0f, 14f, 1.8f, 20f, 3.6f, 14f)
                .Keys(HeadTilt, 0f, 0.16f, 1.8f, 0.2f, 3.6f, 0.16f)
                .Keys(Squash, 0f, 0.05f, 1.8f, 0.095f, 3.6f, 0.05f)
                .Keys(Mouth, 0f, 0f, 1.5f, 0.16f, 2.6f, 0.12f, 3.4f, 0f)
                .Hold(MouthWide, -0.6f);

            clips[Reaction.WakeUp] = new Clip("WakeUp", 0.9f)
                .Keys(Y, 0f, 0f, 0.1f, -30f, 0.26f, 0f)
                .Keys(Squash, 0f, 0.05f, 0.1f, -0.13f, 0.28f, 0.14f, 0.45f, 0f)
                .Keys(EyeOpen, 0f, 0f, 0.08f, 1.4f, 0.6f, 1.2f, 0.9f, 1f)
                .Keys(BrowRaise, 0f, 0f, 0.08f, 1.2f, 0.9f, 0f)
                .Keys(Ears, 0f, -0.7f, 0.1f, 1.2f, 0.9f, 0f)
                .Hold(Smile, 0.2f)
                .Effect(0.02f, EffectKind.Alert);

            // Vergi: gönülsüzce keseye uzanıp homurdanma.
            clips[Reaction.Tax] = new Clip("Tax", 2.4f)
                .Keys(EyeOpen, 0f, 1f, 0.25f, 0.5f, 2f, 0.55f, 2.4f, 1f)
                .Keys(Squint, 0f, 0f, 0.25f, 0.6f, 2f, 0.6f, 2.4f, 0f)
                .Keys(BrowAngle, 0f, 0f, 0.2f, 0.9f, 2f, 0.8f, 2.4f, 0f)
                .Keys(Smile, 0f, 0f, 0.2f, -0.6f, 2f, -0.5f, 2.4f, 0.2f)
                .Keys(Mouth, 0f, 0f, 1.1f, 0f, 1.2f, 0.25f, 1.3f, 0f, 1.42f, 0.25f, 1.55f, 0f)
                .Keys(GazeX, 0f, 0f, 0.2f, -0.9f, 1.1f, -0.8f, 1.3f, 0.7f, 2f, 0.6f, 2.4f, 0f)
                .Keys(HeadTilt, 0f, 0f, 0.3f, -0.1f, 1.6f, -0.1f, 2.4f, 0f)
                .Keys(RightHandX, 0f, 1.02f, 0.3f, 0.35f, 0.7f, 0.35f, 0.95f, 1.5f, 1.6f, 1.5f, 2.2f, 1.02f)
                .Keys(RightHandY, 0f, 0.2f, 0.3f, 0.3f, 0.7f, 0.3f, 0.95f, 0.5f, 1.6f, 0.46f, 2.2f, 0.2f)
                .Keys(Prop, 0f, 0f, 0.68f, 0f, 0.72f, 1f, 1.62f, 1f, 1.72f, 0f)
                .Keys(Squash, 0f, 0f, 0.3f, 0.05f, 2f, 0.06f, 2.4f, 0f)
                .Keys(Ears, 0f, 0f, 0.3f, -0.6f, 2f, -0.5f, 2.4f, 0f)
                .Effect(1.1f, EffectKind.Smoke);

            clips[Reaction.Reject] = new Clip("Reject", 1.4f)
                .Keys(HeadX, 0f, 0f, 0.1f, -11f, 0.24f, 11f, 0.38f, -9f, 0.52f, 8f, 0.68f, 0f)
                .Keys(Yaw, 0f, 0f, 0.1f, -0.6f, 0.24f, 0.6f, 0.38f, -0.5f, 0.52f, 0.4f, 0.68f, 0f)
                .Keys(LeftHandX, 0f, -1.02f, 0.18f, -0.35f, 0.9f, -0.35f, 1.4f, -1.02f)
                .Keys(LeftHandY, 0f, 0.2f, 0.18f, 0.42f, 0.9f, 0.42f, 1.4f, 0.2f)
                .Keys(RightHandX, 0f, 1.02f, 0.18f, 0.35f, 0.9f, 0.35f, 1.4f, 1.02f)
                .Keys(RightHandY, 0f, 0.2f, 0.18f, 0.34f, 0.9f, 0.34f, 1.4f, 0.2f)
                .Keys(BrowAngle, 0f, 0f, 0.12f, -0.5f, 1f, -0.5f, 1.4f, 0f)
                .Keys(BrowRaise, 0f, 0f, 0.12f, 0.5f, 1.4f, 0f)
                .Keys(Smile, 0f, 0f, 0.1f, -0.4f, 1f, -0.2f, 1.4f, 0.3f)
                .Effect(0.05f, EffectKind.Alert);

            clips[Reaction.Brand] = new Clip("Brand", 3f)
                .Keys(Y, 0f, 0f, 0.1f, 0f, 0.3f, -110f, 0.55f, 0f, 1.1f, 0f, 1.24f, -44f, 1.4f, 0f, 1.55f, -30f, 1.7f, 0f)
                .Keys(Squash, 0f, 0f, 0.1f, 0.26f, 0.24f, -0.18f, 0.45f, -0.04f, 0.58f, 0.24f, 0.74f, -0.08f, 0.9f, 0f,
                    1.42f, 0.12f, 1.55f, -0.05f, 1.72f, 0.1f, 1.9f, 0f)
                .Keys(LeftHandX, 0f, -1.02f, 0.28f, -1.3f, 2.3f, -1.35f, 3f, -1.02f)
                .Keys(LeftHandY, 0f, 0.2f, 0.28f, 1.12f, 0.7f, 0.9f, 1.25f, 1.12f, 1.9f, 0.95f, 2.3f, 0.9f, 3f, 0.2f)
                .Keys(RightHandX, 0f, 1.02f, 0.28f, 1.3f, 2.3f, 1.35f, 3f, 1.02f)
                .Keys(RightHandY, 0f, 0.2f, 0.28f, 1.12f, 0.7f, 0.9f, 1.25f, 1.12f, 1.9f, 0.95f, 2.3f, 0.9f, 3f, 0.2f)
                .Keys(EyeHappy, 0f, 0f, 0.2f, 1f, 2.4f, 1f, 2.6f, 0f)
                .Keys(Mouth, 0f, 0f, 0.15f, 1f, 1.7f, 0.8f, 2.3f, 0f)
                .Hold(Smile, 1f)
                .Keys(Blush, 0f, 0f, 0.3f, 0.8f, 3f, 0.2f)
                .Keys(Ears, 0f, 0f, 0.2f, 1f, 3f, 0f)
                .Keys(Tail, 0f, 0f, 0.3f, 1f, 3f, 0.2f)
                .Effect(0.25f, EffectKind.Confetti)
                .Effect(1.2f, EffectKind.Confetti);

            clips[Reaction.NewsUp] = new Clip("NewsUp", 2.2f)
                .Keys(RightHandX, 0f, 1.02f, 0.16f, 1.3f, 1.6f, 1.25f, 2.2f, 1.02f)
                .Keys(RightHandY, 0f, 0.2f, 0.16f, 1.05f, 0.4f, 0.92f, 0.62f, 1.08f, 0.84f, 0.92f, 1.6f, 1f, 2.2f, 0.2f)
                .Keys(Prop, 0f, 1f, 1.95f, 1f, 2.05f, 0f)
                .Keys(Y, 0f, 0f, 0.08f, 0f, 0.2f, -40f, 0.36f, 0f, 0.5f, -16f, 0.62f, 0f)
                .Keys(Squash, 0f, 0f, 0.08f, 0.14f, 0.2f, -0.1f, 0.38f, 0.12f, 0.56f, 0f)
                .Keys(EyeOpen, 0f, 1f, 0.12f, 1.35f, 1.4f, 1.15f, 2.2f, 1f)
                .Keys(BrowRaise, 0f, 0f, 0.12f, 1f, 1.6f, 0.6f, 2.2f, 0f)
                .Keys(Mouth, 0f, 0f, 0.12f, 0.8f, 0.9f, 0.4f, 1.4f, 0f)
                .Hold(Smile, 0.9f)
                .Keys(Ears, 0f, 0f, 0.15f, 1f, 2.2f, 0f)
                .Effect(0.1f, EffectKind.Paper);

            clips[Reaction.NewsDown] = new Clip("NewsDown", 2.4f)
                .Keys(RightHandX, 0f, 1.02f, 0.2f, 0.55f, 1.7f, 0.55f, 2.4f, 1.02f)
                .Keys(RightHandY, 0f, 0.2f, 0.2f, 0.5f, 1.7f, 0.48f, 2.4f, 0.2f)
                .Keys(Prop, 0f, 1f, 2.1f, 1f, 2.2f, 0f)
                .Keys(LeftHandX, 0f, -1.02f, 0.5f, -1.02f, 0.75f, -0.6f, 1.8f, -0.6f, 2.4f, -1.02f)
                .Keys(LeftHandY, 0f, 0.2f, 0.5f, 0.2f, 0.75f, 0.84f, 1.8f, 0.82f, 2.4f, 0.2f)
                .Keys(GazeX, 0f, 0f, 0.2f, 0.7f, 0.6f, 0.7f, 0.75f, 0f, 2.4f, 0f)
                .Keys(GazeY, 0f, 0f, 0.2f, 0.8f, 0.6f, 0.8f, 0.75f, 0f, 2.4f, 0f)
                .Keys(EyeOpen, 0f, 1f, 0.6f, 0.9f, 0.75f, 1.4f, 1.8f, 1.2f, 2.4f, 1f)
                .Keys(BrowRaise, 0f, 0f, 0.7f, 1.1f, 2.4f, 0.2f)
                .Keys(BrowAngle, 0f, 0f, 0.7f, -0.8f, 1.9f, -0.7f, 2.4f, 0f)
                .Keys(Smile, 0f, 0f, 0.6f, -0.6f, 1.9f, -0.5f, 2.4f, 0.2f)
                .Keys(Ears, 0f, 0f, 0.7f, -0.8f, 1.9f, -0.6f, 2.4f, 0f)
                .Effect(0.75f, EffectKind.Sweat);

            clips[Reaction.Offer] = new Clip("Offer", 2.1f)
                .Keys(Lean, 0f, 0f, 0.25f, 0.13f, 1.5f, 0.1f, 2.1f, 0f)
                .Keys(RightHandX, 0f, 1.02f, 0.25f, 1.6f, 1.5f, 1.55f, 2.1f, 1.02f)
                .Keys(RightHandY, 0f, 0.2f, 0.25f, 0.5f, 1.5f, 0.48f, 2.1f, 0.2f)
                .Keys(Prop, 0f, 0f, 0.2f, 1f, 1.6f, 1f, 1.7f, 0f)
                .Keys(Squint, 0f, 0f, 0.3f, 0.7f, 1.6f, 0.6f, 2.1f, 0f)
                .Keys(BrowRaise, 0f, 0f, 0.5f, 0.9f, 0.7f, 0.2f, 0.9f, 0.9f, 1.1f, 0.2f, 2.1f, 0f)
                .Keys(Smile, 0f, 0.5f, 0.3f, 1f, 1.7f, 0.9f, 2.1f, 0.5f)
                .Keys(HeadTilt, 0f, 0f, 0.3f, 0.12f, 1.6f, 0.1f, 2.1f, 0f)
                .Keys(Tail, 0f, 0f, 0.4f, 0.9f, 2.1f, 0f);

            clips[Reaction.SeasonEnd] = new Clip("SeasonEnd", 3.2f)
                .Keys(LeftHandX, 0f, -1.02f, 0.4f, -0.9f, 0.75f, -0.15f, 1.5f, -0.15f, 2f, -1.3f, 2.6f, -1.3f, 3.2f, -1.02f)
                .Keys(LeftHandY, 0f, 0.2f, 0.4f, 0.5f, 0.75f, 0.45f, 1.5f, 0.4f, 2f, 0.95f, 2.6f, 0.9f, 3.2f, 0.2f)
                .Keys(RightHandX, 0f, 1.02f, 0.4f, 1.3f, 0.75f, 1.5f, 1.5f, 1.5f, 2f, 1.3f, 2.6f, 1.3f, 3.2f, 1.02f)
                .Keys(RightHandY, 0f, 0.2f, 0.4f, 0.4f, 0.75f, 0.5f, 1.5f, 0.45f, 2f, 0.95f, 2.6f, 0.9f, 3.2f, 0.2f)
                .Keys(HeadY, 0f, 0f, 0.75f, 20f, 1.4f, 18f, 1.8f, 0f)
                .Keys(EyeHappy, 0f, 0f, 0.6f, 1f, 1.5f, 1f, 1.7f, 0f)
                .Keys(Squash, 0f, 0f, 0.75f, 0.12f, 1.4f, 0.1f, 1.85f, -0.08f, 2.1f, 0f)
                .Hold(Smile, 0.9f)
                .Effect(1.8f, EffectKind.Stars)
                .Effect(1.8f, EffectKind.Confetti);

            clips[Reaction.PointUp] = new Clip("PointUp", 1.6f, true)
                .Keys(RightHandX, 0f, 1.25f, 0.4f, 1.32f, 0.8f, 1.25f, 1.2f, 1.32f, 1.6f, 1.25f)
                .Keys(RightHandY, 0f, 1.05f, 0.4f, 1.2f, 0.8f, 1.05f, 1.2f, 1.2f, 1.6f, 1.05f)
                .Hold(GazeX, 0.6f).Hold(GazeY, -0.9f).Hold(Yaw, 0.4f).Hold(HeadTilt, -0.08f).Hold(Smile, 0.8f).Hold(BrowRaise, 0.6f);

            clips[Reaction.PointDown] = new Clip("PointDown", 1.6f, true)
                .Keys(RightHandX, 0f, 1.35f, 0.4f, 1.45f, 0.8f, 1.35f, 1.2f, 1.45f, 1.6f, 1.35f)
                .Keys(RightHandY, 0f, 0.16f, 0.4f, 0.04f, 0.8f, 0.16f, 1.2f, 0.04f, 1.6f, 0.16f)
                .Hold(GazeX, 0.6f).Hold(GazeY, 0.9f).Hold(Yaw, 0.4f).Hold(HeadTilt, 0.1f).Hold(Smile, 0.8f).Hold(Lean, 0.05f);

            clips[Reaction.Think] = new Clip("Think", 2.2f)
                .Keys(RightHandX, 0f, 1.02f, 0.25f, 0.3f, 1.7f, 0.3f, 2.2f, 1.02f)
                .Keys(RightHandY, 0f, 0.2f, 0.25f, 0.56f, 1.7f, 0.56f, 2.2f, 0.2f)
                .Keys(GazeX, 0f, 0f, 0.3f, -0.8f, 1f, -0.7f, 1.2f, 0.7f, 1.7f, 0.7f, 2.2f, 0f)
                .Keys(GazeY, 0f, 0f, 0.3f, -0.8f, 1.7f, -0.8f, 2.2f, 0f)
                .Keys(HeadTilt, 0f, 0f, 0.3f, 0.12f, 1.1f, -0.08f, 1.8f, -0.05f, 2.2f, 0f)
                .Keys(BrowRaise, 0f, 0f, 0.3f, 0.6f, 2.2f, 0f)
                .Keys(MouthWide, 0f, 0f, 0.3f, -0.5f, 1.8f, -0.4f, 2.2f, 0f)
                .Keys(Smile, 0f, 0.3f, 0.3f, 0f, 2.2f, 0.35f);

            AddFidgets(clips);
            return clips;
        }

        /// <summary>Beklerken arada bir oynayan, her karaktere özgü küçük alışkanlıklar.</summary>
        private static void AddFidgets(Dictionary<Reaction, Clip> clips)
        {
            clips[Reaction.FidgetCheeks] = new Clip("FidgetCheeks", 1.8f)
                .Keys(Cheeks, 0f, 0f, 0.2f, 0.9f, 0.45f, 0.5f, 0.7f, 0.9f, 0.95f, 0.5f, 1.2f, 0.9f, 1.8f, 0f)
                .Keys(HeadTilt, 0f, 0f, 0.3f, 0.07f, 0.8f, -0.07f, 1.3f, 0.06f, 1.8f, 0f)
                .Keys(LeftHandX, 0f, -1.02f, 0.25f, -0.62f, 1.3f, -0.62f, 1.8f, -1.02f)
                .Keys(LeftHandY, 0f, 0.2f, 0.25f, 0.62f, 1.3f, 0.6f, 1.8f, 0.2f)
                .Keys(RightHandX, 0f, 1.02f, 0.25f, 0.62f, 1.3f, 0.62f, 1.8f, 1.02f)
                .Keys(RightHandY, 0f, 0.2f, 0.25f, 0.62f, 1.3f, 0.6f, 1.8f, 0.2f)
                .Keys(EyeHappy, 0f, 0f, 0.25f, 1f, 1.3f, 1f, 1.5f, 0f);

            // Martılar başını kesik kesik çevirir; anahtarlar bilerek birbirine çok yakın.
            clips[Reaction.FidgetFeathers] = new Clip("FidgetFeathers", 2f)
                .Keys(Yaw, 0f, 0f, 0.08f, -0.9f, 0.5f, -0.9f, 0.58f, 0.8f, 1.05f, 0.8f, 1.13f, 0f)
                .Keys(HeadTilt, 0f, 0f, 0.5f, 0f, 0.58f, 0.2f, 1.05f, 0.2f, 1.13f, 0f)
                .Keys(LeftHandX, 0f, -1.02f, 1.2f, -1.02f, 1.32f, -1.35f, 1.44f, -1.05f, 1.56f, -1.35f, 1.75f, -1.02f)
                .Keys(RightHandX, 0f, 1.02f, 1.2f, 1.02f, 1.32f, 1.35f, 1.44f, 1.05f, 1.56f, 1.35f, 1.75f, 1.02f)
                .Keys(Squash, 0f, 0f, 1.2f, 0f, 1.35f, 0.07f, 1.6f, -0.03f, 1.8f, 0f);

            clips[Reaction.FidgetGlasses] = new Clip("FidgetGlasses", 2.4f)
                .Keys(RightHandX, 0f, 1.02f, 0.4f, 0.45f, 1.1f, 0.45f, 1.8f, 1.02f)
                .Keys(RightHandY, 0f, 0.2f, 0.4f, 0.72f, 0.7f, 0.77f, 1.1f, 0.74f, 1.8f, 0.2f)
                .Keys(HeadTilt, 0f, 0f, 0.5f, -0.06f, 1.2f, 0f)
                .Keys(EyeOpen, 0f, 0.8f, 0.5f, 0.4f, 0.9f, 1.1f, 2f, 0.8f)
                .Keys(HeadY, 0f, 0f, 0.5f, 4f, 0.9f, -5f, 1.4f, 0f);

            clips[Reaction.FidgetCoin] = new Clip("FidgetCoin", 2.2f)
                .Keys(RightHandX, 0f, 1.02f, 0.25f, 1.1f, 1.7f, 1.1f, 2.2f, 1.02f)
                .Keys(RightHandY, 0f, 0.2f, 0.25f, 0.42f, 0.4f, 0.36f, 0.5f, 0.5f, 1.2f, 0.44f, 1.3f, 0.38f, 1.7f, 0.42f, 2.2f, 0.2f)
                .Keys(Prop, 0f, 0f, 0.3f, 0f, 0.32f, 2f, 1.8f, 2f, 1.9f, 0f)
                .Keys(GazeY, 0f, 0f, 0.45f, 0f, 0.8f, -1f, 1.2f, 0.4f, 1.8f, 0f)
                .Keys(GazeX, 0f, 0f, 0.35f, 0.8f, 1.5f, 0.8f, 2f, 0f)
                .Keys(Yaw, 0f, 0f, 0.35f, 0.5f, 1.5f, 0.5f, 2f, 0f)
                .Keys(Smile, 0f, 0.4f, 1.2f, 0.4f, 1.4f, 1f, 2.2f, 0.5f);
        }
    }
}
