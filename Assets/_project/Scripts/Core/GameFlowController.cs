using System;
using UnityEngine;

namespace TilePuzzle
{
    public sealed class GameFlowController : MonoBehaviour
    {
        [SerializeField] private GameScreenController gameScreen;
        [SerializeField] private RankingScreenController rankingScreen;
        [SerializeField] private ResultPopupController resultPopup;
        [SerializeField] private GameTimer gameTimer;
        [SerializeField] private HintController hintController;
        [SerializeField] private StageConfig stageConfig = new StageConfig();

        private readonly PuzzleBoardModel boardModel = new PuzzleBoardModel();
        private readonly PuzzleGenerator puzzleGenerator = new PuzzleGenerator();
        private int[] startingBoard;
        private int moveCount;
        private bool gameCompleted;
        private bool hintVisible;
        private bool resumeTimerAfterRanking;
        private bool rankingOpenedFromResult;
        private GameRecord completedRecord;
        private bool completedRecordRegistered;
        private bool eventsSubscribed;

        private void OnEnable()
        {
            SubscribeEvents();
        }

        private void OnDisable()
        {
            UnsubscribeEvents();
        }

        private void Start()
        {
            if (gameScreen == null || rankingScreen == null || resultPopup == null
                || gameTimer == null || hintController == null)
            {
                Debug.LogError("GameFlowController has a missing Inspector reference.");
                enabled = false;
                return;
            }

            if (!PlayerSession.IsAuthenticatedThisRun || !PlayerSession.HasValidPlayerId)
            {
                SceneNavigator.LoadMainMenu();
                return;
            }

            rankingScreen.CloseWithoutNotification();
            resultPopup.Hide();
            StartNewGame();
        }

        private void SubscribeEvents()
        {
            if (eventsSubscribed || gameScreen == null || rankingScreen == null
                || resultPopup == null || gameTimer == null)
            {
                return;
            }

            gameScreen.TileClicked += HandleTileClicked;
            gameScreen.RestartRequested += RestartGame;
            gameScreen.RankingRequested += OpenRankingFromGame;
            gameScreen.HintRequested += ToggleHint;
            gameScreen.ShuffleRequested += StartNewGame;
            gameScreen.MainMenuRequested += OpenMainMenu;
            rankingScreen.Closed += HandleRankingClosed;
            resultPopup.RestartRequested += RestartGame;
            resultPopup.RankingRequested += OpenRankingFromResult;
            resultPopup.MainMenuRequested += OpenMainMenu;
            gameTimer.ElapsedTimeChanged += HandleElapsedTimeChanged;
            eventsSubscribed = true;
        }

        private void UnsubscribeEvents()
        {
            if (!eventsSubscribed)
            {
                return;
            }

            if (gameScreen != null)
            {
                gameScreen.TileClicked -= HandleTileClicked;
                gameScreen.RestartRequested -= RestartGame;
                gameScreen.RankingRequested -= OpenRankingFromGame;
                gameScreen.HintRequested -= ToggleHint;
                gameScreen.ShuffleRequested -= StartNewGame;
                gameScreen.MainMenuRequested -= OpenMainMenu;
            }
            if (rankingScreen != null) rankingScreen.Closed -= HandleRankingClosed;
            if (resultPopup != null)
            {
                resultPopup.RestartRequested -= RestartGame;
                resultPopup.RankingRequested -= OpenRankingFromResult;
                resultPopup.MainMenuRequested -= OpenMainMenu;
            }
            if (gameTimer != null) gameTimer.ElapsedTimeChanged -= HandleElapsedTimeChanged;
            eventsSubscribed = false;
        }

        private void StartNewGame()
        {
            int[] generated = puzzleGenerator.Generate(
                stageConfig.GridSize, stageConfig.ShuffleMoveCount);
            BeginGame(generated, true);
        }

        private void RestartGame()
        {
            if (startingBoard == null)
            {
                StartNewGame();
                return;
            }
            BeginGame(startingBoard, false);
        }

