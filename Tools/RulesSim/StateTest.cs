using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using KingsCourt.Core;

// RulesSim state: loads Assets/Resources/pinned_state.json, checks every field, plays it out with bots.
internal static class StateTest
{
    private static int failures;
    private static readonly JsonSerializerOptions Json = new JsonSerializerOptions { IncludeFields = true };

    private static void Expect(bool ok, string what) { if (!ok) { failures++; Console.WriteLine("FAIL " + what); } }

    private static List<IPlayerAgent> Bots(int n, int seed)
    {
        return Enumerable.Range(0, n).Select(i => (IPlayerAgent)new RandomAgent(seed * 100 + i)).ToList();
    }

    private static object Private(Game g, string field)
    {
        return typeof(Game).GetField(field, BindingFlags.NonPublic | BindingFlags.Instance).GetValue(g);
    }

    private static IEnumerable<string> Names(IEnumerable<ActionCard> cards) { return cards.Select(c => c.Effect.ToString()); }

    public static int Run()
    {
        string path = null;
        for (var dir = AppContext.BaseDirectory; dir != null && path == null; dir = Path.GetDirectoryName(dir))
        {
            var candidate = Path.Combine(dir, "Assets", "Resources", "pinned_state.json");
            if (File.Exists(candidate)) path = candidate;
        }
        if (path == null) { Console.WriteLine("FAIL pinned_state.json not found"); return 1; }
        string text = File.ReadAllText(path);
        var s = JsonSerializer.Deserialize<PinnedState>(text, Json);
        var g = Game.FromState(s, Bots(s.seats.Length, 1));

        var snap = GameSnapshot.For(g, -1, null, true);
        Expect(s.note.StartsWith("EXAMPLE") && s.seats.Length == 8 && s.round == 4, "example shape");
        Expect(snap.Round == s.round - 1 && g.Result == null, "round before play");
        Expect(snap.SeatCount == s.seats.Length, "seat count");
        for (int i = 0; i < s.seats.Length; i++)
        {
            var e = s.seats[i]; var a = snap.Players[i];
            Expect(a.Id == i && a.Seat == e.seat && a.Name == e.name && a.Role.ToString() == e.role, "identity " + i);
            Expect(a.Alive == e.alive && a.Revealed == e.revealed && g.Players[i].AbilityUsed == e.abilityUsed, "flags " + i);
            Expect(Names(g.Players[i].Hand).SequenceEqual(e.hand), "hand " + i);
        }
        Expect(snap.TrustedAdvisorId == s.trustedAdvisorId, "trusted advisor");
        Expect((int)Private(g, "lastThronebearerId") == s.lastThronebearerId, "last thronebearer");
        Expect((int)Private(g, "princeStreak") == s.princeStreak, "prince streak");
        Expect(Names(g.Deck).Reverse().SequenceEqual(s.deck), "deck order");
        Expect(g.Deck[g.Deck.Count - 1].Effect.ToString() == s.deck[0], "deck[0] is top");
        Expect(Names(g.Discard).SequenceEqual(s.discard), "discard");
        Expect(g.CountCards() == ActionCatalog.TotalCards(8), "card total");
        Expect(g.Players.SelectMany(p => p.Hand).Concat(g.Deck).Concat(g.Discard).Select(c => c.Id).Distinct().Count() == g.CountCards(), "card ids");

        Func<int, string> logOf = seed => { s.seed = seed; var x = Game.FromState(s, Bots(8, 1)); x.Run(); return string.Join("|", x.Log); };
        Expect(logOf(8) == logOf(8) && logOf(8) != logOf(9), "seed drives the game");
        s.seed = 8;
        g.PlayRound();
        Expect(g.Round == s.round, "first round played is state.round");

        for (int seed = 0; seed < 500; seed++)
        {
            s.seed = seed;
            var game = Game.FromState(s, Bots(8, seed));
            try
            {
                var r = game.Run();
                Expect(r != null && game.Round >= 4 && game.CountCards() == ActionCatalog.TotalCards(8), "full game seed " + seed);
            }
            catch (Exception e) { Expect(false, "seed " + seed + ": " + e); }
        }

        Rejects(text, x => x.seats[1].role = "Wizard", "unknown role");
        Rejects(text, x => x.seats[1].role = "1", "unknown role");
        Rejects(text, x => x.deck[0] = "Nope", "unknown card");
        Rejects(text, x => x.seats = x.seats.Take(4).ToArray(), "seat count");
        Rejects(text, x => x.seats[1].seat = x.seats[0].seat, "duplicate seat");
        Rejects(text, x => x.deck = x.deck.Skip(1).ToArray(), "missing");
        Rejects(text, x => x.round = 0, "round");

        Console.WriteLine(failures == 0 ? "STATE CHECKS PASSED (every field, 500 games to the end, 7 rejections)" : failures + " FAILURES");
        return failures == 0 ? 0 : 1;
    }

    private static void Rejects(string text, Action<PinnedState> damage, string expected)
    {
        var s = JsonSerializer.Deserialize<PinnedState>(text, Json);
        damage(s);
        try { Game.FromState(s, Bots(s.seats.Length, 1)); Expect(false, "accepted bad " + expected); }
        catch (ArgumentException e) { Expect(e.Message.Contains(expected), "message for " + expected + ": " + e.Message); }
    }
}
