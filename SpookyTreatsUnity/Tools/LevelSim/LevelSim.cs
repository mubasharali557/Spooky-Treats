// Level balancing simulator. Plays every level many times with two bots and calibrates score
// targets / objective counts to hit planned win-rate curves:
//   greedy bot - always takes the best-scoring swap (a strong player); planned win rate eases
//                from 100% at level 1 down to ~45% at level 50;
//   casual bot - takes a random legal swap (a brand-new player); levels 1-10 must also be beaten
//                by it often: 99% at level 1, then gently less.
// Build:  csc /out:LevelSim.exe LevelSim.cs ..\..\Assets\SpookyTreats\Scripts\Core\*.cs
// Run:    LevelSim.exe calibrate   (prints the tuned tables)
//         LevelSim.exe verify      (plays the shipped levels and reports win rates)
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using SpookyTreats.Core;

static class LevelSim
{
    const int Runs = 80;

    static int Main(string[] args)
    {
        string mode = args.Length > 0 ? args[0] : "verify";
        if (mode == "calibrate") Calibrate();
        else if (mode == "tests") return SelfTests();
        else Verify(args.Length > 1 ? int.Parse(args[1]) : Runs);
        return 0;
    }

    const int CasualRuns = 200;
    const int Level1MaxTarget = 1000;

    // Planned greedy-bot win rate per level: 100% at level 1 easing down to ~45% at level 50.
    static double PlannedWinRate(int level)
    {
        return Curve(level, new double[,] { { 1, 1.0 }, { 2, 0.98 }, { 5, 0.93 }, { 10, 0.86 }, { 25, 0.68 }, { 40, 0.55 }, { 50, 0.45 } });
    }

    // Planned casual-bot (random legal swaps) win rate for the beginner levels; 0 = no requirement.
    static double CasualWinRate(int level)
    {
        if (level > 10) return 0;
        return Curve(level, new double[,] { { 1, 0.99 }, { 2, 0.95 }, { 3, 0.9 }, { 5, 0.8 }, { 10, 0.6 } });
    }

    static double Curve(int level, double[,] keys)
    {
        for (int i = 0; i < keys.GetLength(0) - 1; i++)
        {
            if (level <= keys[i + 1, 0])
            {
                double t = (level - keys[i, 0]) / (keys[i + 1, 0] - keys[i, 0]);
                return keys[i, 1] + (keys[i + 1, 1] - keys[i, 1]) * t;
            }
        }
        return keys[keys.GetLength(0) - 1, 1];
    }

    class RunStats
    {
        public int Score;
        public int[] Collected = new int[8];
        public int Shuffles;
    }

    /// <summary>Plays all moves (greedy, or random legal swaps when casual; never stops early) and records the final state.</summary>
    static RunStats Play(LevelConfig level, int seed, bool[] wantColors, bool casual = false)
    {
        BoardModel board = level.CreateBoard(seed);
        MoveResolver resolver = new MoveResolver(board);
        resolver.PointScale = level.PointScale;
        RunStats stats = new RunStats();
        Random pick = new Random(seed * 31 + 7);
        for (int m = 0; m < level.Moves; m++)
        {
            List<Cell[]> moves = board.FindAllMoves();
            if (moves.Count == 0) { board.Shuffle(); stats.Shuffles++; continue; }
            if (casual)
            {
                Cell[] any = moves[pick.Next(moves.Count)];
                MoveResult cr = resolver.TrySwap(any[0], any[1]);
                stats.Score += cr.Score;
                for (int c = 0; c < 8; c++) stats.Collected[c] += cr.Collected[c];
                continue;
            }
            Cell[] best = moves[0];
            double bestValue = double.MinValue;
            foreach (Cell[] mv in moves)
            {
                BoardModel sim = board.Clone(pick.Next());
                MoveResult r = new MoveResolver(sim).TrySwap(mv[0], mv[1]);
                if (!r.Valid) continue;
                double value = r.Score + pick.NextDouble() * 5;
                for (int c = 0; c < wantColors.Length; c++)
                    if (wantColors[c]) value += r.Collected[c] * 45;
                if (value > bestValue) { bestValue = value; best = mv; }
            }
            MoveResult res = resolver.TrySwap(best[0], best[1]);
            if (!res.Valid) throw new Exception("Bot picked an invalid move on level " + level.Number);
            stats.Score += res.Score;
            for (int c = 0; c < 8; c++) stats.Collected[c] += res.Collected[c];
            if (res.Shuffled) stats.Shuffles++;
        }
        return stats;
    }

