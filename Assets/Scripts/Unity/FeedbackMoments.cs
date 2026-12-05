using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using KingsCourt.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace KingsCourt.UnityLayer
{
    /// <summary>
    /// Visual-only feedback. It copies what is on screen or reads the viewer's own snapshot, so it can never delay
    /// or change the game, and shows nothing the viewer could not already see. Off when PaceMultiplier is 0.
    /// shortcut: moments queue up, so at Fast speed they can trail the table; drop or trim them if that is noticed.
    /// </summary>
    public sealed class FeedbackMoments : MonoBehaviour
    {
        [Header("Choice: the King confirms the card to enact")]
        public float ChoiceBefore = .10f, ChoiceAnticipation = .25f, ChoiceImpact = .20f, ChoiceSettle = .15f;
        [Header("Reveal: the executed player's loyalty card")]
        public float RevealBefore = .20f, RevealAnticipation = .60f, RevealImpact = .12f, RevealSettle = .45f;
        [Header("Win: the Jester banner")]
        public float WinBefore = .20f, WinAnticipation = .60f, WinImpact = .20f, WinSettle = .90f;

        private const float Quick = .22f;   // every frequent effect, total

        private static readonly Vector2 Centre = new Vector2(0, 141);

        private RectTransform root, layer, status, enactedSlot;
        private CanvasGroup enactedCard;
        private readonly Queue<IEnumerator> moments = new Queue<IEnumerator>();
        private bool playing;
        private GameSnapshot last;
        private string lastTurn;

        // ------------------------------------------------------------ sounds (short tones made in code, no audio files)

        private AudioSource speaker;
        private readonly Dictionary<int, AudioClip> tones = new Dictionary<int, AudioClip>();

        public void Tone(int hz, float seconds = .09f)
        {
            if (!On || !GameSettings.SoundOn) return;
            if (speaker == null)
            {
                if (FindAnyObjectByType<AudioListener>() == null) gameObject.AddComponent<AudioListener>();
                speaker = gameObject.AddComponent<AudioSource>();
                speaker.playOnAwake = false;
            }
            AudioClip clip;
            if (!tones.TryGetValue(hz, out clip))
            {
                const int rate = 44100;
                var data = new float[(int)(rate * seconds)];
                for (int i = 0; i < data.Length; i++)   // sine with a short attack and a fade out, so it never clicks
                    data[i] = Mathf.Sin(2f * Mathf.PI * hz * i / rate) * Mathf.Min(1f, i / 200f) * (1f - (float)i / data.Length) * .35f;
                clip = AudioClip.Create("tone" + hz, data.Length, 1, rate, false);
                clip.SetData(data, 0);
                tones[hz] = clip;
            }
            speaker.PlayOneShot(clip);
        }

        public static bool On { get { return Application.isPlaying && GameSettings.PaceMultiplier != 0f; } }

        public static string JesterText(string name) { return name + " was the Jester. The Jester wins by getting executed."; }

        public void Bind(RectTransform screen, RectTransform statusPill, CardView enacted)
        {
            root = screen;
            status = statusPill;
            enactedSlot = (RectTransform)enacted.transform;
            enactedCard = enacted.gameObject.AddComponent<CanvasGroup>();
        }

        public void Clear()
        {
            StopAllCoroutines();
            moments.Clear();
            playing = false;
            last = null;
            lastTurn = null;
            if (layer != null) UiKit.Kill(layer.gameObject);
            if (root != null)
                for (int i = root.childCount - 1; i >= 0; i--)
                    if (root.GetChild(i).name == "Ghost") UiKit.Kill(root.GetChild(i).gameObject);   // copies still in flight
            layer = null;
            if (enactedCard != null) enactedCard.alpha = 1f;
            if (status != null) status.localScale = Vector3.one;
        }

        // ------------------------------------------------------------ frequent effects

        /// <summary>A click-through copy of something on screen, taken before the screen is rebuilt without it.</summary>
        public RectTransform Ghost(Component source)
        {
            if (!On || source == null) return null;
            var go = Instantiate(source.gameObject, root, true);
            go.name = "Ghost";
            var card = go.GetComponent<CardView>();
            if (card != null) card.enabled = false;   // keeps the look it had, including face down
            var button = go.GetComponent<Button>();
            if (button != null) Destroy(button);
            PassThrough(go);
            go.SetActive(false);
            return (RectTransform)go.transform;
        }

        /// <summary>Shows a ghost: it travels by `move` (screen units), grows to `scale` and fades out.</summary>
        public void Send(RectTransform ghost, Vector2 move, float scale)
        {
            if (ghost == null) return;
            ghost.gameObject.SetActive(true);
            Tone(520);
            ghost.SetAsLastSibling();
            StartCoroutine(SendRoutine(ghost, move, scale));
        }

        private IEnumerator SendRoutine(RectTransform ghost, Vector2 move, float scale)
        {
            var group = ghost.GetComponent<CanvasGroup>();
            Vector3 from = ghost.localPosition, size = ghost.localScale;
            yield return Phase(Quick, t =>
            {
                if (ghost == null) return;
                ghost.localPosition = from + (Vector3)(move * t);
                ghost.localScale = size * Mathf.Lerp(1f, scale, t);
                group.alpha = 1f - t * t;
            });
            if (ghost != null) Destroy(ghost.gameObject);
        }

        private IEnumerator Pulse()
        {
            yield return Phase(Quick, t => status.localScale = Vector3.one * (1f + .12f * Mathf.Sin(t * Mathf.PI)));
        }

        // ------------------------------------------------------------ moments, found by comparing snapshots

        public void Observe(GameSnapshot s)
        {
            var before = last;
            last = s;
            if (!On) return;
            string turn = s.ThronebearerId + ":" + string.Join(",", s.WaitingOn);
            if (lastTurn != null && turn != lastTurn) { StartCoroutine(Pulse()); Tone(390, .07f); }
            lastTurn = turn;
            if (before == null) return;

            if (s.LastEnacted != null && s.EnactedSeq > before.EnactedSeq) moments.Enqueue(Choice(s.LastEnacted));
            foreach (var p in s.Players)
            {
                var was = before.Find(p.Id);
                // Revealed, not just "role known": a hidden execution must not flip, even when this viewer knows the role.
                // Someone already face up has no card left to flip.
                if (was != null && was.Alive && !was.Revealed && !p.Alive && p.Revealed && p.Role.HasValue) moments.Enqueue(Reveal(p));
            }
            if (before.Result == null && s.Result != null && s.Result.Winner == Winner.Jester)
            {
                var jester = s.WinnerIds.Select(s.Find).FirstOrDefault(p => p != null);
                if (jester != null) moments.Enqueue(Win(jester.Name));
            }
            if (!playing && moments.Count > 0) StartCoroutine(PlayMoments());
        }

        private IEnumerator PlayMoments()
        {
            playing = true;
            while (moments.Count > 0)
            {
                layer = UiKit.Rect(root, "Moments");
                UiKit.Stretch(layer);
                PassThrough(layer.gameObject);
                layer.SetAsLastSibling();
                yield return moments.Dequeue();
                Destroy(layer.gameObject);
                layer = null;
            }
            playing = false;
        }

        private IEnumerator Choice(ActionCard card)
        {
            enactedCard.alpha = 0f;
            var cv = CardView.Create(layer, "MomentCard");
            cv.Set(card);
            cv.enabled = false;
            var rt = (RectTransform)cv.transform;
            UiKit.Place(rt, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Centre, new Vector2(CardView.Width, CardView.Height));
            yield return Phase(ChoiceBefore, t => { });
            yield return Phase(ChoiceAnticipation, t => rt.anchoredPosition = Centre + new Vector2(0, 50f * t));
            Vector3 from = rt.localPosition;
            Tone(660, .18f);
            Vector3 to = layer.InverseTransformPoint(enactedSlot.TransformPoint(enactedSlot.rect.center));
            yield return Phase(ChoiceImpact, t => { rt.localPosition = Vector3.Lerp(from, to, t * t); rt.localScale = Vector3.one * (1f + .12f * t); });
            yield return Phase(ChoiceSettle, t => rt.localScale = Vector3.one * Mathf.Lerp(1.12f, 1f, t));
            enactedCard.alpha = 1f;
        }

        private IEnumerator Reveal(PlayerInfo p)
        {
            string name = p.Name;
            var role = p.Role.Value;
            var dark = Dark();
            var card = UiKit.Box(layer, "Loyalty", UiKit.Dominant);
            UiKit.Place(card, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Centre, new Vector2(CardView.Width, CardView.Height));
            var face = UiKit.Rect(card, "Face").gameObject.AddComponent<Image>();
            UiKit.Stretch(face.rectTransform, 24, 24, 24, 24);
            face.sprite = SpriteFactory.CardBack;
            face.preserveAspect = true;
            var who = Line(name, UiKit.Title, Centre.y + CardView.Height / 2 + 40);
            var side = Line(RoleInfo.DisplayName(role) + " - " + (role == Role.Beggar ? Faction.Traitor : RoleInfo.FactionOf(role)), UiKit.Title, Centre.y - CardView.Height / 2 - 40);
            side.alpha = 0f;
            who.alpha = 1f;
            yield return Phase(RevealBefore, t => { });
            yield return Phase(RevealAnticipation, t => dark.color = UiKit.Fade(UiKit.Ink, .7f * t));
            Tone(180, .35f);
            yield return Phase(RevealImpact, t =>
            {
                if (t >= .5f) { face.sprite = SpriteFactory.Icon(role); card.GetComponent<Image>().color = TableView.TeamColor(p); }
                card.localScale = new Vector3(Mathf.Abs(1f - 2f * t), 1f, 1f);
            });
            yield return Phase(RevealSettle, t => side.alpha = Mathf.Clamp01(t * 2f - .5f));
        }

        private IEnumerator Win(string name)
        {
            var dark = Dark();
            var banner = UiKit.Box(layer, "Banner", UiKit.Accent);
            UiKit.Place(banner, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Centre, new Vector2(1200, 200));
            var text = UiKit.Label(banner, JesterText(name), UiKit.Title, UiKit.Ink, TextAnchor.MiddleCenter, FontStyle.Bold);
            UiKit.Stretch((RectTransform)text.transform, 30, 10, 30, 10);
            banner.gameObject.SetActive(false);
            yield return Phase(WinBefore, t => { });
            yield return Phase(WinAnticipation, t => dark.color = UiKit.Fade(UiKit.Ink, .85f * t));
            banner.gameObject.SetActive(true);
            Tone(880, .6f);
            yield return Phase(WinImpact, t => banner.localScale = Vector3.one * Mathf.Lerp(1.8f, 1f, t * t));
            yield return Phase(WinSettle, t => { });
        }

        // ------------------------------------------------------------ helpers

        private static void PassThrough(GameObject go)
        {
            var group = go.GetComponent<CanvasGroup>();
            if (group == null) group = go.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = true;   // false would grey out copied buttons
        }

        private Image Dark()
        {
            var rt = UiKit.Box(layer, "Dark", UiKit.Fade(UiKit.Ink, 0f));
            UiKit.Stretch(rt);
            return rt.GetComponent<Image>();
        }

        private TMP_Text Line(string text, int size, float y)
        {
            var t = UiKit.Label(layer, text, size, UiKit.Paper, TextAnchor.MiddleCenter, FontStyle.Bold);
            UiKit.Place((RectTransform)t.transform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0, y), new Vector2(900, 60));
            return t;
        }

        private static IEnumerator Phase(float seconds, Action<float> step)
        {
            for (float e = 0f; e < seconds; e += Time.unscaledDeltaTime)
            {
                step(e / seconds);
                yield return null;
            }
            step(1f);
        }
    }
}
