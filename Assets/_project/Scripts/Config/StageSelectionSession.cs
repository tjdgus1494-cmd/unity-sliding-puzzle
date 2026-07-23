using System;
using UnityEngine;

namespace TilePuzzle
{
    public readonly struct RuntimeStageConfig : IEquatable<RuntimeStageConfig>
    {
        public RuntimeStageConfig(int stageNumber, int gridSize, int shuffleMoveCount)
        {
            StageNumber = stageNumber;
            GridSize = gridSize;
            ShuffleMoveCount = shuffleMoveCount;
        }

        public int StageNumber { get; }
        public int GridSize { get; }
        public int ShuffleMoveCount { get; }
        public string DisplayName => $"{GridSize}×{GridSize}";
        public bool IsValid => StageNumber > 0
                               && StageConfig.IsSupportedGridSize(GridSize)
                               && ShuffleMoveCount >= 10;

        public bool Equals(RuntimeStageConfig other)
        {
            return StageNumber == other.StageNumber
                   && GridSize == other.GridSize
                   && ShuffleMoveCount == other.ShuffleMoveCount;
        }

        public override bool Equals(object obj)
        {
            return obj is RuntimeStageConfig other && Equals(other);
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(StageNumber, GridSize, ShuffleMoveCount);
        }
    }

    /// <summary>Single source of truth for the three stages offered by the game.</summary>
    public static class StageCatalog
    {
        public const int StageOneNumber = 1;
        public const int StageOneGridSize = 3;
        public const int StageOneShuffleMoves = 20;
        public const int StageTwoNumber = 2;
        public const int StageTwoGridSize = 4;
        public const int StageTwoShuffleMoves = 60;
        public const int StageThreeNumber = 3;
        public const int StageThreeGridSize = 5;
        public const int StageThreeShuffleMoves = 100;

        private static readonly RuntimeStageConfig[] Presets =
        {
            new RuntimeStageConfig(StageOneNumber, StageOneGridSize, StageOneShuffleMoves),
            new RuntimeStageConfig(StageTwoNumber, StageTwoGridSize, StageTwoShuffleMoves),
            new RuntimeStageConfig(StageThreeNumber, StageThreeGridSize, StageThreeShuffleMoves)
        };

        public static int Count => Presets.Length;
        public static RuntimeStageConfig DefaultStage => Presets[0];

        public static RuntimeStageConfig GetAt(int index)
        {
            if (index < 0 || index >= Presets.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(index));
            }
            return Presets[index];
        }

        public static bool TryGetByGridSize(int gridSize, out RuntimeStageConfig stage)
        {
            for (int index = 0; index < Presets.Length; index++)
            {
                if (Presets[index].GridSize != gridSize)
                {
                    continue;
                }

                stage = Presets[index];
                return true;
            }

            stage = default;
            return false;
        }

        public static bool TryGetNextStage(
            RuntimeStageConfig currentStage,
            out RuntimeStageConfig nextStage)
        {
            for (int index = 0; index < Presets.Length - 1; index++)
            {
                if (!Presets[index].Equals(currentStage))
                {
                    continue;
                }

                nextStage = Presets[index + 1];
                return true;
            }

            nextStage = default;
            return false;
        }
    }

    /// <summary>Runtime-only selection carried between MainMenuScene and GameScene.</summary>
    public static class StageSelectionSession
    {
        private static RuntimeStageConfig current;
        private static GameDifficulty currentDifficulty;

        public static bool HasSelection { get; private set; }
        public static RuntimeStageConfig Current => HasSelection
            ? current
            : throw new InvalidOperationException("No stage has been selected.");
        public static GameMode CurrentGameMode =>
            GameDifficultyCatalog.GetGameMode(currentDifficulty);
        public static GameDifficulty CurrentDifficulty => currentDifficulty;
        public static RuntimeGameStartConfig CurrentGameStart =>
            new RuntimeGameStartConfig(Current, currentDifficulty);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Clear()
        {
            current = default;
            currentDifficulty = GameDifficulty.Difficulty1;
            HasSelection = false;
        }

        public static bool TrySelectGridSize(int gridSize)
        {
            if (!StageCatalog.TryGetByGridSize(gridSize, out RuntimeStageConfig stage))
            {
                return false;
            }

            current = stage;
            HasSelection = true;
            return true;
        }

        public static bool TrySelectGameMode(GameMode gameMode)
        {
            if (!Enum.IsDefined(typeof(GameMode), gameMode))
            {
                return false;
            }

            currentDifficulty = GameDifficultyCatalog.FromLegacyGameMode(gameMode);
            return true;
        }

        public static bool TrySelectDifficulty(GameDifficulty difficulty)
        {
            if (!Enum.IsDefined(typeof(GameDifficulty), difficulty))
            {
                return false;
            }

            currentDifficulty = difficulty;
            return true;
        }
    }
}
