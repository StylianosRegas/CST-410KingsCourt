using System.Collections.Generic;
using System.Linq;
using KingsCourt.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace KingsCourt.UnityLayer
{
    /// <summary>The Help panel: how a round works, every role, every card. Content comes straight from the rules code.</summary>
    public sealed class HelpPanel
    {
        public readonly RectTransform Root;
        private readonly RectTransform content;
        private readonly TMP_Text tabHint;

        public HelpPanel(Transform canvas)
        {
            Root = UiKit.Box(canvas, "HelpPanel", UiKit.Fade(UiKit.Ink, .6f));
            UiKit.Stretch(Root);
            var card = UiKit.Box(Root, "Card", UiKit.Fade(UiKit.Paper, .98f));
            card.gameObject.AddComponent<Outline>().effectColor = UiKit.Ink;
            UiKit.Place(card, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(1400, 900));

            var title = UiKit.Label(card, "HOW TO PLAY", UiKit.Title, UiKit.Dominant, TextAnchor.MiddleCenter, FontStyle.Bold);
            UiKit.Place((RectTransform)title.transform, new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(0, -20), new Vector2(900, 60));

            var tabs = UiKit.HStack(card, "Tabs", 14);
            UiKit.Place((RectTransform)tabs.transform, new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(0, -92), new Vector2(900, 60));
            UiKit.MakeButton(tabs.transform, "The Round", UiKit.Ink, () => ShowRound(), UiKit.Body, new Vector2(260, 56));
            UiKit.MakeButton(tabs.transform, "Roles", UiKit.Ink, () => ShowRoles(), UiKit.Body, new Vector2(260, 56));
            UiKit.MakeButton(tabs.transform, "Cards", UiKit.Ink, () => ShowCards(), UiKit.Body, new Vector2(260, 56));

            // Scrollable content area.
            var viewport = UiKit.Box(card, "Viewport", UiKit.Fade(UiKit.Ink, .05f));
            UiKit.Stretch(viewport, 30, 90, 30, 170);
            viewport.gameObject.AddComponent<RectMask2D>();
            content = UiKit.Rect(viewport, "Content");
            content.anchorMin = new Vector2(0, 1); content.anchorMax = new Vector2(1, 1); content.pivot = new Vector2(.5f, 1);
            content.anchoredPosition = Vector2.zero;
            // A fresh RectTransform defaults to sizeDelta (100, 100). Left unset, that made this stretched
            // content 100px wider than its own viewport mask (50px overflowing past each edge, every line,
            // not just wrapped ones) — the actual cause of the clipped "How to Play" text.
            content.sizeDelta = Vector2.zero;
            var v = content.gameObject.AddComponent<VerticalLayoutGroup>();
            v.spacing = 10; v.padding = new RectOffset(20, 20, 16, 16);
            v.childControlWidth = true; v.childControlHeight = true; v.childForceExpandWidth = true; v.childForceExpandHeight = false;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.content = content; scroll.viewport = viewport; scroll.horizontal = false; scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped; scroll.scrollSensitivity = 40;

            tabHint = UiKit.Label(card, "Scroll with the mouse wheel or by dragging.", UiKit.Small, UiKit.Ink, TextAnchor.MiddleCenter);
            UiKit.Place((RectTransform)tabHint.transform, new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(-250, 40), new Vector2(700, 34));

            UiKit.MakeButton(card, "CLOSE", UiKit.Dominant, () => Hide(), UiKit.Body, new Vector2(240, 60));
            var close = card.GetChild(card.childCount - 1) as RectTransform;
            UiKit.Place(close, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-30, 24), new Vector2(240, 60));

            ShowRound();
            Root.gameObject.SetActive(false);
        }

        public void Show() { Root.gameObject.SetActive(true); Root.SetAsLastSibling(); }
        public void Hide() { Root.gameObject.SetActive(false); }

        private void Clear()
        {
            for (int i = content.childCount - 1; i >= 0; i--) UiKit.Kill(content.GetChild(i).gameObject);
            content.anchoredPosition = Vector2.zero;
        }

        private void Paragraph(string head, string body)
        {
            if (head != null)
            {
                var h = UiKit.Label(content, head, UiKit.Body, UiKit.Dominant, TextAnchor.UpperLeft, FontStyle.Bold);
                UiKit.Size(h, 1200, 42);
            }
            UiKit.Label(content, body, UiKit.Body, UiKit.Ink, TextAnchor.UpperLeft);
        }

        public void ShowRound()
        {
            Clear();
            var b = BalanceConfig.Current;
            Paragraph("What you can do", "The eight verbs on the player aid, in its order.");
            Verb(1, "Play", "submit a card", SpriteFactory.CardBack, UiKit.Dominant);
            Verb(2, "Advisor", "name Trusted Advisor", SpriteFactory.Pawn, UiKit.Dominant);
            Verb(3, "Filter", "narrow to two", SpriteFactory.Ring, UiKit.Dominant);
            Verb(4, "Enact", "King resolves one", SpriteFactory.Icon(Role.King), UiKit.Dominant);
            Verb(5, "Execute", "remove a player", SpriteFactory.CategoryIcon(CardCategory.Execute), CardView.CategoryColor(CardCategory.Execute));
            Verb(6, "Reveal", "flip loyalty card", SpriteFactory.CategoryIcon(CardCategory.Reveal), CardView.CategoryColor(CardCategory.Reveal));
            Verb(7, "Swap", "change seat/throne", SpriteFactory.CategoryIcon(CardCategory.Seats), CardView.CategoryColor(CardCategory.Seats));
            Verb(8, "Cards", "draw or discard", SpriteFactory.CategoryIcon(CardCategory.Cards), CardView.CategoryColor(CardCategory.Cards));
            Paragraph("The goal",
                "Loyalists (purple) protect the King. They win when both Traitors, the Prince and the Nobleman, have been executed.\n" +
                "Traitors (green) win if the Prince sits on the throne for " + b.PrinceThroneRoundsToWin + " rounds in a row.\n" +
                "Chaos roles (dark) play for themselves. The Jester wins only by being executed. The Beggar counts as a Loyalist until he is revealed, then he joins the Traitors.");
            Paragraph("Every round",
                "1.  Advisor: the thronebearer (whoever sits on the throne) names a Trusted Advisor.\n" +
                "2.  Play: every other advisor submits one action card face down, all at the same time. The Trusted Advisor plays no card.\n" +
                "3.  Filter: the Trusted Advisor looks at every card played and passes " + b.CardsKept + " of them to the King. The rest are discarded.\n" +
                "4.  Enact: the thronebearer picks " + b.CardsEnacted + " of those to resolve. Everyone who played cards then draws back as many as they played, so hands return to " + b.HandSize + ".");
            // Build 8 (table change: Balance Surgery Nov 3, Operation 1, Rules Overhead): the spots the table
            // found people got wrong are now said out loud instead of implied.
            Paragraph("Things people forget",
                "The Trusted Advisor plays nothing. Their own hand never counts at the filter, even if they are the Jester or the Elder.\n" +
                "The thronebearer plays nothing. They never pass a card to the Trusted Advisor.\n" +
                "Refill is draw-back, not a flat \"draw a card\": you draw as many cards as you played.\n" +
                "If fewer than " + b.FilterChoices + " cards reach the Trusted Advisor, the top card of the draw pile is added until there are " + b.FilterChoices + ".\n" +
                "The same player cannot be Trusted Advisor two rounds in a row, unless a card names them.");
            Paragraph("Secret roles",
                "Your role is hidden until an action card reveals it. Revealed players get their role piece on the table. " +
                "A role's ability can only be used once it is revealed (the Medium's can be used while still hidden). The King is always revealed from the start, but is otherwise just another Loyalist - he can be executed like anyone else.");
            Paragraph("Dice and the deck",
                "\"Roll the die\" cards roll one face per seat. The seat that comes up is affected; an empty seat does nothing. " +
                "When the deck runs out, the discard pile is shuffled back in.");
            Paragraph("The game keeps you honest",
                "You can only act when it is your turn. You cannot play a second card in a round (only the Elder plays two), " +
                "and you cannot answer a question that was asked of someone else. If you try, the game tells you why and nothing happens. " +
                "If someone leaves, a bot takes their seat.");
        }

        private void Verb(int number, string verb, string meaning, Sprite icon, Color chip)
        {
            var row = UiKit.HStack(content, "Verb " + verb, 20, TextAnchor.MiddleLeft);
            UiKit.Size(row, 1200, 56);
            var box = UiKit.Box(row.transform, "Chip", chip);
            UiKit.Size(box, 56, 56);
            var img = UiKit.Rect(box, "Icon").gameObject.AddComponent<Image>();
            UiKit.Stretch(img.rectTransform, 6, 6, 6, 6);
            img.sprite = icon;
            img.color = UiKit.Paper;   // white masks would otherwise draw a sixth colour
            img.preserveAspect = true;
            var text = UiKit.Label(row.transform, number + "  <b>" + verb + "</b> - " + meaning, UiKit.Body, UiKit.Ink, TextAnchor.MiddleLeft);
            UiKit.Size(text, 900, 56);
        }

        public void ShowRoles()
        {
            Clear();
            foreach (var role in new[] { Role.King, Role.Queen, Role.Knight, Role.Elder, Role.CourtWizard, Role.Medium, Role.Prince, Role.Nobleman, Role.Prophet, Role.Jester, Role.Beggar, Role.Reaper, Role.Lovers })
            {
                var row = UiKit.HStack(content, "Role " + role, 20, TextAnchor.MiddleLeft);
                UiKit.Size(row, 1200, -1);   // height follows the wrapped text
                var disc = UiKit.Box(row.transform, "Disc", TableView.TeamColor(role));
                UiKit.Size(disc, 96, 96);
                disc.gameObject.AddComponent<Outline>().effectColor = UiKit.Ink;
                var iconRt = UiKit.Rect(disc, "Icon");
                UiKit.Stretch(iconRt, 8, 8, 8, 8);
                var img = iconRt.gameObject.AddComponent<Image>();
                img.sprite = SpriteFactory.Icon(role);
                img.preserveAspect = true;
                var team = RoleInfo.FactionOf(role);
                var text = UiKit.Label(row.transform, RoleInfo.DisplayName(role) + "  (" + team + ")\n" + RoleInfo.AbilityText(role), UiKit.Body, UiKit.Ink, TextAnchor.MiddleLeft);
                UiKit.Size(text, 900, -1);
            }
        }

        public void ShowCards()
        {
            Clear();
            Paragraph(null, "The action deck has " + ActionCatalog.TotalCards(5) + " cards (the deck is multiplied at " + BalanceConfig.Current.LargeTableMinPlayers + " or more players). Number in brackets = copies in the deck.");
            foreach (var e in ActionCatalog.Entries)
            {
                var cat = CardInfo.Category(e.Effect);
                var row = UiKit.HStack(content, "Card " + e.Effect, 16, TextAnchor.MiddleLeft);
                UiKit.Size(row, 1200, -1);
                var chip = UiKit.Box(row.transform, "Chip", CardView.CategoryColor(cat));
                UiKit.Size(chip, 340, 64);
                var t = UiKit.Label(chip, CardInfo.Title(e.Effect) + "  x" + ActionCatalog.CountOf(e.Effect), UiKit.Body, UiKit.Paper, TextAnchor.MiddleCenter, FontStyle.Bold);
                UiKit.Stretch((RectTransform)t.transform, 6, 2, 6, 2);
                var d = UiKit.Label(row.transform, e.Text, UiKit.Small, UiKit.Ink, TextAnchor.MiddleLeft);
                UiKit.Size(d, 820, -1);
            }
        }
    }
}