    static bool[] Wanted(LevelConfig level)
    {
        bool[] want = new bool[8];
        foreach (ObjectiveSpec o in level.Objectives) want[o.Color] = true;
        return want;
    }

    static bool ObjectivesMet(LevelConfig level, RunStats s, int[] counts)
    {
        for (int k = 0; k < level.Objectives.Count; k++)
            if (s.Collected[level.Objectives[k].Color] < counts[k]) return false;
        return true;
    }

    static void Calibrate()
    {
        List<LevelConfig> levels = LevelDatabase.Build(false);
        int[] targets = new int[levels.Count];
        int[][] objCounts = new int[levels.Count][];
        StringBuilder report = new StringBuilder();

        foreach (LevelConfig level in levels)
        {
            int i = level.Number - 1;
            double win = PlannedWinRate(level.Number);
            bool[] want = Wanted(level);
            List<RunStats> runs = new List<RunStats>();
            for (int r = 0; r < Runs; r++) runs.Add(Play(level, 1000 + r * 17 + level.Number * 7919, want));
            double casualWin = CasualWinRate(level.Number);
            List<RunStats> casualRuns = new List<RunStats>();
            if (casualWin > 0)
                for (int r = 0; r < CasualRuns; r++) casualRuns.Add(Play(level, 5000 + r * 31 + level.Number * 104729, want, true));

            // Objective counts: start near the median haul, then relax until enough runs meet them.
            int[] counts = new int[level.Objectives.Count];
            double objFactor = 0.62 + 0.25 * (level.Number - 1) / 49.0;
            for (int k = 0; k < counts.Length; k++)
            {
                int color = level.Objectives[k].Color;
                List<int> hauls = runs.Select(s => s.Collected[color]).OrderBy(v => v).ToList();
                int median = hauls[hauls.Count / 2];
                counts[k] = Math.Max(10, (int)(median * objFactor) / 5 * 5);
            }
            double needOk = Math.Min(0.97, win + 0.12);
            while (true)
            {
                double ok = runs.Count(s => ObjectivesMet(level, s, counts)) / (double)runs.Count;
                double casualOk = casualRuns.Count == 0 ? 1 : casualRuns.Count(s => ObjectivesMet(level, s, counts)) / (double)casualRuns.Count;
                bool casualFine = casualOk >= Math.Min(0.97, casualWin + 0.1);
                if ((ok >= needOk && casualFine) || counts.All(c => c <= 10)) break;
                for (int k = 0; k < counts.Length; k++) counts[k] = Math.Max(10, counts[k] - 5);
            }

            // Target: highest score that still lets the planned share of runs win.
            List<int> winnable = runs.Where(s => ObjectivesMet(level, s, counts)).Select(s => s.Score)
                .OrderByDescending(v => v).ToList();
            int needed = Math.Max(1, (int)Math.Ceiling(win * runs.Count));
            int target = winnable.Count >= needed ? winnable[needed - 1] : (winnable.Count > 0 ? winnable.Last() : 500);
            if (casualWin > 0)
            {
                // Beginner levels: the target must also suit a player who just takes any match they see.
                List<int> casualWinnable = casualRuns.Where(s => ObjectivesMet(level, s, counts)).Select(s => s.Score)
                    .OrderByDescending(v => v).ToList();
                int needC = Math.Max(1, (int)Math.Ceiling(casualWin * casualRuns.Count));
                int casualTarget = casualWinnable.Count >= needC ? casualWinnable[needC - 1] : (casualWinnable.Count > 0 ? casualWinnable.Last() : 500);
                target = Math.Min(target, casualTarget);
                if (level.Number == 1) target = Math.Min(target, Level1MaxTarget); // tutorial: tiny, friendly goal
            }
            target = Math.Max(500, target / 50 * 50);
            targets[i] = target;
            objCounts[i] = counts;

            double avg = runs.Average(s => s.Score);
            report.AppendLine(string.Format("L{0,2} c{1} m{2,2} avg {3,6:0} target {4,6} obj [{5}] plan {6:0%} shuffles {7:0.0}",
                level.Number, level.Colors, level.Moves, avg, target, string.Join(",", counts), win,
                runs.Average(s => s.Shuffles)));
        }

        Console.WriteLine(report.ToString());
        Console.WriteLine("        static readonly int[] TunedTargets =");
        Console.WriteLine("        {");
        for (int i = 0; i < targets.Length; i += 10)
            Console.WriteLine("            " + string.Join(", ", targets.Skip(i).Take(10).Select(t => t.ToString()).ToArray()) + ",");
        Console.WriteLine("        };");
        Console.WriteLine("        static readonly int[][] TunedObjectiveCounts =");
        Console.WriteLine("        {");
        for (int i = 0; i < objCounts.Length; i += 5)
        {
            IEnumerable<string> row = objCounts.Skip(i).Take(5).Select(c => "new int[] { " + string.Join(", ", c.Select(v => v.ToString()).ToArray()) + " }");
            Console.WriteLine("            " + string.Join(", ", row.ToArray()) + ",");
        }
        Console.WriteLine("        };");
    }

