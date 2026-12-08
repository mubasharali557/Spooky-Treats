using System.Collections.Generic;
using NUnit.Framework;
using SpookyTreats.Core;

namespace SpookyTreats.Tests
{
    /// <summary>EditMode tests for the pure game rules (Window > General > Test Runner > EditMode > Run All).</summary>
    public class CoreRulesTests
    {
        /// <summary>Rows are written top to bottom. Digits = treat colour, a-f = line treat, A-F = bomb, * = spirit orb, # = hole.</summary>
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

        static bool IsFull(BoardModel b)
        {
            for (int x = 0; x < b.Width; x++)
                for (int y = 0; y < b.Height; y++)
                    if (b.IsActive(x, y) && b[x, y].IsEmpty) return false;
            return true;
        }

        [Test]
        public void ValidSwap_ClearsThree_ScoresSixty_Refills()
        {
            BoardModel b = FromRows(5, "12040", "00120", "34201", "21430");
            MoveResult r = new MoveResolver(b).TrySwap(new Cell(2, 2), new Cell(2, 3));
            Assert.IsTrue(r.Valid);
            Assert.AreEqual(3, r.Steps[0].Cleared.Count);
            Assert.AreEqual(60, r.Steps[0].Score);
            Assert.IsTrue(IsFull(b));
        }

        [Test]
        public void InvalidSwap_IsRevertedAndRejected()
        {
            BoardModel b = FromRows(5, "12340", "43021", "34201", "21430");
            string before = b.Dump();
            MoveResult r = new MoveResolver(b).TrySwap(new Cell(0, 0), new Cell(1, 0));
            Assert.IsFalse(r.Valid);
            Assert.AreEqual(before, b.Dump());
        }

        [Test]
        public void NonAdjacentSwap_IsRejected()
        {
            BoardModel b = FromRows(5, "12340", "43021", "34201", "21430");
            Assert.IsFalse(new MoveResolver(b).TrySwap(new Cell(0, 0), new Cell(2, 0)).Valid);
        }

        [Test]
        public void FourInARow_CreatesLineTreat()
        {
            BoardModel b = FromRows(5, "34023", "00104", "21342", "43211");
            MoveResult r = new MoveResolver(b).TrySwap(new Cell(2, 2), new Cell(2, 3));
            Assert.IsTrue(r.Valid);
            Assert.AreEqual(1, r.Steps[0].Created.Count);
            Assert.AreEqual(SpecialType.LineH, r.Steps[0].Created[0].Piece.Special);
        }

        [Test]
        public void FiveInARow_CreatesSpiritOrb()
        {
            BoardModel b = FromRows(5, "34043", "00100", "21342", "43211");
            MoveResult r = new MoveResolver(b).TrySwap(new Cell(2, 2), new Cell(2, 3));
            Assert.IsTrue(r.Valid);
            Assert.AreEqual(SpecialType.Rainbow, r.Steps[0].Created[0].Piece.Special);
        }

        [Test]
        public void LShape_EarnsBomb()
        {
            List<MatchGroup> gs = MatchFinder.Find(FromRows(5, "02341", "04312", "03421", "00012"));
            Assert.AreEqual(1, gs.Count);
            Assert.AreEqual(SpecialType.Bomb, gs[0].Reward);
        }

        [Test]
        public void LineTreat_ClearsItsRow()
        {
            BoardModel b = FromRows(5, "12040", "a0120", "34201", "21434");
            MoveResult r = new MoveResolver(b).TrySwap(new Cell(2, 2), new Cell(2, 3));
            Assert.IsTrue(r.Valid);
            Assert.GreaterOrEqual(r.Steps[0].Cleared.Count, 5);
        }

        [Test]
        public void SpiritOrb_ClearsEveryTreatOfThatColour()
        {
            BoardModel b = FromRows(5, "12342", "*1201", "34210", "21433");
            int ones = 0;
            for (int x = 0; x < b.Width; x++) for (int y = 0; y < b.Height; y++) if (b[x, y].Color == 1) ones++;
            MoveResult r = new MoveResolver(b).TrySwap(new Cell(0, 2), new Cell(1, 2));
            Assert.IsTrue(r.Valid);
            Assert.GreaterOrEqual(r.Collected[1], ones);
        }

