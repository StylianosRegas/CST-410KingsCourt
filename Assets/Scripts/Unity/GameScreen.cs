using System;
using System.Collections.Generic;
using System.Linq;
using KingsCourt.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace KingsCourt.UnityLayer
{
    /// <summary>
    /// The in-game overlay on top of the table: your role, the event log, your hand (Uno-style, at the bottom),
    /// the decision panel that appears when it is your turn, and the game-over panel.
    /// </summary>
    public sealed class GameScreen
    {
        public readonly RectTransform Root;

        private readonly GameController c;
        private IPlayerSession session;
        private readonly FeedbackMoments feedback;
        private GameSession localGame;   // non-null only for an offline game or the host of an online one - a joined phone has no Game to cheat on
        private int answeredDecisionId = -1;
        private GameSnapshot snap;
        private bool dirty;

        private readonly RectTransform discardHitArea;
        private int discardClickCount;
        private int discardClickRound = -1;
        private bool adminUnlocked;
        private Button adminButton;
        private RectTransform adminPanel, adminList;
        private RectTransform rolePickerRt;
        private int rolePickerTargetId = -1;

        private TMP_Text roleText, logText, statusText, recentCardsText;
        private RectTransform statusRt;
        private Image statusBg;

        private readonly RectTransform handRoot;
        private readonly List<CardView> hand = new List<CardView>();
        private int selectedHand = -1;

        private readonly RectTransform panel, panelBody;
        private readonly TMP_Text promptText, subText;
        private readonly Button confirm;
        private readonly List<CardView> panelCards = new List<CardView>();
        private int selectedPanel = -1;
        private int shownDecisionId = -1;
        private Decision shownDecision;

        private readonly RectTransform toastRt;
        private readonly TMP_Text toastText;
        private float toastUntil;

        private readonly RectTransform enactedRt;
        private readonly TMP_Text enactedLabel;
        private readonly CardView enactedCard;
        private float enactedUntil;
        private int shownEnactedSeq = -1;

        private RectTransform shownHandRt;
        private TMP_Text shownHandText;
        private float shownHandUntil;
        private int shownShownHandSeq = -1;

        private readonly RectTransform overlay;
        private readonly TMP_Text overTitle, overBody;
        private readonly Button overMenuButton;

        public GameScreen(Transform canvas, GameController controller)
        {
            c = controller;
            Root = UiKit.Rect(canvas, "GameScreen");
            UiKit.Stretch(Root);

            // Role panel (top-left).
            var rolePanel = UiKit.Box(Root, "RolePanel", UiKit.Fade(UiKit.Paper, .96f));
            rolePanel.gameObject.AddComponent<Outline>().effectColor = UiKit.Ink;
            UiKit.Place(rolePanel, new Vector2(0, 1), new Vector2(0, 1), new Vector2(16, -16), new Vector2(480, 150));
            roleText = UiKit.Label(rolePanel, "", UiKit.Body, UiKit.Ink, TextAnchor.UpperLeft);
            UiKit.AutoHeight(rolePanel, 16, 10);

            // Top-right buttons.
            var bar = UiKit.HStack(Root, "TopButtons", 12, TextAnchor.MiddleRight);
            UiKit.Place((RectTransform)bar.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-16, -16), new Vector2(520, 60));
            UiKit.MakeButton(bar.transform, "HELP", UiKit.Ink, () => c.ShowHelp(), UiKit.Body, new Vector2(150, 56));
            UiKit.MakeButton(bar.transform, "SETTINGS", UiKit.Ink, () => c.ShowSettings(), UiKit.Body, new Vector2(190, 56));
            UiKit.MakeButton(bar.transform, "LEAVE", UiKit.Dominant, () => c.LeaveGame(), UiKit.Body, new Vector2(150, 56));

            // Invisible hit area over the discard pile: 10 clicks in one round unlocks admin cheats
            // (host/offline only - a joined phone has no Game to cheat on, see localGame). Positioned via
            // world-to-screen conversion each frame (Tick) since it must track the pile across window
            // resizes and the responsive scaler's matchWidthOrHeight flip.
            discardHitArea = UiKit.Rect(Root, "DiscardHitArea");
            discardHitArea.sizeDelta = new Vector2(220, 220);
            var hitImg = discardHitArea.gameObject.AddComponent<Image>();
            hitImg.color = UiKit.Fade(UiKit.Ink, 0f);
            var hitBtn = discardHitArea.gameObject.AddComponent<Button>();
            hitBtn.transition = Selectable.Transition.None;
            hitBtn.onClick.AddListener(OnDiscardPileClicked);

            // Admin panel (host/offline only, hidden until unlocked).
            adminButton = UiKit.MakeButton(bar.transform, "ADMIN", UiKit.Dominant, () => ShowAdmin(), UiKit.Body, new Vector2(150, 56));
            adminButton.gameObject.SetActive(false);
            BuildAdminPanel();

            // Status pill (top centre, under the header text).
            statusRt = UiKit.Box(Root, "Status", UiKit.Fade(UiKit.Paper, .96f));
            statusRt.gameObject.AddComponent<Outline>().effectColor = UiKit.Ink;
            UiKit.Place(statusRt, new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(-20, -8), new Vector2(800, 48));
            statusBg = statusRt.GetComponent<Image>();
            statusText = UiKit.Label(statusRt, "", UiKit.Body, UiKit.Ink, TextAnchor.MiddleCenter, FontStyle.Bold);
            UiKit.AutoHeight(statusRt, 8, 6);

            // Event log (bottom-left).
            var logPanel = UiKit.Box(Root, "Log", UiKit.Fade(UiKit.Paper, .96f));
            logPanel.gameObject.AddComponent<Outline>().effectColor = UiKit.Ink;
            UiKit.Place(logPanel, new Vector2(0, 0), new Vector2(0, 0), new Vector2(16, 16), new Vector2(400, 250));
            logPanel.gameObject.AddComponent<RectMask2D>();   // oldest lines clip, newest stay
            logText = UiKit.Label(logPanel, "", UiKit.Small, UiKit.Ink, TextAnchor.LowerLeft);
            UiKit.Stretch((RectTransform)logText.transform, 10, 8, 10, 8);

            // Recent cards (just above the log): the last 3 enacted cards, no player attribution - a quick
            // "what's been happening" glance without reading the whole log.
            var recentPanel = UiKit.Box(Root, "RecentCards", UiKit.Fade(UiKit.Paper, .96f));
            recentPanel.gameObject.AddComponent<Outline>().effectColor = UiKit.Ink;
            UiKit.Place(recentPanel, new Vector2(0, 0), new Vector2(0, 0), new Vector2(16, 276), new Vector2(400, 84));
            recentCardsText = UiKit.Label(recentPanel, "", UiKit.Small, UiKit.Ink, TextAnchor.MiddleLeft);
            UiKit.Stretch((RectTransform)recentCardsText.transform, 10, 4, 10, 4);

            // Hand (bottom centre).
            handRoot = UiKit.Rect(Root, "Hand");
            UiKit.Place(handRoot, new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(0, 14), new Vector2(1000, CardView.Height + 90));

            // Decision panel (centre of the table).
            panel = UiKit.Box(Root, "DecisionPanel", UiKit.Fade(UiKit.Paper, .98f));
            UiKit.Place(panel, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0, 141), new Vector2(1000, 340));
            var outline = panel.gameObject.AddComponent<Outline>();
            outline.effectColor = UiKit.Accent;
            outline.effectDistance = new Vector2(3, -3);
            promptText = UiKit.Label(panel, "", UiKit.Body, UiKit.Dominant, TextAnchor.MiddleCenter, FontStyle.Bold);
            UiKit.Place((RectTransform)promptText.transform, new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(0, -6), new Vector2(940, 64));
            subText = UiKit.Label(panel, "", UiKit.Small, UiKit.Ink, TextAnchor.MiddleCenter);
            UiKit.Place((RectTransform)subText.transform, new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(0, -70), new Vector2(940, 80));
            panelBody = UiKit.Rect(panel, "Body");
            UiKit.Stretch(panelBody, 20, 80, 20, 150);
            confirm = UiKit.MakeButton(panel, "CONFIRM", UiKit.Dominant, () => OnConfirm(), UiKit.Body, new Vector2(400, 64));
            UiKit.Place((RectTransform)confirm.transform, new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(0, 14), new Vector2(400, 64));

            // Toast (refused moves).
            toastRt = UiKit.Box(canvas, "Toast", UiKit.Accent);
            UiKit.Place(toastRt, new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(-20, -4), new Vector2(804, 78));   // over the status line, clear of every seat
            toastText = UiKit.Label(toastRt, "", UiKit.Body, UiKit.Ink, TextAnchor.MiddleCenter, FontStyle.Bold);
            UiKit.Stretch((RectTransform)toastText.transform, 10, 4, 10, 4);
            toastRt.gameObject.SetActive(false);

            // Enacted card (right side): shown to everyone when the thronebearer enacts a card, so nobody
            // has to read the log to know what happened.
            enactedRt = UiKit.Box(Root, "Enacted", UiKit.Fade(UiKit.Paper, .96f));
            UiKit.Place(enactedRt, new Vector2(1, .5f), new Vector2(1, .5f), new Vector2(-16, 40), new Vector2(CardView.Width + 40, CardView.Height + 90));
            var enOutline = enactedRt.gameObject.AddComponent<Outline>();
            enOutline.effectColor = UiKit.Ink;
            enOutline.effectDistance = new Vector2(2, -2);
            enactedLabel = UiKit.Label(enactedRt, "ENACTED", UiKit.Body, UiKit.Dominant, TextAnchor.MiddleCenter, FontStyle.Bold);
            UiKit.Place((RectTransform)enactedLabel.transform, new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(0, -10), new Vector2(CardView.Width + 20, 36));
            enactedCard = CardView.Create(enactedRt, "EnactedCard");
            var ecRt = (RectTransform)enactedCard.transform;
            ecRt.anchorMin = ecRt.anchorMax = new Vector2(.5f, 0f);
            ecRt.pivot = new Vector2(.5f, 0f);
            ecRt.anchoredPosition = new Vector2(0, 16);
            enactedRt.gameObject.SetActive(false);

            // Show Your Hand's reveal (top-right, under the HELP/SETTINGS/LEAVE bar): public to everyone,
            // not just a log line that scrolls past unnoticed.
            shownHandRt = UiKit.Box(Root, "ShownHand", UiKit.Fade(UiKit.Paper, .96f));
            UiKit.Place(shownHandRt, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-16, -92), new Vector2(420, 120));
            var shOutline = shownHandRt.gameObject.AddComponent<Outline>();
            shOutline.effectColor = UiKit.Ink;
            shOutline.effectDistance = new Vector2(2, -2);
            shownHandText = UiKit.Label(shownHandRt, "", UiKit.Small, UiKit.Ink, TextAnchor.UpperLeft);
            UiKit.AutoHeight(shownHandRt, 14, 10);
            shownHandRt.gameObject.SetActive(false);

            // Game over.
            overlay = UiKit.Box(Root, "GameOver", UiKit.Fade(UiKit.Paper, .96f));
            UiKit.Place(overlay, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0, 141), new Vector2(980, 380));
            var oo = overlay.gameObject.AddComponent<Outline>();
            oo.effectColor = UiKit.Ink;
            oo.effectDistance = new Vector2(3, -3);
            overTitle = UiKit.Label(overlay, "", UiKit.Title, UiKit.Dominant, TextAnchor.MiddleCenter, FontStyle.Bold);
            UiKit.Place((RectTransform)overTitle.transform, new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(0, -16), new Vector2(920, 80));
            overBody = UiKit.Label(overlay, "", UiKit.Body, UiKit.Ink, TextAnchor.UpperCenter);
            UiKit.Place((RectTransform)overBody.transform, new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(0, -104), new Vector2(920, 170));
            overMenuButton = UiKit.MakeButton(overlay, "BACK TO LOBBY", UiKit.Dominant, () => c.ReturnToLobby(), UiKit.Body, new Vector2(400, 76));
            UiKit.Place((RectTransform)overMenuButton.transform, new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(0, 20), new Vector2(400, 76));
            overlay.gameObject.SetActive(false);
            panel.gameObject.SetActive(false);
            Root.gameObject.SetActive(false);
            feedback = controller.GetComponent<FeedbackMoments>();
            feedback.Bind(Root, statusRt, enactedCard);
        }

        public void Begin(IPlayerSession s)
        {
            feedback.Clear();
            session = s;
            localGame = s as GameSession;
            s.Updated += () => dirty = true;
            s.Refused += reason => { Toast(reason); dirty = true; };
            selectedHand = selectedPanel = -1;
            shownDecisionId = -1;
            shownEnactedSeq = -1;
            enactedRt.gameObject.SetActive(false);
            shownShownHandSeq = -1;
            shownHandRt.gameObject.SetActive(false);
            discardClickCount = 0;
            discardClickRound = -1;
            adminUnlocked = false;
            adminButton.gameObject.SetActive(false);
            adminPanel.gameObject.SetActive(false);
            Root.gameObject.SetActive(true);
            dirty = true;
        }

        public void End() { feedback.Clear(); Root.gameObject.SetActive(false); session = null; localGame = null; }

        public void Tick()
        {
            if (toastRt.gameObject.activeSelf && Time.unscaledTime > toastUntil) toastRt.gameObject.SetActive(false);
            if (session == null) return;
            if (dirty) { dirty = false; Rebuild(); if (adminPanel.gameObject.activeSelf) RefreshAdminPanel(); }
            PositionDiscardHitArea();
            if (enactedRt.gameObject.activeSelf && Time.unscaledTime > enactedUntil) enactedRt.gameObject.SetActive(false);
            if (shownHandRt.gameObject.activeSelf && Time.unscaledTime > shownHandUntil) shownHandRt.gameObject.SetActive(false);
        }

        /// <summary>For screenshots: mark a hand card / panel card as selected.</summary>
        public void DebugSelect(int handIndex, int panelIndex)
        {
            selectedHand = handIndex;
            selectedPanel = panelIndex;
            Rebuild();
        }

        public void DebugToast(string message) { Toast(message); }
        public void ShowToast(string message) { Toast(message); }

        /// <summary>For screenshots/tests: skip the 10-click unlock and open the admin panel directly.</summary>
        public void DebugUnlockAdmin() { adminUnlocked = true; adminButton.gameObject.SetActive(true); ShowAdmin(); }
        public void DebugOpenRolePicker(int playerId) { OpenRolePicker(playerId); }

        private void Toast(string message)
        {
            if (string.IsNullOrEmpty(message)) return;
            toastText.text = message;
            feedback.Tone(150, .16f);
            toastUntil = Time.unscaledTime + 2.6f;
            toastRt.gameObject.SetActive(true);
            toastRt.SetAsLastSibling();
        }

        // ------------------------------------------------------------------ rebuild from the snapshot

        private void Rebuild()
        {
            snap = session.Snapshot();
            var d = snap.YourDecision;
            // Already answered, waiting for the host's next update: show it as "waiting", not as a second chance to click.
            if (d != null && d.Id == answeredDecisionId) d = null;
            c.Table.SetCandidates(d != null && d.Type == OptionType.Player ? d.PlayerIds : null);
            c.Table.Refresh(snap);

            UpdateRole();
            logText.text = string.Join("\n", snap.Log);
            recentCardsText.text = "RECENT CARDS: " + (snap.EnactedHistory.Count == 0 ? "-" : string.Join("  >  ", snap.EnactedHistory.Select(c => CardInfo.Title(c.Effect))));
            UpdateStatus(d);
            UpdateHand(d);
            UpdatePanel(d);
            UpdateOverlay();
            UpdateEnacted();
            UpdateShownHand();
            feedback.Observe(snap);
        }

        private void UpdateRole()
        {
            var you = snap.Find(snap.ViewerId);
            if (you == null || !snap.YourRole.HasValue) { roleText.text = ""; return; }
            var role = snap.YourRole.Value;
            var team = RoleInfo.FactionOf(role);
            string state = you.Alive ? (you.Revealed ? "revealed to everyone" : "secret") : "executed";
            roleText.text = "<b>YOU ARE THE " + role.ToString().ToUpperInvariant() + "</b>  (" + team + ", " + state + ")\n" + RoleInfo.AbilityText(role);
            roleText.color = UiKit.Ink;
        }

        private void UpdateStatus(Decision d)
        {
            statusText.color = UiKit.Ink;
            var tb = snap.Find(snap.ThronebearerId);
            string info = "Round " + snap.Round + "  |  " + snap.Players.Count(p => p.Alive) + " alive  |  Thronebearer: " + (tb != null ? tb.Name : "-");
            if (snap.Result != null) { statusText.text = "GAME OVER  |  " + info; statusBg.color = UiKit.Fade(UiKit.Paper, .96f); return; }
            if (d != null)
            {
                statusText.text = info + "  |  YOUR TURN";
                statusBg.color = UiKit.Accent;
                statusText.color = UiKit.Ink;
            }
            else
            {
                var names = snap.WaitingOn.Select(id => snap.Find(id)).Where(p => p != null).Select(p => p.Name).ToArray();
                statusText.text = info + "  |  " + (names.Length == 0 ? "the court deliberates" : "waiting for " + string.Join(", ", names));
                statusBg.color = UiKit.Fade(UiKit.Paper, .96f);
            }
        }

        // ------------------------------------------------------------------ hand

        private bool IsHandDecision(Decision d)
        {
            return d != null && d.Type == OptionType.Card && (d.Kind == ChoiceKind.PlayCard || d.Kind == ChoiceKind.DiscardCard);
        }

        private void UpdateHand(Decision d)
        {
            if (d != null && d.Id != shownDecisionId && IsHandDecision(d)) selectedHand = -1;
            bool handMode = IsHandDecision(d);
            int n = snap.YourHand.Count;
            while (hand.Count < n)
            {
                var cv = CardView.Create(handRoot, "HandCard");
                cv.Clicked += OnHandClick;
                var rt = (RectTransform)cv.transform;
                rt.anchorMin = rt.anchorMax = new Vector2(.5f, 0f);
                rt.pivot = new Vector2(.5f, 0f);
                hand.Add(cv);
            }
            while (hand.Count > n) { UiKit.Kill(hand[hand.Count - 1].gameObject); hand.RemoveAt(hand.Count - 1); }
            if (selectedHand >= n) selectedHand = -1;

            float spacing = n <= 1 ? 0 : Mathf.Min(CardView.Width + 16f, (1000f - CardView.Width) / (n - 1));
            for (int i = 0; i < n; i++)
            {
                var cv = hand[i];
                cv.Index = i;
                cv.Set(snap.YourHand[i], snap.RoundBlind);
                cv.SetState(handMode || d == null, handMode && i == selectedHand);
                ((RectTransform)cv.transform).anchoredPosition = new Vector2((i - (n - 1) / 2f) * spacing, 6);
            }
        }

        private void OnHandClick(CardView cv)
        {
            var d = snap.YourDecision;
            if (d != null && d.Id == answeredDecisionId) return;    // already answered, the host has not caught up yet
            if (d == null)
            {
                // Not your turn: ask the host, which explains exactly why it is refused.
                var r = session.Submit(-1, cv.Index);
                if (!r.Ok) Toast(r.Reason);
                return;
            }
            if (!IsHandDecision(d)) { Toast("Finish the current choice first."); return; }
            selectedHand = selectedHand == cv.Index ? -1 : cv.Index;
            dirty = true;
        }

        // ------------------------------------------------------------------ decision panel

        private void UpdatePanel(Decision d)
        {
            if (d == null || snap.Result != null)
            {
                panel.gameObject.SetActive(false);
                shownDecisionId = -1;
                shownDecision = null;
                return;
            }
            panel.gameObject.SetActive(true);
            if (d.Id != shownDecisionId) BuildPanel(d);
            shownDecision = d;

            // Selection state for the current mode.
            if (IsHandDecision(d))
                confirm.interactable = selectedHand >= 0;
            else if (d.Type == OptionType.Card)
            {
                for (int i = 0; i < panelCards.Count; i++) panelCards[i].SetState(true, i == selectedPanel);
                confirm.interactable = selectedPanel >= 0;
            }
        }

        private void BuildPanel(Decision d)
        {
            shownDecisionId = d.Id;
            selectedPanel = -1;
            for (int i = panelBody.childCount - 1; i >= 0; i--) UiKit.Kill(panelBody.GetChild(i).gameObject);
            panelCards.Clear();
            promptText.text = d.Prompt.ToUpperInvariant();
            confirm.gameObject.SetActive(false);

            if (IsHandDecision(d))
            {
                Resize(760, 230);
                string blindHandNote = d.Blind ? " Mead is in effect: you can't see your own cards, pick a position blind." : "";
                subText.text = (d.Kind == ChoiceKind.DiscardCard ? "Click a card in your hand to select it, then confirm." : "Click a card in your hand to select it, then press play.") + blindHandNote;
                confirm.gameObject.SetActive(true);
                UiKit.SetButtonText(confirm, d.Kind == ChoiceKind.DiscardCard ? "DISCARD THIS CARD" : "PLAY THIS CARD");
                confirm.interactable = false;
            }
            else if (d.Type == OptionType.Card)
            {
                Resize(Mathf.Clamp(120 + d.Cards.Count * 210, 980, 1300), 500);   // 940-wide prompt and subtext must fit
                bool keep = d.Kind == ChoiceKind.KeepCard;
                string blindNote = d.Blind ? " Mead is in effect: you're choosing blind, you can't see what it is." : "";
                subText.text = (keep ? "You are the Trusted Advisor. Pick a card to pass to the King (two go through, one at a time)."
                                    : "Pick the card that will happen.") + blindNote;
                confirm.gameObject.SetActive(true);
                UiKit.SetButtonText(confirm, keep ? "FILTER: PASS THIS CARD" : "ENACT THIS CARD");
                confirm.interactable = false;
                const float scale = 0.85f;
                float w = CardView.Width * scale + 16;
                for (int i = 0; i < d.Cards.Count; i++)
                {
                    var cv = CardView.Create(panelBody, "PanelCard");
                    cv.Index = i;
                    cv.Flat = true;
                    cv.Set(d.Cards[i], d.Blind);
                    cv.Clicked += OnPanelCardClick;
                    var rt = (RectTransform)cv.transform;
                    rt.anchorMin = rt.anchorMax = new Vector2(.5f, .5f);
                    rt.pivot = new Vector2(.5f, .5f);
                    rt.localScale = new Vector3(scale, scale, 1);
                    rt.anchoredPosition = new Vector2((i - (d.Cards.Count - 1) / 2f) * w, 18);
                    panelCards.Add(cv);
                    string note = i < d.Notes.Count ? d.Notes[i] : "";
                    if (!string.IsNullOrEmpty(note))
                    {
                        var t = UiKit.Label(panelBody, note, UiKit.Small, UiKit.Ink, TextAnchor.UpperCenter);
                        UiKit.Place((RectTransform)t.transform, new Vector2(.5f, .5f), new Vector2(.5f, 1f), new Vector2((i - (d.Cards.Count - 1) / 2f) * w, 16 - CardView.Height * scale / 2f), new Vector2(w, 26));
                    }
                }
            }
            else if (d.Type == OptionType.Player)
            {
                Resize(1000, 230 + (d.PlayerIds.Count + 2) / 3 * 90);
                subText.text = d.Kind == ChoiceKind.TrustedAdvisor
                    ? "Every other player plays a card for them. They pass two to you."
                    : "Choose a player. They are highlighted on the table.";
                var grid = UiKit.Rect(panelBody, "Grid");
                UiKit.Stretch(grid);
                var g = grid.gameObject.AddComponent<GridLayoutGroup>();
                g.cellSize = new Vector2(280, 76);
                g.spacing = new Vector2(16, 14);
                g.childAlignment = TextAnchor.MiddleCenter;
                foreach (var id in d.PlayerIds)
                {
                    var p = snap.Find(id);
                    int pid = id;
                    string label = p.Name + (p.IsBot && !p.Name.StartsWith("Bot") ? " [bot]" : "") + (p.Role.HasValue && p.Revealed ? "\n" + p.Role.Value : "");
                    var b = UiKit.MakeButton(grid, label, p.Revealed && p.Role.HasValue ? TableView.TeamColor(p.Role.Value) : UiKit.Ink, null, UiKit.Body, new Vector2(280, 76));
                    b.gameObject.AddComponent<Outline>().effectColor = UiKit.Ink;
                    b.onClick.AddListener(() => Send(d, IndexOfPlayer(d, pid), b));
                }
            }
            else // yes / no
            {
                Resize(820, 330);
                string ability = snap.YourRole.HasValue ? RoleInfo.AbilityText(snap.YourRole.Value) : "";
                subText.text = ability;
                var row = UiKit.HStack(panelBody, "YesNo", 30);
                UiKit.Stretch((RectTransform)row.transform);
                var yes = UiKit.MakeButton(row.transform, "YES, USE IT", UiKit.Dominant, null, UiKit.Body, new Vector2(340, 90));
                var no = UiKit.MakeButton(row.transform, "NOT NOW", UiKit.Ink, null, UiKit.Body, new Vector2(340, 90));
                yes.onClick.AddListener(() => Send(d, 0, yes));
                no.onClick.AddListener(() => Send(d, 1, no));
            }
        }

        private static int IndexOfPlayer(Decision d, int playerId) { return d.PlayerIds.IndexOf(playerId); }

        private void Resize(float w, float h) { panel.sizeDelta = new Vector2(w, h); }

        private void OnPanelCardClick(CardView cv)
        {
            selectedPanel = selectedPanel == cv.Index ? -1 : cv.Index;
            dirty = true;
        }

        private void OnConfirm()
        {
            var d = snap != null ? snap.YourDecision : null;
            if (d != null && d.Id == answeredDecisionId) return;
            if (d == null) { Toast("It isn't your turn."); return; }
            int index = IsHandDecision(d) ? selectedHand : selectedPanel;
            if (index < 0) { Toast("Select a card first."); return; }
            Send(d, index);
        }

        private void Send(Decision d, int index, Button pressed = null)
        {
            answeredDecisionId = d.Id;
            // Copies are taken before Submit: a local game moves on inside that call.
            Component chosen = pressed;
            if (IsHandDecision(d)) chosen = index < hand.Count ? hand[index] : null;
            else if (d.Type == OptionType.Card) chosen = index < panelCards.Count ? panelCards[index] : null;
            var ghost = d.Kind == ChoiceKind.EnactCard ? null : feedback.Ghost(chosen);   // the Choice moment moves the enacted card
            var rejected = d.Kind == ChoiceKind.EnactCard ? panelCards.Where((cv, i) => i != index).Select(cv => feedback.Ghost(cv)).ToList() : new List<RectTransform>();
            var r = session.Submit(d.Id, index);
            if (!r.Ok)   // not sent: let the player try again
            {
                Toast(r.Reason);
                answeredDecisionId = -1;
                foreach (var g in rejected.Concat(new[] { ghost })) if (g != null) UiKit.Kill(g.gameObject);
            }
            else
            {
                // A card flies off (up to the table, or down when discarded); a button swells in place.
                feedback.Send(ghost, pressed != null ? Vector2.zero : new Vector2(0, d.Kind == ChoiceKind.DiscardCard ? -160 : 220), pressed != null ? 1.18f : .8f);
                foreach (var g in rejected) feedback.Send(g, Vector2.zero, 1f);
            }
            selectedHand = selectedPanel = -1;
            dirty = true;
        }

        // ------------------------------------------------------------------ enacted card

        private void UpdateEnacted()
        {
            if (snap.LastEnacted == null || snap.EnactedSeq == shownEnactedSeq) return;
            shownEnactedSeq = snap.EnactedSeq;
            enactedCard.Set(snap.LastEnacted);
            enactedCard.SetState(false, false);
            enactedUntil = Time.unscaledTime + 4.5f;
            enactedRt.gameObject.SetActive(true);
            enactedRt.SetAsLastSibling();
        }

        private void UpdateShownHand()
        {
            if (string.IsNullOrEmpty(snap.ShownHandOwner) || snap.ShownHandSeq == shownShownHandSeq) return;
            shownShownHandSeq = snap.ShownHandSeq;
            string cards = snap.ShownHandCards.Count == 0 ? "(empty hand)" : string.Join("\n", snap.ShownHandCards.Select(c => "- " + CardInfo.Title(c.Effect)));
            shownHandText.text = (snap.ShownHandOwner + "'S HAND").ToUpperInvariant() + "\n" + cards;
            shownHandUntil = Time.unscaledTime + 6f;
            shownHandRt.gameObject.SetActive(true);
            shownHandRt.SetAsLastSibling();
        }

        // ------------------------------------------------------------------ game over

        private void UpdateOverlay()
        {
            if (snap.Result == null) { overlay.gameObject.SetActive(false); return; }
            overlay.gameObject.SetActive(true);
            overlay.SetAsLastSibling();
            string who = snap.Result.Winner == Winner.Draw ? "NOBODY WINS" : snap.Result.Winner.ToString().ToUpperInvariant() + " WIN";
            if (snap.Result.Winner == Winner.Jester) who = "THE JESTER WINS";
            overTitle.text = who;
            var winners = snap.WinnerIds.Select(id => snap.Find(id)).Where(p => p != null).Select(p => p.Name + " (" + p.Role + ")").ToArray();
            var you = snap.Find(snap.ViewerId);
            string result = you != null && you.IsWinner ? "You won!" : "You lost.";
            var jester = snap.Result.Winner == Winner.Jester ? snap.WinnerIds.Select(id => snap.Find(id)).FirstOrDefault(p => p != null) : null;
            overBody.text = (jester != null ? FeedbackMoments.JesterText(jester.Name) : snap.Result.Reason) + "\n\nWinners: " + (winners.Length == 0 ? "none" : string.Join(", ", winners)) + "\n" + result;

            // Only the host (or an offline device) can start a new round; a joined phone just waits for it.
            bool isClient = c.Client != null;
            overMenuButton.interactable = !isClient;
            UiKit.SetButtonText(overMenuButton, isClient ? "WAITING FOR HOST..." : "BACK TO LOBBY");
        }

        // ------------------------------------------------------------------ admin cheats

        private static readonly Role[] AllRoles = (Role[])Enum.GetValues(typeof(Role));

        /// <summary>Tracks the discard pile's fixed world position onto the (possibly resized/rescaled)
        /// canvas every frame, so the invisible hit button always sits over the pile on screen.</summary>
        private void PositionDiscardHitArea()
        {
            Vector2 screenPt = c.Cam.WorldToScreenPoint(TableView.DiscardPilePos);
            Camera uiCam = c.Canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : c.Cam;
            Vector2 local;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(Root, screenPt, uiCam, out local))
                discardHitArea.anchoredPosition = local;
        }

        private void OnDiscardPileClicked()
        {
            if (adminUnlocked || session == null || localGame == null) return;   // already unlocked, or nothing to cheat on (joined phone)
            int round = localGame.Game.Round;
            if (round != discardClickRound) { discardClickRound = round; discardClickCount = 0; }
            if (++discardClickCount < 10) return;
            adminUnlocked = true;
            adminButton.gameObject.SetActive(true);
            Toast("Admin cheats unlocked.");
        }

        private void BuildAdminPanel()
        {
            adminPanel = UiKit.Box(Root, "AdminPanel", UiKit.Ink);
            UiKit.Stretch(adminPanel);
            var card = UiKit.Box(adminPanel, "Card", UiKit.Fade(UiKit.Paper, .98f));
            card.gameObject.AddComponent<Outline>().effectColor = UiKit.Ink;
            UiKit.Place(card, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(1500, 940));

            var title = UiKit.Label(card, "ADMIN CHEATS", UiKit.Title, UiKit.Dominant, TextAnchor.MiddleCenter, FontStyle.Bold);
            UiKit.Place((RectTransform)title.transform, new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(0, -20), new Vector2(900, 60));

            var viewport = UiKit.Box(card, "Viewport", UiKit.Paper);
            UiKit.Place(viewport, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0, 30), new Vector2(1440, 760));
            viewport.gameObject.AddComponent<RectMask2D>();
            var content = UiKit.Rect(viewport, "Content");
            content.anchorMin = new Vector2(0, 1); content.anchorMax = new Vector2(1, 1); content.pivot = new Vector2(.5f, 1);
            content.sizeDelta = Vector2.zero;
            var v = content.gameObject.AddComponent<VerticalLayoutGroup>();
            v.spacing = 10; v.padding = new RectOffset(16, 16, 16, 16);
            v.childControlWidth = true; v.childControlHeight = true; v.childForceExpandWidth = true; v.childForceExpandHeight = false;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.content = content; scroll.viewport = viewport; scroll.horizontal = false; scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped; scroll.scrollSensitivity = 40;
            adminList = content;

            var close = UiKit.MakeButton(card, "CLOSE", UiKit.Dominant, () => HideAdmin(), UiKit.Body, new Vector2(240, 60));
            UiKit.Place((RectTransform)close.transform, new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(0, 24), new Vector2(240, 60));

            // Role picker: a small overlay that pops up over the admin card when you click a player's role,
            // listing every role as its own button (built once, up front, since the role list is fixed -
            // only rolePickerTargetId changes at click time, read fresh by each button's own handler).
            rolePickerRt = UiKit.Box(adminPanel, "RolePicker", UiKit.Fade(UiKit.Paper, .98f));
            UiKit.Place(rolePickerRt, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(760, 560));
            var rpOutline = rolePickerRt.gameObject.AddComponent<Outline>();
            rpOutline.effectColor = UiKit.Ink;
            rpOutline.effectDistance = new Vector2(3, -3);
            var rpTitle = UiKit.Label(rolePickerRt, "CHOOSE A ROLE", UiKit.Body, UiKit.Dominant, TextAnchor.MiddleCenter, FontStyle.Bold);
            UiKit.Place((RectTransform)rpTitle.transform, new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(0, -16), new Vector2(700, 50));
            var rpGrid = UiKit.Rect(rolePickerRt, "Grid");
            UiKit.Place(rpGrid, new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(0, -76), new Vector2(720, 400));
            var g = rpGrid.gameObject.AddComponent<GridLayoutGroup>();
            g.cellSize = new Vector2(230, 56);
            g.spacing = new Vector2(10, 10);
            g.childAlignment = TextAnchor.UpperCenter;
            foreach (var role in AllRoles)
            {
                var r = role;
                UiKit.MakeButton(rpGrid, r.ToString(), UiKit.Ink, () =>
                {
                    if (rolePickerTargetId < 0) return;
                    localGame.Game.AdminSetRole(rolePickerTargetId, r);
                    CloseRolePicker();
                }, UiKit.Small, new Vector2(230, 56));
            }
            var rpCancel = UiKit.MakeButton(rolePickerRt, "CANCEL", UiKit.Dominant, () => CloseRolePicker(), UiKit.Body, new Vector2(240, 60));
            UiKit.Place((RectTransform)rpCancel.transform, new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(0, 20), new Vector2(240, 60));
            rolePickerRt.gameObject.SetActive(false);

            adminPanel.gameObject.SetActive(false);
        }

        private void ShowAdmin() { adminPanel.gameObject.SetActive(true); adminPanel.SetAsLastSibling(); RefreshAdminPanel(); }
        private void HideAdmin() { adminPanel.gameObject.SetActive(false); CloseRolePicker(); }
        private void OpenRolePicker(int playerId) { rolePickerTargetId = playerId; rolePickerRt.gameObject.SetActive(true); rolePickerRt.SetAsLastSibling(); }
        private void CloseRolePicker() { rolePickerTargetId = -1; rolePickerRt.gameObject.SetActive(false); }

        private void RefreshAdminPanel()
        {
            var game = localGame.Game;
            for (int i = adminList.childCount - 1; i >= 0; i--) UiKit.Kill(adminList.GetChild(i).gameObject);

            // Force a pending decision, for any seat, regardless of whose turn it actually is.
            var pending = localGame.Seats.Where(s => s.Pending != null).ToList();
            if (pending.Count > 0)
            {
                var head = UiKit.Label(adminList, "FORCE A DECISION", UiKit.Body, UiKit.Dominant, TextAnchor.UpperLeft, FontStyle.Bold);
                UiKit.Size(head, 1380, 36);
                foreach (var seat in pending)
                {
                    var d = seat.Pending;
                    var p = game.Players[seat.PlayerId];
                    var row = UiKit.VStack(adminList, "Pending " + seat.PlayerId, 6, TextAnchor.UpperLeft);
                    UiKit.Size(row, 1380, 110);
                    var label = UiKit.Label(row.transform, p.Name + ": " + d.Prompt, UiKit.Small, UiKit.Ink, TextAnchor.UpperLeft);
                    UiKit.Size(label, 1380, 30);
                    var opts = UiKit.HStack(row.transform, "Opts", 10, TextAnchor.UpperLeft);
                    UiKit.Size(opts, 1380, 60);
                    for (int i = 0; i < d.OptionCount; i++)
                    {
                        string optLabel = d.Type == OptionType.Player ? game.Players[d.PlayerIds[i]].Name
                            : d.Type == OptionType.Card ? CardInfo.Title(d.Cards[i].Effect)
                            : i == 0 ? "YES" : "NO";
                        int idx = i;
                        UiKit.MakeButton(opts.transform, optLabel, UiKit.Ink, () => game.AdminForceSubmit(seat, idx), UiKit.Small, new Vector2(220, 56));
                    }
                }
            }

            var roleHead = UiKit.Label(adminList, "PLAYERS", UiKit.Body, UiKit.Dominant, TextAnchor.UpperLeft, FontStyle.Bold);
            UiKit.Size(roleHead, 1380, 36);
            foreach (var p in game.Players)
            {
                var row = UiKit.HStack(adminList, "Player " + p.Id, 16, TextAnchor.MiddleLeft);
                UiKit.Size(row, 1380, 64);
                var nameLabel = UiKit.Label(row.transform, p.Name + (p.Alive ? "" : " (dead)"), UiKit.Small, UiKit.Ink, TextAnchor.MiddleLeft);
                UiKit.Size(nameLabel, 280, 56);
                int pid = p.Id;
                var roleBtn = UiKit.MakeButton(row.transform, p.Role.ToString(), UiKit.Ink, () => OpenRolePicker(pid), UiKit.Small, new Vector2(260, 56));
                var revealBtn = UiKit.MakeButton(row.transform, p.Revealed ? "REVEALED" : "REVEAL", p.Revealed ? UiKit.Ink : UiKit.Dominant, () => game.AdminReveal(pid), UiKit.Small, new Vector2(200, 56));
                revealBtn.interactable = !p.Revealed;
            }
        }
    }
}