    /// <summary>Plays the shipped (tuned) levels with fresh seeds, through GameSession, and reports win rates.</summary>
    static void Verify(int runs)
    {
        List<LevelConfig> levels = LevelDatabase.All;
        int failures = 0;
        foreach (LevelConfig level in levels)
        {
            int wins = 0, stars = 0;
            bool[] want = Wanted(level);
            for (int r = 0; r < runs; r++)
            {
                int seed = 555 + r * 101 + level.Number * 13;
                GameSession s = new GameSession(level, seed);
                Random pick = new Random(seed);
                while (s.State == SessionState.Playing)
                {
                    List<Cell[]> moves = s.Board.FindAllMoves();
                    if (moves.Count == 0) throw new Exception("No moves on level " + level.Number + "\n" + s.Board.Dump());
                    Cell[] best = moves[0];
                    double bestValue = double.MinValue;
                    foreach (Cell[] mv in moves)
                    {
                        BoardModel sim = s.Board.Clone(pick.Next());
                        MoveResult mr = new MoveResolver(sim).TrySwap(mv[0], mv[1]);
                        double value = mr.Score + pick.NextDouble() * 5;
                        foreach (Objective o in s.Objectives)
                            if (!o.Done) value += mr.Collected[o.Color] * 45;
                        if (value > bestValue) { bestValue = value; best = mv; }
                    }
                    MoveResult res = s.Swap(best[0], best[1]);
                    if (!res.Valid) throw new Exception("Legal move rejected on level " + level.Number);
                }
                if (s.State == SessionState.Won) { wins++; stars += s.Stars; }
            }
            double rate = wins / (double)runs;
            double plan = PlannedWinRate(level.Number);
            string casualInfo = "";
            if (CasualWinRate(level.Number) > 0)
            {
                int cw = 0;
                for (int r = 0; r < CasualRuns; r++)
                {
                    int seed = 9001 + r * 7 + level.Number * 13;
                    GameSession cs = new GameSession(level, seed);
                    Random pick = new Random(seed);
                    while (cs.State == SessionState.Playing)
                    {
                        List<Cell[]> moves = cs.Board.FindAllMoves();
                        Cell[] mv = moves[pick.Next(moves.Count)];
                        cs.Swap(mv[0], mv[1]);
                    }
                    if (cs.State == SessionState.Won) cw++;
                }
                casualInfo = string.Format("  casual win {0,4:0%} (plan {1:0%})", cw / (double)CasualRuns, CasualWinRate(level.Number));
            }
            bool ok = wins > 0;
            if (!ok) failures++;
            Console.WriteLine(string.Format("Level {0,2} [{1,-9}] target {2,6} moves {3,2} colours {4} goals {5,-14} bot win {6,4:0%} (plan {7:0%}) avg stars {8:0.0}{9}",
                level.Number, level.DifficultyLabel, level.TargetScore, level.Moves, level.Colors,
                string.Join(" ", level.Objectives.Select(o => o.Color + "x" + o.Count).ToArray()),
                rate, plan, wins > 0 ? stars / (double)wins : 0, (ok ? "" : "  <-- UNWINNABLE") + casualInfo));
        }
        Console.WriteLine(failures == 0 ? "ALL 50 LEVELS WON BY BOT" : failures + " LEVEL(S) NEVER WON");
    }

    // ---------------- Rule tests (mirrors the Unity EditMode tests) ----------------
    static int failed;