        private void BeginGame(int[] board, bool rememberAsStartingBoard)
        {
            if (rememberAsStartingBoard)
            {
                startingBoard = new int[board.Length];
                Array.Copy(board, startingBoard, board.Length);
            }

            boardModel.Load(stageConfig.GridSize, board);
            moveCount = 0;
            gameCompleted = false;
            hintVisible = false;
            resumeTimerAfterRanking = false;
            rankingOpenedFromResult = false;
            completedRecord = null;
            completedRecordRegistered = false;
            hintController.ResetAssist();
            gameTimer.ResetTimer();
            resultPopup.Hide();

            if (!gameScreen.Initialize(PlayerSession.PlayerId, stageConfig.GridSize))
            {
                Debug.LogError("Game screen could not initialize its board.");
                return;
            }

            gameScreen.SetMoveCount(moveCount);
            gameScreen.SetGuide("빈칸과 붙어 있는 타일만 이동할 수 있습니다.");
            gameScreen.SetHint(false, string.Empty);
            gameScreen.RefreshBoard(boardModel.Tiles, true);
            gameTimer.StartTimer();
        }

        private void HandleTileClicked(int tileIndex)
        {
            if (gameCompleted || !boardModel.TryMove(tileIndex)) return;
            moveCount++;
            gameScreen.SetMoveCount(moveCount);
            gameScreen.RefreshBoard(boardModel.Tiles, true);
            if (boardModel.IsSolved()) CompleteGame();
            else if (hintVisible) RefreshHint();
        }

        private void ToggleHint()
        {
            hintVisible = !hintVisible;
            if (hintVisible) RefreshHint();
            else gameScreen.SetHint(false, string.Empty);
        }

        private void RefreshHint()
        {
            PuzzleHint hint = hintController.RequestHint(
                boardModel.CopyTiles(), stageConfig.GridSize);
            string message;
            switch (hint.Status)
            {
                case PuzzleHintStatus.Success:
                    message = $"다음 타일: {hint.NextTile}  |  남은 최적 이동: {hint.RemainingMoves}";
                    break;
                case PuzzleHintStatus.Solved:
                    message = "이미 완성된 퍼즐입니다.";
                    break;
                case PuzzleHintStatus.Unsupported:
                    message = "최적 힌트는 현재 3×3 스테이지만 지원합니다.";
                    break;
                default:
                    message = "최적 경로를 계산할 수 없습니다.";
                    break;
            }
            gameScreen.SetHint(true, message);
        }

        private void CompleteGame()
        {
            gameCompleted = true;
            gameTimer.Stop();
            gameScreen.RefreshBoard(boardModel.Tiles, false);
            completedRecord = new GameRecord
            {
                schemaVersion = GameRecord.CurrentSchemaVersion,
                stageNumber = stageConfig.StageNumber,
                gridSize = stageConfig.GridSize,
                playerId = PlayerSession.PlayerId,
                moveCount = moveCount,
                clearTime = gameTimer.ElapsedTime,
                completedAt = DateTime.UtcNow.ToString("O")
            };
            completedRecordRegistered = !hintController.UsedAssist;
            if (completedRecordRegistered)
            {
                GameRecordRepository.AddRecord(completedRecord);
            }
            gameScreen.SetGuide("퍼즐을 완성했습니다!");
            resultPopup.Show(completedRecord, completedRecordRegistered);
        }

        private void OpenRankingFromGame()
        {
            OpenRanking(false);
        }

        private void OpenRankingFromResult()
        {
            OpenRanking(true);
        }

        private void OpenRanking(bool fromResult)
        {
            rankingOpenedFromResult = fromResult && gameCompleted && completedRecord != null;
            resumeTimerAfterRanking = gameTimer.IsRunning && !gameCompleted;
            gameTimer.Pause();
            resultPopup.Hide();
            rankingScreen.OpenForStage(stageConfig.StageNumber, stageConfig.GridSize);
        }

        private void HandleRankingClosed()
        {
            if (rankingOpenedFromResult && completedRecord != null)
            {
                resultPopup.Show(completedRecord, completedRecordRegistered);
            }
            else if (resumeTimerAfterRanking && !gameCompleted)
            {
                gameTimer.Resume();
            }

            rankingOpenedFromResult = false;
            resumeTimerAfterRanking = false;
        }

        private void OpenMainMenu()
        {
            gameTimer.Stop();
            resultPopup.Hide();
            SceneNavigator.LoadMainMenu();
        }

        private void HandleElapsedTimeChanged(float elapsedTime)
        {
            gameScreen.SetElapsedTime(elapsedTime);
        }
    }
}
