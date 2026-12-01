using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace KingsCourt.UnityLayer.FeelLab
{
    /// <summary>
    /// The reveal: the instant an executed player's loyalty card turns face up.
    /// Two triggers for the Sheriff of Nottingham bag test:
    ///   main key    - one thing at a time, with a pause before the first;
    ///   second key  - everything shown at once, no pause.
    /// </summary>
    public sealed class RoleRevealMoment : FeelMoment
    {
        [SerializeField] private Key allAtOnceKey = Key.Digit4;

        private Image dim;
        private RectTransform card;
        private Image face;
        private Text front, headline, faction;

        protected override void Update()
        {
            base.Update();
            var kb = Keyboard.current;
            if (kb != null && kb[allAtOnceKey].wasPressedThisFrame) PlayAllAtOnce();
        }

        public void PlayAllAtOnce() { Begin(true); }

        protected override void Build()
        {
            dim = UiKit.Box(stage, "Dim", Color.clear).GetComponent<Image>();
            UiKit.Stretch(dim.rectTransform);

            card = UiKit.Box(stage, "LoyaltyCard", Color.white);
            UiKit.Place(card, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(360, 500));
            face = card.GetComponent<Image>();
            front = UiKit.Label(card, "", 64, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            UiKit.Stretch((RectTransform)front.transform, 12, 12, 12, 12);

            headline = UiKit.Label(stage, "", 48, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            UiKit.Place((RectTransform)headline.transform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0, 360), new Vector2(1500, 80));
            faction = UiKit.Label(stage, "", 44, UiKit.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            UiKit.Place((RectTransform)faction.transform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0, -360), new Vector2(1500, 80));
        }

        protected override void ResetStage()
        {
            dim.color = Color.clear;
            card.localScale = Vector3.one;
            FaceDown();
            headline.text = "Sam is executed";
            faction.text = "";
        }

        private void FaceDown()
        {
            face.color = new Color(.55f, .12f, .16f);
            front.text = "?";
        }

        private void FaceUp()
        {
            face.color = new Color(.35f, .16f, .45f);
            front.text = "PRINCE";
        }

        protected override void Animate(FeelPhase phase, float k, bool variant)
        {
            if (variant)
            {
                // All at once: card, name and faction arrive together, with nothing before them.
                FaceUp();
                headline.text = "Sam was the PRINCE";
                faction.text = "A TRAITOR has left the court";
                return;
            }
            switch (phase)
            {
                case FeelPhase.Before:
                    break; // Face-down card and the name only.
                case FeelPhase.Anticipation:
                    // The room goes dark and quiet. The card does not move.
                    dim.color = new Color(0, 0, 0, Mathf.Lerp(0f, .65f, Mathf.Min(1f, k * 2f)));
                    break;
                case FeelPhase.Impact:
                    // The flip: squeeze to an edge, swap the face, open again.
                    if (k < .5f) card.localScale = new Vector3(1f - k * 2f, 1f, 1f);
                    else
                    {
                        FaceUp();
                        card.localScale = new Vector3((k - .5f) * 2f, 1.0f + .08f * (1f - (k - .5f) * 2f), 1f);
                    }
                    break;
                case FeelPhase.Settle:
                    // One fact at a time: the card first (already shown), then what it means.
                    card.localScale = Vector3.one;
                    headline.text = "Sam was the PRINCE";
                    if (k >= .4f) faction.text = "A TRAITOR has left the court";
                    break;
            }
        }
    }
}