    static void Check(bool cond, string name)
    {
        Console.WriteLine((cond ? "PASS " : "FAIL ") + name);
        if (!cond) failed++;
    }

    static BoardModel FromRows(int colors, params string[] rows)
    {
        int h = rows.Length, w = rows[0].Length;
        bool[,] mask = new bool[w, h];
        for (int r = 0; r < h; r++) for (int x = 0; x < w; x++) mask[x, h - 1 - r] = rows[r][x] != '#';
        BoardModel b = new BoardModel(mask, colors, 1);
        for (int r = 0; r < h; r++)
            for (int x = 0; x < w; x++)
            {
                char ch = rows[r][x];
                if (ch == '#') continue;
                if (ch == '*') b[x, h - 1 - r] = Piece.Rainbow;
                else if (ch >= 'a' && ch <= 'f') b[x, h - 1 - r] = new Piece(ch - 'a', SpecialType.LineH);
                else if (ch >= 'A' && ch <= 'F') b[x, h - 1 - r] = new Piece(ch - 'A', SpecialType.Bomb);
                else b[x, h - 1 - r] = new Piece(ch - '0', SpecialType.None);
            }
        return b;
    }

    static int SelfTests()
    {
        // Horizontal 3-match after a swap scores 60 and refills the board.
        BoardModel b = FromRows(5, "12040", "00120", "34201", "21430");
        MoveResolver res = new MoveResolver(b);
        MoveResult r = res.TrySwap(new Cell(2, 2), new Cell(2, 3));
        Check(r.Valid, "valid swap accepted");
        Check(r.Steps.Count >= 1 && r.Steps[0].Cleared.Count == 3, "three treats cleared");
        Check(r.Steps[0].Score == 60, "3-match scores 60");
        bool full = true;
        for (int x = 0; x < b.Width; x++) for (int y = 0; y < b.Height; y++) if (b[x, y].IsEmpty) full = false;
        Check(full, "board refilled after clear");

        // Swap that makes no match is rejected and board is unchanged.
        b = FromRows(5, "12340", "43021", "34201", "21430");
        string before = b.Dump();
        r = new MoveResolver(b).TrySwap(new Cell(0, 0), new Cell(1, 0));
        Check(!r.Valid && b.Dump() == before, "invalid swap reverted");

        // Non-adjacent swap rejected.
        r = new MoveResolver(b).TrySwap(new Cell(0, 0), new Cell(2, 0));
        Check(!r.Valid, "non-adjacent swap rejected");

        // Four in a row creates a line special at the swapped cell.
        b = FromRows(5, "34023", "00104", "21342", "43211");
        r = new MoveResolver(b).TrySwap(new Cell(2, 2), new Cell(2, 3));
        Check(r.Valid && r.Steps[0].Created.Count == 1 && r.Steps[0].Created[0].Piece.Special == SpecialType.LineH,
            "4-match creates line treat");

        // Five in a row creates a spirit orb.
        b = FromRows(5, "34043", "00100", "21342", "43211");
        r = new MoveResolver(b).TrySwap(new Cell(2, 2), new Cell(2, 3));
        Check(r.Valid && r.Steps[0].Created.Count == 1 && r.Steps[0].Created[0].Piece.Special == SpecialType.Rainbow,
            "5-match creates spirit orb");

        // L shape creates a bomb.
        List<MatchGroup> gs = MatchFinder.Find(FromRows(5, "02341", "04312", "03421", "00012"));
        Check(gs.Count == 1 && gs[0].Reward == SpecialType.Bomb, "L-shape earns bomb");

        // Line special clears its row.
        b = FromRows(5, "12040", "a0120", "34201", "21434");
        r = new MoveResolver(b).TrySwap(new Cell(2, 2), new Cell(2, 3));
        Check(r.Valid && r.Steps[0].Cleared.Count >= 5, "line treat clears row");

        // Orb swapped with a colour clears all of that colour.
        b = FromRows(5, "12342", "*1201", "34210", "21433");
        int ones = 0;
        for (int x = 0; x < b.Width; x++) for (int y = 0; y < b.Height; y++) if (b[x, y].Color == 1) ones++;
        r = new MoveResolver(b).TrySwap(new Cell(0, 2), new Cell(1, 2));
        Check(r.Valid && r.Collected[1] >= ones, "orb clears every treat of a colour");

        // Two specials swapped together fire a combined cross blast and the board stays full.
        b = FromRows(5, "12340", "ab021", "34201", "21430");
        r = new MoveResolver(b).TrySwap(new Cell(0, 2), new Cell(1, 2));
        bool cross = r.Valid && r.Steps.Count > 0 && r.Steps[0].Effects.Count > 0 && r.Steps[0].Effects[0].Type == EffectType.Cross;
        bool noGaps = true;
        for (int x = 0; x < b.Width; x++) for (int y = 0; y < b.Height; y++) if (b[x, y].IsEmpty) noGaps = false;
        Check(cross && noGaps && r.Steps[0].Cleared.Count >= 8, "special + special swap makes a cross blast");

        // Cascade multiplier: a second wave scores double.
        Check(ScoreRules.ApplyChain(60, 2) == 90 && ScoreRules.ApplyChain(60, 3) == 120 && ScoreRules.GroupScore(4) == 120, "chain multiplier and big-match score");

        // Session: win when target reached; lose when out of moves.
        LevelConfig lvl = new LevelConfig();
        lvl.Number = 1; lvl.Colors = 4; lvl.Moves = 3; lvl.TargetScore = 1;
        lvl.Layout = LevelDatabase.Layouts[0];
        GameSession s = new GameSession(lvl, 5);
        Cell ha, hb;
        s.Board.FindHint(out ha, out hb);
        s.Swap(ha, hb);
        Check(s.State == SessionState.Won && s.Stars == 3 && s.LeftoverBonus == 2 * ScoreRules.LeftoverMoveBonus, "win on target with stars and bonus");
        lvl.TargetScore = 1000000;
        s = new GameSession(lvl, 5);
        for (int i = 0; i < 3; i++) { s.Board.FindHint(out ha, out hb); s.Swap(ha, hb); }
        Check(s.State == SessionState.Lost && s.MovesLeft == 0, "lose when moves run out");
        s.Continue(GameSession.PotionMoves);
        Check(s.State == SessionState.Playing && s.MovesLeft == 5, "potion continue grants moves");

        // Progress save/load round trip.
        ProgressData p = new ProgressData();
        bool unlocked = p.RecordWin(1, 3, 4200);
        p.Boosters[2] = 7; p.SoundOn = false;
        ProgressData q = ProgressData.Deserialize(p.Serialize());
        Check(unlocked && q.UnlockedLevel == 2 && q.Stars[1] == 3 && q.BestScores[1] == 4200 && q.Boosters[2] == 7 && !q.SoundOn,
            "progress round-trips and unlocks next level");
        Check(ProgressData.Deserialize("garbage").UnlockedLevel == 1, "corrupt save falls back to fresh progress");

        // Every level loads, starts with no matches and has a legal move.
        bool allOk = true;
        foreach (LevelConfig l in LevelDatabase.All)
        {
            GameSession gs2 = new GameSession(l, l.BaseSeed);
            if (gs2.Board.HasAnyMatch() || !gs2.Board.HasPossibleMove() || l.TargetScore <= 0) allOk = false;
        }
        Check(allOk && LevelDatabase.All.Count == 50, "all 50 levels start valid");

        // Level 1 is a beginner level: hand-made board full of moves, tiny target, and even the
        // dumbest strategy (always the first legal swap) wins with more than half the moves left.
        LevelConfig l1 = LevelDatabase.Get(1);
        GameSession g1 = new GameSession(l1, 12345);
        bool easyStart = l1.StartBoard != null && g1.Board.FindAllMoves().Count >= 30 && l1.TargetScore <= 1000 && l1.Moves >= 30 && l1.Objectives.Count == 0;
        while (g1.State == SessionState.Playing) { Cell ha1, hb1; g1.Board.FindHint(out ha1, out hb1); g1.Swap(ha1, hb1); }
        Check(easyStart && g1.State == SessionState.Won && g1.MovesLeft > l1.Moves / 2, "level 1 is beginner-easy (won with " + g1.MovesLeft + " moves to spare)");
        bool rising = true;
        for (int n = 2; n <= 5; n++) if (LevelDatabase.Get(n).TargetScore < LevelDatabase.Get(1).TargetScore * 2) rising = false;
        Check(rising, "levels 2-5 ask for more than level 1");

        Console.WriteLine(failed == 0 ? "ALL TESTS PASSED" : failed + " TEST(S) FAILED");
        return failed;
    }
}