        [Test]
        public void TwoSpecials_MakeCrossBlast()
        {
            BoardModel b = FromRows(5, "12340", "ab021", "34201", "21430");
            MoveResult r = new MoveResolver(b).TrySwap(new Cell(0, 2), new Cell(1, 2));
            Assert.IsTrue(r.Valid);
            Assert.AreEqual(EffectType.Cross, r.Steps[0].Effects[0].Type);
            Assert.GreaterOrEqual(r.Steps[0].Cleared.Count, 8);
            Assert.IsTrue(IsFull(b));
        }

        [Test]
        public void ChainMultiplier_AndBigMatchScore()
        {
            Assert.AreEqual(90, ScoreRules.ApplyChain(60, 2));
            Assert.AreEqual(120, ScoreRules.ApplyChain(60, 3));
            Assert.AreEqual(120, ScoreRules.GroupScore(4));
        }

        static LevelConfig TinyLevel(int target)
        {
            LevelConfig lvl = new LevelConfig();
            lvl.Number = 1;
            lvl.Colors = 4;
            lvl.Moves = 3;
            lvl.TargetScore = target;
            lvl.Layout = LevelDatabase.Layouts[0];
            return lvl;
        }

        [Test]
        public void Session_WinsWithStarsAndLeftoverBonus()
        {
            GameSession s = new GameSession(TinyLevel(1), 5);
            Cell a, b;
            Assert.IsTrue(s.Board.FindHint(out a, out b));
            s.Swap(a, b);
            Assert.AreEqual(SessionState.Won, s.State);
            Assert.AreEqual(3, s.Stars);
            Assert.AreEqual(2 * ScoreRules.LeftoverMoveBonus, s.LeftoverBonus);
        }

        [Test]
        public void Session_LosesWhenOutOfMoves_AndPotionContinues()
        {
            GameSession s = new GameSession(TinyLevel(1000000), 5);
            Cell a, b;
            for (int i = 0; i < 3; i++)
            {
                s.Board.FindHint(out a, out b);
                s.Swap(a, b);
            }
            Assert.AreEqual(SessionState.Lost, s.State);
            Assert.AreEqual(0, s.MovesLeft);
            s.Continue(GameSession.PotionMoves);
            Assert.AreEqual(SessionState.Playing, s.State);
            Assert.AreEqual(GameSession.PotionMoves, s.MovesLeft);
        }

        [Test]
        public void Progress_RoundTripsAndUnlocks()
        {
            ProgressData p = new ProgressData();
            Assert.IsTrue(p.RecordWin(1, 3, 4200));
            p.Boosters[2] = 7;
            p.SoundOn = false;
            ProgressData q = ProgressData.Deserialize(p.Serialize());
            Assert.AreEqual(2, q.UnlockedLevel);
            Assert.AreEqual(3, q.Stars[1]);
            Assert.AreEqual(4200, q.BestScores[1]);
            Assert.AreEqual(7, q.Boosters[2]);
            Assert.IsFalse(q.SoundOn);
            Assert.AreEqual(1, ProgressData.Deserialize("garbage").UnlockedLevel);
        }

        [Test]
        public void Progress_SavesSettings_AndReadsOldSaves()
        {
            ProgressData p = new ProgressData();
            p.SfxVolume = 0.35f;
            p.MusicVolume = 0.6f;
            p.VibrationOn = false;
            p.HighQuality = false;
            ProgressData q = ProgressData.Deserialize(p.Serialize());
            Assert.IsTrue(System.Math.Abs(q.SfxVolume - 0.35f) < 0.011f);
            Assert.IsTrue(System.Math.Abs(q.MusicVolume - 0.6f) < 0.011f);
            Assert.IsFalse(q.VibrationOn);
            Assert.IsFalse(q.HighQuality);

            // A save written before the settings panel existed keeps its progress and gets default settings.
            string zeros = "0" + new string('x', ProgressData.LevelCount).Replace("x", ",0");
            ProgressData old = ProgressData.Deserialize("v1|3|" + zeros + "|" + zeros + "|3,3,3,3|1|0");
            Assert.AreEqual(3, old.UnlockedLevel);
            Assert.IsFalse(old.MusicOn);
            Assert.IsTrue(old.VibrationOn);
            Assert.IsTrue(old.HighQuality);
            Assert.IsTrue(System.Math.Abs(old.SfxVolume - 1f) < 0.001f);
        }

