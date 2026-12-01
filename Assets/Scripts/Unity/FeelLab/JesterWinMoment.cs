using UnityEngine;
using UnityEngine.UI;

namespace KingsCourt.UnityLayer.FeelLab
{
    /// <summary>The win: the instant the Jester's execution ends the game. The screen has to say why they won.</summary>
    public sealed class JesterWinMoment : FeelMoment
    {
        private Image dim;
        private RectTransform victim, banner;
        private Text victimLabel, title, why;

        protected override void Build()
        {
            victim = UiKit.Box(stage, "ExecutedPlayer", new Color(.2f, .22f, .3f));
            UiKit.Place(victim, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0, 20), new Vector2(420, 150));
            victimLabel = UiKit.Label(victim, "", 40, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            UiKit.Stretch((RectTransform)victimLabel.transform);

            dim = UiKit.Box(stage, "Dim", Color.clear).GetComponent<Image>();
            UiKit.Stretch(dim.rectTransform);

            banner = UiKit.Box(stage, "Banner", new Color(.78f, .46f, .10f));
            UiKit.Place(banner, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0, 60), new Vector2(1400, 220));
            title = UiKit.Label(banner, "THE JESTER WINS", 110, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            UiKit.Stretch((RectTransform)title.transform);

            why = UiKit.Label(stage, "", 48, UiKit.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            UiKit.Place((RectTransform)why.transform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0, -160), new Vector2(1600, 140));
        }

        protected override void ResetStage()
        {
            dim.color = Color.clear;
            victimLabel.text = "Sam is executed";
            victim.gameObject.SetActive(true);
            banner.gameObject.SetActive(false);
            banner.localScale = Vector3.one;
            why.text = "";
        }

        protected override void Animate(FeelPhase phase, float k, bool variant)
        {
            switch (phase)
            {
                case FeelPhase.Before:
                    break; // Looks like any other execution.
                case FeelPhase.Anticipation:
                    // Silence and a fade to near black. Nothing moves.
                    dim.color = new Color(0, 0, 0, .85f * EaseOut(k));
                    break;
                case FeelPhase.Impact:
                    victim.gameObject.SetActive(false);
                    banner.gameObject.SetActive(true);
                    banner.localScale = Vector3.one * Mathf.Lerp(1.6f, 1f, EaseOut(k));
                    break;
                case FeelPhase.Settle:
                    banner.localScale = Vector3.one;
                    if (k >= .25f) why.text = "Sam was the Jester.\nThe Jester wins by getting executed.";
                    break;
            }
        }
    }
}
