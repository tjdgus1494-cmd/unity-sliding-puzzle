using System;

namespace TilePuzzle
{
    public enum GameMode
    {
        Normal = 0,
        Hard = 1
    }

    /// <summary>Player-facing difficulty presets.</summary>
    public enum GameDifficulty
    {
        Difficulty1 = 0,
        Difficulty2 = 1,
        Difficulty3 = 2,
        Difficulty4 = 3
    }

    public static class GameDifficultyCatalog
    {
        public const int Count = 4;

        public static bool IsImplemented(GameDifficulty difficulty)
        {
            return Enum.IsDefined(typeof(GameDifficulty), difficulty);
        }

        public static GameMode GetGameMode(GameDifficulty difficulty)
        {
            EnsureDefined(difficulty);
            return difficulty == GameDifficulty.Difficulty1
                ? GameMode.Normal
                : GameMode.Hard;
        }

        public static bool IsHard(GameDifficulty difficulty)
        {
            return GetGameMode(difficulty) == GameMode.Hard;
        }

        public static string GetDisplayName(GameDifficulty difficulty)
        {
            switch (difficulty)
            {
                case GameDifficulty.Difficulty1: return "난이도 1 · 일반";
                case GameDifficulty.Difficulty2: return "난이도 2 · 기억";
                case GameDifficulty.Difficulty3: return "난이도 3 · 탐색";
                case GameDifficulty.Difficulty4: return "난이도 4 · 혼란";
                default: throw new ArgumentOutOfRangeException(nameof(difficulty));
            }
        }

        public static string GetShortDescription(GameDifficulty difficulty)
        {
            switch (difficulty)
            {
                case GameDifficulty.Difficulty1:
                    return "기본 슬라이딩 퍼즐";
                case GameDifficulty.Difficulty2:
                    return "일부 숫자가 주기적으로 가려집니다.";
                case GameDifficulty.Difficulty3:
                    return "블라인드·주변 시야·즉시 되돌리기 제한이 적용됩니다.";
                case GameDifficulty.Difficulty4:
                    return "모든 하드 규칙과 30초마다 보드 회전이 적용됩니다.";
                default:
                    throw new ArgumentOutOfRangeException(nameof(difficulty));
            }
        }

        public static HardRuleModifier GetOfficialHardRules(GameDifficulty difficulty)
        {
            switch (difficulty)
            {
                case GameDifficulty.Difficulty1:
                    return HardRuleModifier.None;
                case GameDifficulty.Difficulty2:
                    return HardRuleModifier.Blind;
                case GameDifficulty.Difficulty3:
                    return HardRuleModifier.Blind
                           | HardRuleModifier.Fog
                           | HardRuleModifier.ImmediateUndoLock;
                case GameDifficulty.Difficulty4:
                    return HardRuleModifier.All;
                default:
                    throw new ArgumentOutOfRangeException(nameof(difficulty));
            }
        }

        public static bool IsOfficialRuleSet(
            GameDifficulty difficulty,
            HardRuleModifier rules)
        {
            return IsImplemented(difficulty)
                   && (rules & HardRuleModifier.All) == GetOfficialHardRules(difficulty)
                   && (rules & ~HardRuleModifier.All) == 0;
        }

        public static bool TryGetLegacyGameMode(
            GameDifficulty difficulty,
            out GameMode gameMode)
        {
            if (!IsImplemented(difficulty))
            {
                gameMode = GameMode.Normal;
                return false;
            }

            gameMode = GetGameMode(difficulty);
            return true;
        }

        public static GameDifficulty FromLegacyGameMode(GameMode gameMode)
        {
            return gameMode == GameMode.Hard
                ? GameDifficulty.Difficulty4
                : GameDifficulty.Difficulty1;
        }

        private static void EnsureDefined(GameDifficulty difficulty)
        {
            if (!IsImplemented(difficulty))
            {
                throw new ArgumentOutOfRangeException(nameof(difficulty));
            }
        }
    }

    public enum HardStartPerk
    {
        None = 0,
        FullBoardPreview = 1,
        ExtraTime = 2,
        JumpCharge = 3
    }

    [Flags]
    public enum HardRuleModifier
    {
        None = 0,
        Blind = 1 << 0,
        Fog = 1 << 1,
        ImmediateUndoLock = 1 << 2,
        Rotation = 1 << 3,
        All = Blind | Fog | ImmediateUndoLock | Rotation
    }

    public enum HardGamePhase
    {
        Inactive = 0,
        SelectingStartPerk = 1,
        Memorizing = 2,
        Playing = 3,
        RotationWarning = 4,
        Rotating = 5,
        SelectingExchange = 6,
        SelectingJump = 7,
        Paused = 8,
        Cleared = 9,
        Failed = 10
    }

    public readonly struct RuntimeGameStartConfig : IEquatable<RuntimeGameStartConfig>
    {
        public RuntimeGameStartConfig(
            RuntimeStageConfig stage,
            GameDifficulty difficulty)
        {
            Stage = stage;
            Difficulty = difficulty;
        }

        public RuntimeGameStartConfig(RuntimeStageConfig stage, GameMode gameMode)
            : this(stage, GameDifficultyCatalog.FromLegacyGameMode(gameMode)) { }

        public RuntimeStageConfig Stage { get; }
        public GameDifficulty Difficulty { get; }
        public GameMode GameMode => GameDifficultyCatalog.GetGameMode(Difficulty);
        public bool IsValid => Stage.IsValid
                               && GameDifficultyCatalog.IsImplemented(Difficulty);

        public bool Equals(RuntimeGameStartConfig other)
        {
            return Stage.Equals(other.Stage) && Difficulty == other.Difficulty;
        }

        public override bool Equals(object obj)
        {
            return obj is RuntimeGameStartConfig other && Equals(other);
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(Stage, (int)Difficulty);
        }
    }
}