        [Test]
        public void AllFiftyLevels_StartValid_AndGetHarder()
        {
            List<LevelConfig> all = LevelDatabase.All;
            Assert.AreEqual(50, all.Count);
            foreach (LevelConfig l in all)
            {
                GameSession s = new GameSession(l, l.BaseSeed);
                Assert.IsFalse(s.Board.HasAnyMatch(), "level " + l.Number + " starts with a match");
                Assert.IsTrue(s.Board.HasPossibleMove(), "level " + l.Number + " has no move");
                Assert.Greater(l.TargetScore, 0);
                Assert.Greater(l.Moves, 0);
            }
            Assert.AreEqual(Difficulty.Easy, all[0].Difficulty);
            Assert.AreEqual(Difficulty.Nightmare, all[49].Difficulty);
        }

        [Test]
        public void LevelOne_IsBeginnerEasy()
        {
            LevelConfig l1 = LevelDatabase.Get(1), l2 = LevelDatabase.Get(2);
            Assert.IsNotNull(l1.StartBoard, "level 1 uses the hand-made opening board");
            Assert.LessOrEqual(l1.TargetScore, 1000);
            Assert.GreaterOrEqual(l1.Moves, 30);
            Assert.AreEqual(0, l1.Objectives.Count, "no collection goals on level 1");
            Assert.Less(l1.TargetScore, l2.TargetScore);
            GameSession s = new GameSession(l1, 12345);
            Assert.GreaterOrEqual(s.Board.FindAllMoves().Count, 30, "plenty of obvious matches on the opening board");
            // Even taking the first legal swap every time wins comfortably.
            while (s.State == SessionState.Playing)
            {
                Cell a, b;
                Assert.IsTrue(s.Board.FindHint(out a, out b));
                s.Swap(a, b);
            }
            Assert.AreEqual(SessionState.Won, s.State);
            Assert.Greater(s.MovesLeft, l1.Moves / 2);
        }

        [Test]
        public void GreedyBot_CanWinSampleLevels()
        {
            // A simple bot (always plays the highest-scoring single move) must be able to beat
            // levels from every tier at least once in a handful of seeds.
            int[] sample = { 1, 10, 20, 30, 40, 50 };
            foreach (int n in sample)
            {
                LevelConfig l = LevelDatabase.Get(n);
                bool won = false;
                for (int seed = 0; seed < 25 && !won; seed++)
                    won = PlayGreedy(l, 1000 + seed);
                Assert.IsTrue(won, "bot never won level " + n);
            }
        }

        static bool PlayGreedy(LevelConfig l, int seed)
        {
            GameSession s = new GameSession(l, seed);
            int guard = 0;
            while (s.State == SessionState.Playing && guard++ < 500)
            {
                List<Cell[]> moves = s.Board.FindAllMoves();
                if (moves.Count == 0) return false;
                Cell[] best = moves[0];
                int bestScore = -1;
                foreach (Cell[] m in moves)
                {
                    BoardModel copy = s.Board.Clone(seed + guard);
                    MoveResult r = new MoveResolver(copy).TrySwap(m[0], m[1]);
                    int value = r.Score;
                    foreach (Objective o in s.Objectives)
                        if (!o.Done && o.Color < r.Collected.Length) value += r.Collected[o.Color] * 60;
                    if (value > bestScore)
                    {
                        bestScore = value;
                        best = m;
                    }
                }
                s.Swap(best[0], best[1]);
            }
            return s.State == SessionState.Won;
        }
    }
}
