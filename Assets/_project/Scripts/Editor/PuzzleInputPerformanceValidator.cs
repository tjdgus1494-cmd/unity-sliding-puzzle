#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEngine;

namespace TilePuzzle.Editor
{
    /// <summary>Deterministic checks for rapid input and diff-based tile rendering.</summary>
    public static class PuzzleInputPerformanceValidator
    {
        private const string GameScreenPrefabPath =
            "Assets/_project/Prefabs/Screens/GameScreen.prefab";

        public static void ValidateFromCommandLine()
        {
            foreach (int gridSize in new[] { 3, 4, 5 })
            {
                ValidateRapidMoves(gridSize);
            }
            Debug.Log(
                "[PuzzleInputPerformanceValidator] PASS: 3x3/4x4/5x5 rapid input, "
                + "pointer-down dispatch, two-cell diff refresh, stable layout, "
                + "and zero play-time spawning.");
        }

        private static void ValidateRapidMoves(int gridSize)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                GameScreenPrefabPath);
            Require(prefab != null, "GameScreen prefab is missing.");
            GameObject instance = UnityEngine.Object.Instantiate(prefab);
            try
            {
                PuzzleBoardView view = instance.GetComponentInChildren<PuzzleBoardView>(true);
                Require(view != null, "GameScreen has no PuzzleBoardView.");
                Require(view.Initialize(gridSize), $"{gridSize}x{gridSize} view init failed.");

                int[] solved = PuzzleGenerator.CreateSolved(gridSize);
                var model = new PuzzleBoardModel();
                model.Load(gridSize, solved);
                view.Refresh(model.Tiles, true);

                TileView[] renderedTiles =
                    view.GetComponentsInChildren<TileView>(true);
                Require(renderedTiles.Length == gridSize * gridSize,
                    $"{gridSize}x{gridSize} tile views are incomplete.");
                int directPressCount = 0;
                renderedTiles[0].Clicked += _ => directPressCount++;
                renderedTiles[0].OnPointerDown(null);
                renderedTiles[0].OnSubmit(null);
                Require(directPressCount == 2,
                    $"{gridSize}x{gridSize} tile input must react on pointer-down "
                    + "and keyboard submit without waiting for Button.onClick.");

                int spawned = view.SpawnedTileCount;
                int layoutRevision = view.LayoutRevision;
                int afterInitialDraw = view.VisualUpdateCount;
                for (int repeat = 0; repeat < 100; repeat++)
                {
                    view.Refresh(model.Tiles, true);
                }
                Require(view.VisualUpdateCount == afterInitialDraw,
                    $"{gridSize}x{gridSize} identical refresh redrew unchanged tiles.");

                int previousEmpty = -1;
                for (int move = 0; move < 300; move++)
                {
                    int tileIndex = ChooseAdjacentTile(
                        model.EmptyIndex, previousEmpty, gridSize);
                    int oldEmpty = model.EmptyIndex;
                    Require(model.TryMove(tileIndex),
                        $"{gridSize}x{gridSize} rapid legal move {move} failed.");
                    int beforeRefresh = view.VisualUpdateCount;
                    view.Refresh(model.Tiles, true);
                    int visualDelta = view.VisualUpdateCount - beforeRefresh;
                    Require(visualDelta <= 2,
                        $"{gridSize}x{gridSize} move {move} redrew {visualDelta} cells.");
                    previousEmpty = oldEmpty;
                }

                int beforeInvalidInput = view.VisualUpdateCount;
                int invalidIndex = FindNonAdjacentTile(model, gridSize);
                Require(invalidIndex >= 0 && !model.TryMove(invalidIndex),
                    $"{gridSize}x{gridSize} invalid input was unexpectedly accepted.");
                Require(view.VisualUpdateCount == beforeInvalidInput,
                    $"{gridSize}x{gridSize} invalid input refreshed the view.");
                Require(view.SpawnedTileCount == spawned,
                    $"{gridSize}x{gridSize} spawned tiles during play.");
                Require(view.LayoutRevision == layoutRevision,
                    $"{gridSize}x{gridSize} rebuilt layout during tile moves.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(instance);
            }
        }

        private static int ChooseAdjacentTile(
            int emptyIndex,
            int excludedIndex,
            int gridSize)
        {
            int row = emptyIndex / gridSize;
            int column = emptyIndex % gridSize;
            int[] candidates =
            {
                row > 0 ? emptyIndex - gridSize : -1,
                column > 0 ? emptyIndex - 1 : -1,
                row < gridSize - 1 ? emptyIndex + gridSize : -1,
                column < gridSize - 1 ? emptyIndex + 1 : -1
            };
            for (int index = 0; index < candidates.Length; index++)
            {
                if (candidates[index] >= 0 && candidates[index] != excludedIndex)
                {
                    return candidates[index];
                }
            }
            for (int index = 0; index < candidates.Length; index++)
            {
                if (candidates[index] >= 0) return candidates[index];
            }
            throw new InvalidOperationException("No adjacent tile exists.");
        }

        private static int FindNonAdjacentTile(PuzzleBoardModel model, int gridSize)
        {
            for (int index = 0; index < gridSize * gridSize; index++)
            {
                if (model.Tiles[index] != 0 && !model.IsAdjacentToEmpty(index))
                {
                    return index;
                }
            }
            return -1;
        }

        private static void Require(bool condition, string message)
        {
            if (!condition)
            {
                throw new InvalidOperationException(message);
            }
        }
    }
}
#endif
