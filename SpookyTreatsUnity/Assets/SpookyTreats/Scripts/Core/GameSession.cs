using System.Collections.Generic;

namespace SpookyTreats.Core
{
    public enum SessionState { Playing, Won, Lost }

    public class Objective
    {
        public int Color;
        public int Required;
        public int Collected;
        public bool Done { get { return Collected >= Required; } }
    }

    /// <summary>
    /// One attempt at a level: owns the board, moves, score and objectives, and decides win / loss.
    /// </summary>
    public class GameSession
    {
        public const int PotionMoves = 5;

        public LevelConfig Level { get; private set; }
        public BoardModel Board { get; private set; }
        public int Score { get; private set; }
        public int MovesLeft { get; private set; }
        public int MovesUsed { get; private set; }
        public int BestChain { get; private set; }
        public int LeftoverBonus { get; private set; }
        public SessionState State { get; private set; }
        public readonly List<Objective> Objectives = new List<Objective>();

        readonly MoveResolver resolver;
        int movesAtWin;
        int totalMovesGranted;

        public GameSession(LevelConfig level, int seed)
        {
            Level = level;
            Board = level.CreateBoard(seed);
            resolver = new MoveResolver(Board);
            resolver.PointScale = level.PointScale;
            MovesLeft = level.Moves;
            totalMovesGranted = level.Moves;
            foreach (ObjectiveSpec spec in level.Objectives)
            {
                Objective o = new Objective();
                o.Color = spec.Color;
                o.Required = spec.Count;
                Objectives.Add(o);
            }
            State = SessionState.Playing;
        }

        public bool TargetReached { get { return Score >= Level.TargetScore; } }

        public bool ObjectivesDone
        {
            get
            {
                foreach (Objective o in Objectives) if (!o.Done) return false;
                return true;
            }
        }

        /// <summary>0..1 progress toward the target score.</summary>
        public float Progress
        {
            get { return Level.TargetScore <= 0 ? 1f : System.Math.Min(1f, Score / (float)Level.TargetScore); }
        }

        /// <summary>Stars earned: finish with spare moves for more.</summary>
        public int Stars
        {
            get
            {
                if (State != SessionState.Won) return 0;
                float spare = movesAtWin / (float)totalMovesGranted;
                if (spare >= 0.25f) return 3;
                if (spare >= 0.1f) return 2;
                return 1;
            }
        }

        public MoveResult Swap(Cell a, Cell b)
        {
            if (State != SessionState.Playing) return MoveResult.Invalid();
            MoveResult r = resolver.TrySwap(a, b);
            if (!r.Valid) return r;
            MovesLeft--;
            MovesUsed++;
            Absorb(r);
            Evaluate();
            return r;
        }

        public MoveResult UseBooster(BoosterKind kind, Cell target)
        {
            if (State != SessionState.Playing) return MoveResult.Invalid();
            if (kind == BoosterKind.Potion)
            {
                MovesLeft += PotionMoves;
                totalMovesGranted += PotionMoves;
                MoveResult ok = new MoveResult();
                ok.Valid = true;
                return ok;
            }
            MoveResult r = resolver.ApplyBooster(kind, target);
            if (!r.Valid) return r;
            Absorb(r);
            Evaluate();
            return r;
        }

        /// <summary>Continue a lost level with extra moves (used by the potion "keep playing" offer).</summary>
        public void Continue(int extraMoves)
        {
            if (State != SessionState.Lost) return;
            MovesLeft += extraMoves;
            totalMovesGranted += extraMoves;
            State = SessionState.Playing;
        }

        void Absorb(MoveResult r)
        {
            Score += r.Score;
            if (r.MaxChain > BestChain) BestChain = r.MaxChain;
            foreach (Objective o in Objectives)
                if (o.Color >= 0 && o.Color < r.Collected.Length)
                    o.Collected += r.Collected[o.Color];
        }

        void Evaluate()
        {
            if (TargetReached && ObjectivesDone)
            {
                State = SessionState.Won;
                movesAtWin = MovesLeft;
                LeftoverBonus = (int)System.Math.Round(MovesLeft * ScoreRules.LeftoverMoveBonus * Level.PointScale / 10.0) * 10;
                Score += LeftoverBonus;
            }
            else if (MovesLeft <= 0)
            {
                State = SessionState.Lost;
            }
        }
    }
}
