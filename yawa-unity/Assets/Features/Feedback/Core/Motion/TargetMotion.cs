using Yawa.Companions.Core;

namespace Yawa.Feedback.Core
{
    /// <summary>Efektlerin kıpırdattığı gerçek arayüz öğeleri.</summary>
    public enum FeedbackTarget
    {
        /// <summary>Oyuncunun en son bastığı düğme.</summary>
        Origin,
        Purse,
        Followers,
        ShopTab,
        StorageTab,
        Screen,
    }

    public enum MotionKind
    {
        /// <summary>Büyüyüp yerine oturur: "buraya bir şey geldi".</summary>
        Bump,

        /// <summary>Yana sallanır: "olmadı".</summary>
        Shake,

        /// <summary>Aşağı çöküp toparlanır: "buradan eksildi".</summary>
        Sag,
    }

    /// <summary>Öğenin olağan yerine göre kayması ve ölçeği.</summary>
    public readonly struct TargetPose
    {
        public static readonly TargetPose Rest = new TargetPose(0f, 0f, 1f, 1f);

        public TargetPose(float offsetX, float offsetY, float scaleX, float scaleY)
        {
            OffsetX = offsetX;
            OffsetY = offsetY;
            ScaleX = scaleX;
            ScaleY = scaleY;
        }

        public float OffsetX { get; }

        public float OffsetY { get; }

        public float ScaleX { get; }

        public float ScaleY { get; }

        public bool IsRest => OffsetX == 0f && OffsetY == 0f && ScaleX == 1f && ScaleY == 1f;

        public TargetPose Combine(TargetPose other) =>
            new TargetPose(OffsetX + other.OffsetX, OffsetY + other.OffsetY, ScaleX * other.ScaleX, ScaleY * other.ScaleY);
    }

    /// <summary>Tek bir öğenin tek bir hareketi.</summary>
    public readonly struct TargetMotion
    {
        private const float ShakeSwings = 3f;

        private readonly float start;
        private readonly float duration;
        private readonly float strength;

        public TargetMotion(FeedbackTarget target, MotionKind kind, float start, float duration, float strength)
        {
            Target = target;
            Kind = kind;
            this.start = start;
            this.duration = duration;
            this.strength = strength;
        }

        public FeedbackTarget Target { get; }

        public MotionKind Kind { get; }

        public bool IsOver(float time) => time >= start + duration;

        public TargetPose Evaluate(float time)
        {
            if (time < start || IsOver(time))
            {
                return TargetPose.Rest;
            }

            float t = (time - start) / duration;
            switch (Kind)
            {
                case MotionKind.Shake:
                    return new TargetPose(Ease.Wobble(t, ShakeSwings) * strength, 0f, 1f, 1f);
                case MotionKind.Sag:
                    return new TargetPose(0f, Ease.Punch(t) * strength, 1f, 1f);
                default:
                    // Esnerken hacim korunur: boy uzadıkça en daralır, sonra ikisi birlikte oturur.
                    float grow = 1f + (Ease.Punch(t) * strength);
                    float squash = 1f + (Ease.Wobble(t, 1.5f) * strength * 0.5f);
                    return new TargetPose(0f, 0f, grow / squash, grow * squash);
            }
        }
    }
}
