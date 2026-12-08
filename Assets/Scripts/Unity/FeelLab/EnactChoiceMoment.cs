using KingsCourt.Core;
using UnityEngine;
using UnityEngine.UI;

namespace KingsCourt.UnityLayer.FeelLab
{
    /// <summary>The decisive choice: the instant the King confirms which of the two passed cards is enacted.</summary>
    public sealed class EnactChoiceMoment : FeelMoment
    {
        [SerializeField] private CardView chosen;
        [SerializeField] private CardView rejected;

        private static readonly Vector2 ChosenHome = new Vector2(-330, -170);
        private static readonly Vector2 RejectedHome = new Vector2(330, -170);
        private static readonly Vector2 Slot = new Vector2(0, 130);
        private CanvasGroup rejectedFade;
        private Text caption;
        private ActionCard a, b;

        protected override void Build()
        {
            var deck = ActionCatalog.BuildDeck(5);
            a = deck.Find(c => c.Effect == ActionEffect.ExecuteAdvisor);
            b = deck.Find(c => c.Effect == ActionEffect.ForceReveal);

            var slot = UiKit.Box(stage, "EnactedSlot", new Color(0, 0, 0, .28f));
            UiKit.Place(slot, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Slot, new Vector2(300, 400)); // larger than the card, so the card visibly lands inside it
            UiKit.Stretch((RectTransform)UiKit.Label(slot, "ENACTED", 30, new Color(1, 1, 1, .35f)).transform);
            slot.SetAsFirstSibling();

            caption = UiKit.Label(stage, "", 44, UiKit.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            UiKit.Place((RectTransform)caption.transform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0, 420), new Vector2(1500, 70));

            rejectedFade = rejected.GetComponent<CanvasGroup>();
            if (rejectedFade == null) rejectedFade = rejected.gameObject.AddComponent<CanvasGroup>();
        }

        protected override void ResetStage()
        {
            Home(chosen, ChosenHome, a);
            Home(rejected, RejectedHome, b);
            rejectedFade.alpha = 1f;
            caption.text = "King: choose the card to enact";
        }

        private static void Home(CardView card, Vector2 at, ActionCard data)
        {
            card.Set(data);
            card.SetState(true, false);
            var rt = (RectTransform)card.transform;
            UiKit.Place(rt, new Vector2(.5f, .5f), new Vector2(.5f, .5f), at, new Vector2(CardView.Width, CardView.Height));
            rt.localScale = Vector3.one * 1.15f;
        }

        protected override void Animate(FeelPhase phase, float k, bool variant)
        {
            var rt = (RectTransform)chosen.transform;
            switch (phase)
            {
                case FeelPhase.Before:
                    break; // Everything holds still: two cards, one empty slot.
                case FeelPhase.Anticipation:
                    chosen.SetState(true, true);              // the chosen card lifts and glows
                    rejectedFade.alpha = Mathf.Lerp(1f, .3f, k); // the other card fades back but does not move
                    break;
                case FeelPhase.Impact:
                    caption.text = "THE KING ENACTS: Execute an advisor"; // the prompt goes once the choice is made
                    rt.anchoredPosition = Vector2.Lerp(ChosenHome, Slot + new Vector2(0, -78), EaseOut(k));
                    rt.localScale = Vector3.one * Mathf.Lerp(1.15f, 1.28f, EaseOut(k));
                    break;
                case FeelPhase.Settle:
                    rt.localScale = Vector3.one * Mathf.Lerp(1.28f, 1.15f, EaseOut(k));
                    break;
            }
        }
    }
}
