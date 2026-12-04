using System;
using System.Collections.Generic;
using System.Linq;

namespace KingsCourt.Core
{
    /// <summary>A game pinned at a round boundary. Public fields only, so Unity's JsonUtility can fill it.
    /// A player's id is their index in seats[]. Role and card names are the Role / ActionEffect enum names.</summary>
    [Serializable]
    public sealed class PinnedState
    {
        public string note;
        public int seed;
        public int round = 1;               // the NEXT round to play
        public PinnedSeat[] seats;
        public int trustedAdvisorId = -1;   // last round's trusted advisor: index into seats[] (not a seat number), or -1
        public int lastThronebearerId = -1; // seats[] index of who held the throne at the START of the last round, or -1
        public int princeStreak;            // consecutive rounds the Prince has ended on the throne
        public string[] deck;               // deck[0] is the TOP (next card drawn)
        public string[] discard;            // oldest first
    }

    [Serializable]
    public sealed class PinnedSeat
    {
        public int seat;                    // 0 = throne
        public string name;
        public string role;
        public bool alive = true;
        public bool revealed;
        public bool abilityUsed;
        public string[] hand;
    }

    public sealed partial class Game
    {
        /// <summary>Builds a fresh game that continues at state.round. No setup steps run, so nothing is dealt.
        /// shortcut: effects pending into the next round and Medium borrowed-life timers load as cleared;
        /// add fields to PinnedState if a pinned post needs them.</summary>
        public static Game FromState(PinnedState state, IList<IPlayerAgent> playerAgents, BalanceConfig balance = null)
        {
            if (state == null) throw new ArgumentNullException("state");
            return new Game(state, playerAgents, balance ?? BalanceConfig.Current);
        }

        private Game(PinnedState state, IList<IPlayerAgent> playerAgents, BalanceConfig balance)
        {
            var seats = state.seats;
            int n = seats == null ? 0 : seats.Length;
            Check(n >= MinPlayers && n <= MaxPlayers, "seat count is " + n + ", must be " + MinPlayers + " to " + MaxPlayers);
            Check(playerAgents != null && playerAgents.Count == n, "one agent per seat is required (" + n + " seats)");
            Check(state.round >= 1 && state.round <= balance.MaxRounds, "round must be 1 to " + balance.MaxRounds);
            Check(state.trustedAdvisorId >= -1 && state.trustedAdvisorId < n, "trustedAdvisorId must be -1 or a seats[] index");
            Check(state.lastThronebearerId >= -1 && state.lastThronebearerId < n, "lastThronebearerId must be -1 or a seats[] index");
            Check(state.princeStreak >= 0 && state.princeStreak < balance.PrinceThroneRoundsToWin, "princeStreak must be 0 to " + (balance.PrinceThroneRoundsToWin - 1));

            Balance = balance;
            HandSize = balance.HandSize;
            RefillAtEndOfTurn = true;
            rng = new Random(state.seed);
            agents = playerAgents.ToArray();

            // Cards come out of a real deck, so ids stay unique and no card can exist more times than the box holds.
            var box = ActionCatalog.BuildDeck(n, balance);
            var takenSeats = new HashSet<int>();
            for (int i = 0; i < n; i++)
            {
                var s = seats[i];
                Check(s != null, "seats[" + i + "] is null");
                Check(s.seat >= 0 && s.seat < n, "seats[" + i + "].seat is " + s.seat + ", must be 0 to " + (n - 1));
                // Dead players may keep a stale seat number (see FindFreeSeat); the living may not share one.
                Check(!s.alive || takenSeats.Add(s.seat), "duplicate seat " + s.seat);
                var p = new Player(i, string.IsNullOrEmpty(s.name) ? "Player " + (i + 1) : s.name, ParseName<Role>(s.role, "role"), s.seat);
                p.Alive = s.alive;
                p.Revealed = s.revealed;
                p.AbilityUsed = s.abilityUsed;
                p.Hand.AddRange(TakeCards(box, s.hand));
                Check(s.alive || p.Hand.Count == 0, p.Name + " is dead but holds cards");
                Players.Add(p);
            }
            Check(takenSeats.Contains(ThroneSeat), "no living player on the throne (seat 0)");
            foreach (var role in new[] { Role.King, Role.Prince, Role.Nobleman })
                Check(Players.Count(p => p.Role == role) == 1, "exactly one " + role + " is required");
            foreach (var g in Players.GroupBy(p => p.Role))
                Check(g.Count() == (g.Key == Role.Lovers ? 2 : 1), "wrong number of " + g.Key + " cards: " + g.Count());
            Check(Players.Any(p => p.Alive && p.EffectiveFaction == Faction.Traitor), "every traitor is already dead: that game is over");

            Deck = TakeCards(box, state.deck);
            Deck.Reverse();   // the engine draws from the end of the list
            Discard.AddRange(TakeCards(box, state.discard));
            Check(box.Count == 0, box.Count + " card(s) missing from hands + deck + discard, e.g. " + (box.Count > 0 ? box[0].Effect.ToString() : ""));

            Round = state.round - 1;   // PlayRoundAsync increments before playing
            TrustedAdvisorId = state.trustedAdvisorId;
            lastThronebearerId = state.lastThronebearerId;
            princeStreak = state.princeStreak;
            Say("The court resumes at round " + state.round + ": " + n + " players.");
        }

        private static void Check(bool ok, string problem)
        {
            if (!ok) throw new ArgumentException("Pinned state: " + problem + ".");
        }

        private static T ParseName<T>(string name, string what) where T : struct
        {
            Check(Array.IndexOf(Enum.GetNames(typeof(T)), name) >= 0, "unknown " + what + " '" + name + "'");
            return (T)Enum.Parse(typeof(T), name);
        }

        private static List<ActionCard> TakeCards(List<ActionCard> box, string[] names)
        {
            var cards = new List<ActionCard>();
            foreach (var name in names ?? new string[0])
            {
                var effect = ParseName<ActionEffect>(name, "card");
                int i = box.FindIndex(c => c.Effect == effect);
                Check(i >= 0, "too many copies of card '" + name + "'");
                cards.Add(box[i]);
                box.RemoveAt(i);
            }
            return cards;
        }
    }
}
