using System;
using System.Collections.Generic;
using System.Linq;
using Yawa.Shared.Contracts;

namespace Yawa.Feed.Core
{
    public enum DealState
    {
        /// <summary>Düz yazı, teklif değil.</summary>
        None,
        Waiting,
        Accepted,
        Rejected,

        /// <summary>Süresi doldu ya da mal satıldı.</summary>
        Closed,
        Withdrawn,
    }

    /// <summary>Sohbetteki tek baloncuk.</summary>
    public sealed class InboxMessage
    {
        public string Person { get; set; } = "";

        public bool IsMine { get; set; }

        public string Text { get; set; } = "";

        public string OfferId { get; set; } = "";

        public string ProductId { get; set; } = "";

        public int Quantity { get; set; }

        public decimal UnitPrice { get; set; }

        public DealState State { get; set; }

        public bool IsRead { get; set; }
    }

    /// <summary>Bildirimler sayfasındaki satır.</summary>
    public sealed class ActivityEntry
    {
        public string Kind { get; set; } = "";

        public string Text { get; set; } = "";

        public string Person { get; set; } = "";

        public string ProductId { get; set; } = "";

        public bool IsRead { get; set; }
    }

    /// <summary>Kayda giren hal.</summary>
    public sealed class InboxState
    {
        public List<InboxMessage> Messages { get; set; } = new List<InboxMessage>();

        public List<ActivityEntry> Activities { get; set; } = new List<ActivityEntry>();

        /// <summary>Mesajdan sorulan soruların yorum kimlikleri; gönderinin altında görünmezler.</summary>
        public List<string> PrivateQuestions { get; set; } = new List<string>();

        public List<string> SeenReplies { get; set; } = new List<string>();
    }

    /// <summary>
    /// Teklifleri ve soruları sohbete çevirir. Ekonomi sonuçlanan teklifi siler; oyuncunun geçmişi
    /// görebilmesi için olan biten burada tutulur.
    /// </summary>
    public sealed class Inbox
    {
        private const int MAX_MESSAGES = 200;
        private const int MAX_ACTIVITIES = 60;

        public Inbox(InboxState? state = null) => State = state ?? new InboxState();

        public InboxState State { get; }

        public int UnreadMessages => State.Messages.Where(message => !message.IsMine && !message.IsRead).Select(message => message.Person).Distinct().Count();

        public int UnreadActivities => State.Activities.Count(entry => !entry.IsRead);

        /// <summary>Pazarın son halinden yeni teklifleri, düşenleri ve soru yanıtlarını toplar.</summary>
        public void Update(GameSnapshot now)
        {
            foreach (OfferView offer in now.Offers.Where(offer => !State.Messages.Exists(message => message.OfferId == offer.Id)))
            {
                Add(new InboxMessage
                {
                    Person = offer.IsMine ? offer.SellerName : offer.BuyerName,
                    IsMine = offer.IsMine,
                    OfferId = offer.Id,
                    ProductId = offer.ProductId,
                    Quantity = offer.Quantity,
                    UnitPrice = offer.UnitPrice,
                    State = DealState.Waiting,
                });
            }

            foreach (InboxMessage message in State.Messages.Where(message => message.State == DealState.Waiting))
            {
                if (now.Offers.All(offer => offer.Id != message.OfferId))
                {
                    message.State = DealState.Closed;
                }
            }

            foreach (CommentView reply in now.Comments.Where(comment => State.PrivateQuestions.Contains(comment.ReplyToId) && !State.SeenReplies.Contains(comment.Id)).ToList())
            {
                State.SeenReplies.Add(reply.Id);
                Add(new InboxMessage { Person = reply.AuthorName, Text = reply.Text });
            }

            // İlanla birlikte silinen yorumların kimlikleri birikmesin.
            State.PrivateQuestions.RemoveAll(id => now.Comments.All(comment => comment.Id != id));
            State.SeenReplies.RemoveAll(id => now.Comments.All(comment => comment.Id != id));
        }

        /// <summary>Oyuncu kendi eliyle sonuçlandırdı.</summary>
        public void Resolve(string offerId, DealState state)
        {
            InboxMessage? message = State.Messages.Find(item => item.OfferId == offerId);
            if (message != null)
            {
                message.State = state;
            }
        }

        /// <summary>
        /// Karşı tarafın yanıtını işler. Haber teklifin kimliğini taşımaz; aynı kişiye aynı mal için verilen
        /// ve tutarı uyan son teklif aranır.
        /// </summary>
        public void Note(SocialNotice notice)
        {
            DealState state = notice.Kind == SocialNoticeKind.OfferAccepted ? DealState.Accepted
                : notice.Kind == SocialNoticeKind.OfferRejected ? DealState.Rejected
                : DealState.None;
            if (state == DealState.None)
            {
                return;
            }

            List<InboxMessage> open = State.Messages.Where(message => message.IsMine
                && message.Person == notice.PersonName
                && message.ProductId == notice.ProductId
                && (message.State == DealState.Waiting || message.State == DealState.Closed)).ToList();
            InboxMessage? answered = open.LastOrDefault(message => message.UnitPrice * message.Quantity == notice.Amount) ?? open.LastOrDefault();
            if (answered != null)
            {
                answered.State = state;
                Add(new InboxMessage { Person = notice.PersonName, Text = state == DealState.Accepted ? "Anlaştık, hayırlı olsun!" : "Bu fiyat bana uymaz." });
            }
        }

        public void AddQuestion(string person, string commentId, string text)
        {
            State.PrivateQuestions.Add(commentId);
            Add(new InboxMessage { Person = person, IsMine = true, Text = text });
        }

        /// <summary>Soru mesajdan soruldu mu, ya da öyle bir sorunun yanıtı mı?</summary>
        public bool IsPrivate(CommentView comment) => State.PrivateQuestions.Contains(comment.Id) || State.PrivateQuestions.Contains(comment.ReplyToId);

        /// <summary>Son söz oyuncunundur ve karşı taraf henüz yanıtlamamıştır.</summary>
        public bool AwaitsReply(string person) => State.Messages.LastOrDefault(message => message.Person == person) is { IsMine: true } last
            && (last.State == DealState.Waiting || (last.State == DealState.None && State.PrivateQuestions.Count > State.SeenReplies.Count));

        public void AddActivity(string kind, string text, string person, string productId)
        {
            State.Activities.Insert(0, new ActivityEntry { Kind = kind, Text = text, Person = person, ProductId = productId });
            if (State.Activities.Count > MAX_ACTIVITIES)
            {
                State.Activities.RemoveAt(MAX_ACTIVITIES);
            }
        }

        public void MarkRead(string person)
        {
            foreach (InboxMessage message in State.Messages.Where(message => message.Person == person))
            {
                message.IsRead = true;
            }
        }

        public void MarkActivitiesRead() => State.Activities.ForEach(entry => entry.IsRead = true);

        private void Add(InboxMessage message)
        {
            State.Messages.Add(message);
            if (State.Messages.Count > MAX_MESSAGES)
            {
                State.Messages.RemoveAt(0);
            }
        }
    }
}
