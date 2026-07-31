using System;
using System.Collections.Generic;
using UnityEngine;

namespace TilePuzzle
{
    public sealed class GameFlowController : MonoBehaviour
    {
        private enum HardSpecialSelection
        {
            None,
            NumberExchange,
            Jump
        }

        private enum HardGuideContext
        {
            None,
            InitialOnboarding,
            ManualDuringPlay,
            ManualDuringNormalPlay,
            BalancePreview
        }

        [SerializeField] private GameScreenController gameScreen;
        [SerializeField] private RankingScreenController rankingScreen;
        [SerializeField] private ResultPopupController resultPopup;
        [SerializeField] private GameTimer gameTimer;
        [SerializeField] private HintController hintController;
        [SerializeField] private StageConfig stageConfig = new StageConfig();
        [SerializeField] private HardModeConfig hardModeConfig = new HardModeConfig();

        private readonly PuzzleBoardModel boardModel = new PuzzleBoardModel();
        private readonly PuzzleGenerator puzzleGenerator = new PuzzleGenerator();
        private readonly HardModeRuntime hardModeRuntime = new HardModeRuntime();
        private RuntimeStageConfig currentStage;
        private RuntimeHardModeConfig currentHardConfig;
        private GameDifficulty currentDifficulty = GameDifficulty.Difficulty1;
        private GameMode currentGameMode = GameMode.Normal;
        private bool stageSnapshotInitialized;
        private int[] startingBoard;
        private int moveCount;
        private bool gameCompleted;
        private bool gameFailed;
        private bool hintVisible;
        private bool resumeTimerAfterRanking;
        private bool resumeHardAfterRanking;
        private bool resumeTimerAfterBackConfirmation;
        private bool resumeHardAfterBackConfirmation;
        private bool rankingOpenedFromResult;
        private GameRecord completedRecord;
        private bool completedRecordRegistered;
        private bool eventsSubscribed;
        private HardGamePhase previousHardPhase = HardGamePhase.Inactive;
        private int boardSeed;
        private int hardRuleSeed;
        private HardRuleModifier selectedHardRules = HardRuleModifier.None;
        private HardRuleModifier currentOfficialRules = HardRuleModifier.None;
        private bool currentRunIsCustomHardSetup;
        private const HardStartPerk HardStartBonus =
            HardStartPerk.JumpCharge;
        private HardSpecialSelection specialSelection;
        private readonly HashSet<int> selectedTileValues = new HashSet<int>();
        private readonly HashSet<int> correctionPreviewValues = new HashSet<int>();
        private readonly HashSet<int> jumpCandidateIndices = new HashSet<int>();
        private int firstExchangeValue;
        private int secondExchangeValue;
        private int selectedJumpIndex = -1;
        private NumberExchangeResult pendingExchange;
        private bool hasPendingExchange;
        private int assistActionCount;
        private readonly HardRuleGuideProgress hardRuleGuideProgress =
            new HardRuleGuideProgress();
        private readonly HardRuleSituationGuideTracker situationGuideTracker =
            new HardRuleSituationGuideTracker();
        private HardGuideContext hardGuideContext;
        private HardRuleModifier displayedGuideRules = HardRuleModifier.None;
        private int observedBlindRevision;
        private bool blindWarningQueued;

        public int CurrentStageNumber => currentStage.StageNumber;
        public int CurrentGridSize => currentStage.GridSize;
        public int CurrentShuffleMoveCount => currentStage.ShuffleMoveCount;
        public GameMode CurrentGameMode => currentGameMode;
        public GameDifficulty CurrentDifficulty => currentDifficulty;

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

            if (!CaptureGameStartSnapshot())
            {
                enabled = false;
                return;
            }

            rankingScreen.CloseWithoutNotification();
            resultPopup.Hide();
            StartNewGame();
        }

        private void Update()
        {
            if (BackNavigationInput.WasPressedThisFrame())
            {
                HandleSystemBackRequested();
                return;
            }

            if (currentGameMode != GameMode.Hard || gameCompleted || gameFailed)
            {
                return;
            }

            previousHardPhase = hardModeRuntime.Phase;
            int previousPresentationRevision = hardModeRuntime.PresentationRevision;
            hardModeRuntime.Tick(Time.deltaTime);

            if (hardModeRuntime.BlindEnabled
                && hardModeRuntime.IsPlaying
                && !blindWarningQueued
                && hardModeRuntime.BlindCountdown > 0f
                && hardModeRuntime.BlindCountdown <= 1f)
            {
                blindWarningQueued = true;
                gameScreen.EnqueueRuleToast(
                    "잠시 후 가려지는 타일이 바뀝니다.",
                    HardRuleToastPriority.BlindOrFog,
                    1.2f);
            }

            if (hardModeRuntime.BlindRevision != observedBlindRevision)
            {
                observedBlindRevision = hardModeRuntime.BlindRevision;
                blindWarningQueued = false;
            }

            if (previousHardPhase == HardGamePhase.Memorizing
                && hardModeRuntime.Phase == HardGamePhase.Playing)
            {
                gameScreen.SetGuide("하드 모드가 시작되었습니다. 제한 시간 안에 퍼즐을 완성하세요.");
                gameScreen.SetHardStatus(string.Empty);
                RefreshCurrentBoard(true);
                RefreshHardControls();
            }

            if (previousHardPhase != HardGamePhase.Rotating
                && hardModeRuntime.Phase == HardGamePhase.Rotating)
            {
                bool returningToOrigin = hardModeRuntime.NextRotationReturnsToOrigin;
                gameScreen.SetHardStatus(returningToOrigin
                    ? "보드를 원래 방향으로 되돌리는 중입니다."
                    : "보드를 시계 방향으로 90° 회전하는 중입니다.");
                gameScreen.AnimateBoardQuarterTurn(
                    currentHardConfig.RotationAnimationDuration,
                    !returningToOrigin);
                RefreshCurrentBoard(false);
                gameScreen.EnqueueRuleToast(
                    returningToOrigin
                        ? "보드 화면이 원래 방향으로 돌아갑니다."
                        : "보드 화면이 시계 방향으로 90도 회전합니다.",
                    HardRuleToastPriority.RotationWarning,
                    currentHardConfig.RotationAnimationDuration + 0.5f);
            }
            else if (previousHardPhase == HardGamePhase.Rotating
                     && hardModeRuntime.Phase == HardGamePhase.Playing)
            {
                gameScreen.SetHardStatus(string.Empty);
                RefreshCurrentBoard(true);
                RefreshHardControls();
            }
            else if (hardModeRuntime.Phase == HardGamePhase.RotationWarning)
            {
                if (previousHardPhase != HardGamePhase.RotationWarning)
                {
                    gameScreen.SetHardStatus(string.Empty);
                    gameScreen.EnqueueRuleToast(
                        hardModeRuntime.NextRotationReturnsToOrigin
                            ? "잠시 후 보드 화면이 원래 방향으로 돌아갑니다."
                            : "잠시 후 보드 화면이 90도 회전합니다.",
                        HardRuleToastPriority.RotationWarning,
                        Mathf.Max(1f, currentHardConfig.RotationWarningDuration));
                }
            }

            RefreshHardHud();
            if (hardModeRuntime.PresentationRevision != previousPresentationRevision)
            {
                RefreshCurrentBoard(
                    hardModeRuntime.IsPlaying
                    || specialSelection != HardSpecialSelection.None);
            }
            gameScreen.SetElapsedTime(hardModeRuntime.ActiveElapsedTime);

            if (hardModeRuntime.Phase == HardGamePhase.Failed)
            {
                FailHardGame();
            }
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
            gameScreen.HintRequested += ToggleHint;
            gameScreen.ShuffleRequested += StartNewGame;
            gameScreen.BackRequested += HandleBackRequested;
            gameScreen.BackConfirmed += ReturnToGameSetup;
            gameScreen.BackCancelled += HandleBackCancelled;
            gameScreen.HardRuleToggled += HandleHardRuleToggled;
            gameScreen.HardSetupConfirmed += HandleHardSetupConfirmed;
            gameScreen.ExchangeRequested += HandleExchangeRequested;
            gameScreen.JumpRequested += HandleJumpRequested;
            gameScreen.SpecialSelectionCancelled += HandleSpecialSelectionCancelled;
            gameScreen.SpecialSelectionConfirmed += HandleSpecialSelectionConfirmed;
            gameScreen.RuleGuideRequested += HandleRuleGuideRequested;
            gameScreen.RuleGuideAcknowledged += HandleRuleGuideAcknowledged;
            gameScreen.RuleGuideClosed += HandleRuleGuideClosed;
            gameScreen.BalanceGuidePreviewRequested += HandleBalanceGuidePreviewRequested;
            gameScreen.BalanceGuideResetRequested += HandleBalanceGuideResetRequested;
            rankingScreen.Closed += HandleRankingClosed;
            resultPopup.RestartRequested += RestartGame;
            resultPopup.RankingRequested += OpenRankingFromResult;
            resultPopup.BackRequested += ReturnToGameSetup;
            resultPopup.NextStageRequested += StartNextStage;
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
                gameScreen.HintRequested -= ToggleHint;
                gameScreen.ShuffleRequested -= StartNewGame;
                gameScreen.BackRequested -= HandleBackRequested;
                gameScreen.BackConfirmed -= ReturnToGameSetup;
                gameScreen.BackCancelled -= HandleBackCancelled;
                gameScreen.HardRuleToggled -= HandleHardRuleToggled;
                gameScreen.HardSetupConfirmed -= HandleHardSetupConfirmed;
                gameScreen.ExchangeRequested -= HandleExchangeRequested;
                gameScreen.JumpRequested -= HandleJumpRequested;
                gameScreen.SpecialSelectionCancelled -= HandleSpecialSelectionCancelled;
                gameScreen.SpecialSelectionConfirmed -= HandleSpecialSelectionConfirmed;
                gameScreen.RuleGuideRequested -= HandleRuleGuideRequested;
                gameScreen.RuleGuideAcknowledged -= HandleRuleGuideAcknowledged;
                gameScreen.RuleGuideClosed -= HandleRuleGuideClosed;
                gameScreen.BalanceGuidePreviewRequested -= HandleBalanceGuidePreviewRequested;
                gameScreen.BalanceGuideResetRequested -= HandleBalanceGuideResetRequested;
            }
            if (rankingScreen != null) rankingScreen.Closed -= HandleRankingClosed;
            if (resultPopup != null)
            {
                resultPopup.RestartRequested -= RestartGame;
                resultPopup.RankingRequested -= OpenRankingFromResult;
                resultPopup.BackRequested -= ReturnToGameSetup;
                resultPopup.NextStageRequested -= StartNextStage;
            }
            if (gameTimer != null) gameTimer.ElapsedTimeChanged -= HandleElapsedTimeChanged;
            eventsSubscribed = false;
        }

        private void StartNewGame()
        {
            int[] generated = puzzleGenerator.Generate(
                currentStage.GridSize, currentStage.ShuffleMoveCount);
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
            int expectedCount = PuzzleGridDimensions.GetCellCount(currentStage.GridSize);
            if (board == null || board.Length != expectedCount)
            {
                FailGameInitialization(
                    $"Board data does not match the current {currentStage.DisplayName} stage.");
                return;
            }

            try
            {
                boardModel.Load(currentStage.GridSize, board);
            }
            catch (Exception exception)
            {
                FailGameInitialization($"Board data is invalid: {exception.Message}");
                return;
            }

            if (!gameScreen.Initialize(PlayerSession.PlayerId, currentStage.GridSize))
            {
                FailGameInitialization("Game screen could not initialize its board.");
                return;
            }

            if (rememberAsStartingBoard)
            {
                startingBoard = new int[board.Length];
                Array.Copy(board, startingBoard, board.Length);
            }

            boardSeed = ComputeStableBoardSeed(board);
            hardRuleSeed = unchecked(boardSeed * 397 ^ currentStage.GridSize * 31
                                     ^ currentHardConfig.RuleSetVersion);

            moveCount = 0;
            gameCompleted = false;
            gameFailed = false;
            hintVisible = false;
            resumeTimerAfterRanking = false;
            resumeHardAfterRanking = false;
            resumeTimerAfterBackConfirmation = false;
            resumeHardAfterBackConfirmation = false;
            rankingOpenedFromResult = false;
            completedRecord = null;
            completedRecordRegistered = false;
            previousHardPhase = HardGamePhase.Inactive;
            specialSelection = HardSpecialSelection.None;
            selectedTileValues.Clear();
            correctionPreviewValues.Clear();
            jumpCandidateIndices.Clear();
            firstExchangeValue = 0;
            secondExchangeValue = 0;
            selectedJumpIndex = -1;
            pendingExchange = default;
            hasPendingExchange = false;
            assistActionCount = 0;
            hardGuideContext = HardGuideContext.None;
            displayedGuideRules = HardRuleModifier.None;
            observedBlindRevision = 0;
            blindWarningQueued = false;
            situationGuideTracker.Reset();
            currentOfficialRules = GameDifficultyCatalog.GetOfficialHardRules(
                currentDifficulty);
            selectedHardRules = currentOfficialRules;
            currentRunIsCustomHardSetup = false;
            hintController.ResetAssist();
            gameTimer.ResetTimer();
            resultPopup.Hide();

            gameScreen.SetMoveCount(moveCount);
            gameScreen.SetHint(false, string.Empty);
            gameScreen.SetGameDifficulty(currentDifficulty);
            gameScreen.SetHardStatus(string.Empty);
            gameScreen.SetSpecialActionState(false, false, false, false);
            gameScreen.ClearRuleToasts();
            gameScreen.SetBoardContentVisible(true);
            gameScreen.HideBackConfirmation();

            if (currentGameMode == GameMode.Normal)
            {
                gameScreen.ShowStartPerkSelection(false);
                bool showRules = currentStage.GridSize > StageCatalog.StageOneGridSize;
                gameScreen.SetRuleGuideButtonState(showRules, showRules);
                gameScreen.SetGuide("빈칸과 붙어 있는 타일만 이동할 수 있습니다.");
                gameScreen.RefreshBoard(boardModel.Tiles, true);
                gameTimer.StartTimer();
                return;
            }

            if ((currentHardConfig.AvailableRules & currentOfficialRules)
                != currentOfficialRules)
            {
                FailGameInitialization(
                    $"{GameDifficultyCatalog.GetDisplayName(currentDifficulty)}에 필요한 "
                    + "하드 규칙이 HardModeConfig에서 비활성화되어 있습니다.");
                return;
            }

            hardModeRuntime.Initialize(
                currentHardConfig, currentStage.GridSize, hardRuleSeed,
                selectedHardRules);
            gameScreen.ConfigureHardSetup(currentDifficulty, currentOfficialRules);
            RefreshCurrentBoard(false);
            HardRuleModifier unseenRules = hardRuleGuideProgress
                .GetUnacknowledgedRules(currentOfficialRules);
            if (HardRuleGuidePolicy.ShouldShowInitial(
                    currentGameMode, gameScreen.BalanceTestUiAllowed, unseenRules))
            {
                hardGuideContext = HardGuideContext.InitialOnboarding;
                displayedGuideRules = unseenRules;
                gameScreen.ShowStartPerkSelection(false);
                gameScreen.SetBoardContentVisible(false);
                gameScreen.SetRuleGuideButtonState(false, false);
                gameScreen.SetGuide("처음 만나는 하드 규칙을 확인하세요.");
                gameScreen.ShowRuleGuide(
                    currentDifficulty, unseenRules, currentHardConfig, true);
            }
            else
            {
                ContinueToHardSetup();
            }
        }

        private void HandleHardRuleToggled(HardRuleModifier rule)
        {
            if (currentGameMode != GameMode.Hard || gameCompleted || gameFailed
                || hardModeRuntime.Phase != HardGamePhase.SelectingStartPerk
                || rule == HardRuleModifier.None
                || (((int)rule & ((int)rule - 1)) != 0)
                || (currentHardConfig.AvailableRules & rule) == 0
                || !gameScreen.BalanceTestUiAllowed)
            {
                return;
            }

            selectedHardRules ^= rule;
            selectedHardRules = currentHardConfig.FilterAvailableRules(selectedHardRules);
            currentRunIsCustomHardSetup = !GameDifficultyCatalog.IsOfficialRuleSet(
                currentDifficulty, selectedHardRules);
            RefreshHardSetupSelection();
        }

        private void HandleHardSetupConfirmed()
        {
            if (currentGameMode != GameMode.Hard || gameCompleted || gameFailed
                || hardModeRuntime.Phase != HardGamePhase.SelectingStartPerk)
            {
                return;
            }

            if (!gameScreen.BalanceTestUiAllowed)
            {
                selectedHardRules = currentOfficialRules;
                currentRunIsCustomHardSetup = false;
            }
            else
            {
                selectedHardRules = currentHardConfig.FilterAvailableRules(selectedHardRules);
                currentRunIsCustomHardSetup = !GameDifficultyCatalog.IsOfficialRuleSet(
                    currentDifficulty, selectedHardRules);
            }
            hardRuleSeed = unchecked(boardSeed * 397 ^ currentStage.GridSize * 31
                                     ^ currentHardConfig.RuleSetVersion
                                     ^ (int)selectedHardRules * 101
                                     ^ (int)HardStartBonus * 1009);
            hardModeRuntime.Initialize(
                currentHardConfig, currentStage.GridSize, hardRuleSeed,
                selectedHardRules);
            hardModeRuntime.ConfigureRewardTile(boardModel.Tiles);
            if (!hardModeRuntime.SelectStartPerk(HardStartBonus))
            {
                Debug.LogError("Hard mode setup could not be applied.");
                return;
            }

            observedBlindRevision = hardModeRuntime.BlindRevision;
            blindWarningQueued = false;
            gameScreen.EnqueueRuleToast(
                "노란 선물상자 타일을 정답 위치에 맞히면\n"
                + "숫자 교환을 한 번 사용할 수 있습니다.",
                HardRuleToastPriority.General,
                4.5f);

            observedBlindRevision = hardModeRuntime.BlindRevision;
            gameScreen.ShowStartPerkSelection(false);
            gameScreen.SetGuide("5초 동안 전체 타일을 기억하세요.");
            gameScreen.SetHardStatus("전체 공개 중에는 제한 시간이 흐르지 않습니다.");
            RefreshCurrentBoard(false);
            RefreshHardHud();
        }

        private void RefreshHardSetupSelection()
        {
            float timeLimit = currentHardConfig.CalculateTimeLimit(
                currentStage.GridSize, HardStartBonus, selectedHardRules);
            gameScreen.SetHardSetupSelection(
                selectedHardRules,
                currentHardConfig.AvailableRules,
                timeLimit);
        }

        private void ContinueToHardSetup()
        {
            hardGuideContext = HardGuideContext.None;
            displayedGuideRules = HardRuleModifier.None;
            gameScreen.SetBoardContentVisible(true);
            gameScreen.SetGuide(
                "노란 선물상자를 정답 위치에 맞히면 숫자 교환 1회를 획득합니다.");
            RefreshCurrentBoard(false);
            gameScreen.ShowStartPerkSelection(true);
            RefreshHardSetupSelection();
            RefreshHardHud();
            RefreshHardControls();
        }

        private void HandleRuleGuideRequested()
        {
            if (currentGameMode == GameMode.Normal)
            {
                if (currentStage.GridSize <= StageCatalog.StageOneGridSize
                    || gameCompleted || gameFailed
                    || hardGuideContext != HardGuideContext.None)
                {
                    return;
                }

                hardGuideContext = HardGuideContext.ManualDuringNormalPlay;
                displayedGuideRules = HardRuleModifier.None;
                gameTimer.Pause();
                gameScreen.DisableBoardInput();
                gameScreen.ShowRuleGuide(
                    currentDifficulty,
                    HardRuleModifier.None,
                    currentHardConfig,
                    false,
                    "현재 게임 규칙");
                gameScreen.SetRuleGuideButtonState(true, false);
                return;
            }

            if (hardGuideContext != HardGuideContext.None
                || !HardRuleGuidePolicy.CanOpenManual(
                    currentGameMode,
                    hardModeRuntime.Phase,
                    specialSelection != HardSpecialSelection.None,
                    gameCompleted,
                    gameFailed))
            {
                return;
            }

            hardGuideContext = HardGuideContext.ManualDuringPlay;
            displayedGuideRules = hardModeRuntime.SelectedRules;
            hardModeRuntime.Pause();
            gameScreen.DisableBoardInput();
            gameScreen.ShowRuleGuide(
                currentDifficulty,
                displayedGuideRules,
                currentHardConfig,
                false,
                "현재 적용 규칙");
            RefreshHardControls();
        }

        private void HandleRuleGuideAcknowledged()
        {
            if (hardGuideContext == HardGuideContext.InitialOnboarding)
            {
                hardRuleGuideProgress.AcknowledgeAll(displayedGuideRules);
            }
            FinishRuleGuide();
        }

        private void HandleRuleGuideClosed()
        {
            FinishRuleGuide();
        }

        private void FinishRuleGuide()
        {
            HardGuideContext closingContext = hardGuideContext;
            hardGuideContext = HardGuideContext.None;
            displayedGuideRules = HardRuleModifier.None;

            if (closingContext == HardGuideContext.InitialOnboarding)
            {
                ContinueToHardSetup();
            }
            else if (closingContext == HardGuideContext.ManualDuringPlay)
            {
                hardModeRuntime.Resume();
                RefreshCurrentBoard(hardModeRuntime.IsPlaying);
                RefreshHardHud();
                RefreshHardControls();
            }
            else if (closingContext == HardGuideContext.ManualDuringNormalPlay)
            {
                gameTimer.Resume();
                RefreshCurrentBoard(true);
                gameScreen.SetRuleGuideButtonState(true, true);
            }
            else if (closingContext == HardGuideContext.BalancePreview)
            {
                RefreshHardSetupSelection();
            }
        }

        private void HandleBalanceGuidePreviewRequested()
        {
            if (!gameScreen.BalanceTestUiAllowed
                || currentGameMode != GameMode.Hard
                || hardModeRuntime.Phase != HardGamePhase.SelectingStartPerk
                || hardGuideContext != HardGuideContext.None
                || selectedHardRules == HardRuleModifier.None)
            {
                return;
            }

            hardGuideContext = HardGuideContext.BalancePreview;
            displayedGuideRules = selectedHardRules;
            gameScreen.ShowRuleGuide(
                currentDifficulty,
                displayedGuideRules,
                currentHardConfig,
                false,
                "밸런스 테스트 규칙 미리 보기");
        }

        private void HandleBalanceGuideResetRequested()
        {
            if (!gameScreen.BalanceTestUiAllowed
                || currentGameMode != GameMode.Hard
                || hardModeRuntime.Phase != HardGamePhase.SelectingStartPerk)
            {
                return;
            }

            hardRuleGuideProgress.ResetAllCurrentVersions();
            gameScreen.SetHardStatus("규칙별 최초 안내 확인 상태를 초기화했습니다.");
        }

        private void ShowRuleSituationOnce(
            HardRuleModifier rule,
            HardRuleToastPriority priority)
        {
            if ((hardModeRuntime.SelectedRules & rule) == 0
                || !situationGuideTracker.TryMarkFirst(rule))
            {
                return;
            }

            HardRuleGuideEntry entry = HardRuleGuideCatalog.GetEntry(
                rule, currentHardConfig);
            gameScreen.EnqueueRuleToast(entry.TriggerMessage, priority);
        }

        private void HandleTileClicked(int tileIndex)
        {
            if (gameCompleted || gameFailed || tileIndex < 0
                || tileIndex >= boardModel.CellCount)
            {
                return;
            }

            if (currentGameMode == GameMode.Hard
                && specialSelection != HardSpecialSelection.None)
            {
                HandleSpecialTileSelection(tileIndex);
                return;
            }
            if (currentGameMode == GameMode.Hard && !hardModeRuntime.IsPlaying)
            {
                return;
            }

            int tileValue = boardModel.Tiles[tileIndex];
            if (currentGameMode == GameMode.Hard
                && !hardModeRuntime.CanMakeNormalMove(tileValue))
            {
                gameScreen.SetHardStatus(
                    "방금 움직인 타일은 즉시 되돌릴 수 없습니다. 다른 타일을 먼저 이동하세요.");
                gameScreen.PlayInvalidTileFeedback(tileIndex);
                ShowRuleSituationOnce(
                    HardRuleModifier.ImmediateUndoLock,
                    HardRuleToastPriority.UndoBlocked);
                return;
            }
            int destinationLogicalIndex = boardModel.EmptyIndex;
            if (!boardModel.TryMove(tileIndex))
            {
                gameScreen.PlayInvalidTileFeedback(tileIndex);
                return;
            }

            if (currentGameMode == GameMode.Hard)
            {
                bool rewardGranted = hardModeRuntime.NotifyNormalMove(
                    tileValue, destinationLogicalIndex);
                gameScreen.SetHardStatus(string.Empty);
                if (rewardGranted)
                {
                    gameScreen.EnqueueRuleToast(
                        $"선물상자 타일 {tileValue} 완성! 숫자 교환을 사용할 수 있습니다.",
                        HardRuleToastPriority.Result,
                        3.5f);
                }
                if (hardModeRuntime.FogEnabled)
                {
                    ShowRuleSituationOnce(
                        HardRuleModifier.Fog, HardRuleToastPriority.BlindOrFog);
                }
            }

            moveCount++;
            gameScreen.SetMoveCount(moveCount);
            RefreshCurrentBoard(true);
            gameScreen.PlayTileMoveFeedback(destinationLogicalIndex);
            if (boardModel.IsSolved()) CompleteGame();
            else if (hintVisible) RefreshHint();
            RefreshHardControls();
        }

        private void HandleExchangeRequested()
        {
            if (currentGameMode != GameMode.Hard || gameCompleted || gameFailed
                || !hardModeRuntime.BeginNumberExchange())
            {
                return;
            }

            specialSelection = HardSpecialSelection.NumberExchange;
            selectedTileValues.Clear();
            correctionPreviewValues.Clear();
            jumpCandidateIndices.Clear();
            firstExchangeValue = 0;
            secondExchangeValue = 0;
            selectedJumpIndex = -1;
            pendingExchange = default;
            hasPendingExchange = false;
            gameScreen.SetHardStatus("서로 바꿀 숫자 타일 두 개를 선택하세요.");
            RefreshCurrentBoard(true);
            RefreshHardControls();
        }

        private void HandleJumpRequested()
        {
            if (currentGameMode != GameMode.Hard || gameCompleted || gameFailed
                || !hardModeRuntime.BeginJump())
            {
                return;
            }

            specialSelection = HardSpecialSelection.Jump;
            selectedTileValues.Clear();
            correctionPreviewValues.Clear();
            jumpCandidateIndices.Clear();
            pendingExchange = default;
            hasPendingExchange = false;
            List<int> candidates = HardModeSpecialActions.GetSolvableJumpCandidates(
                boardModel.Tiles, currentStage.GridSize);
            for (int index = 0; index < candidates.Count; index++)
            {
                jumpCandidateIndices.Add(candidates[index]);
            }
            selectedJumpIndex = -1;

            if (jumpCandidateIndices.Count == 0)
            {
                hardModeRuntime.CancelSpecialSelection();
                specialSelection = HardSpecialSelection.None;
                gameScreen.SetHardStatus("현재 상태에는 해결 가능한 점프 후보가 없습니다.");
            }
            else
            {
                gameScreen.SetHardStatus("청록색 후보 중 빈칸으로 점프할 타일을 선택하세요.");
            }
            RefreshCurrentBoard(specialSelection != HardSpecialSelection.None);
            RefreshHardControls();
        }

        private void HandleSpecialTileSelection(int tileIndex)
        {
            int value = boardModel.Tiles[tileIndex];
            if (value == 0) return;

            if (specialSelection == HardSpecialSelection.Jump)
            {
                if (!jumpCandidateIndices.Contains(tileIndex)) return;
                selectedJumpIndex = selectedJumpIndex == tileIndex ? -1 : tileIndex;
                selectedTileValues.Clear();
                if (selectedJumpIndex >= 0) selectedTileValues.Add(value);
            }
            else if (specialSelection == HardSpecialSelection.NumberExchange)
            {
                if (value == firstExchangeValue)
                {
                    firstExchangeValue = secondExchangeValue;
                    secondExchangeValue = 0;
                }
                else if (value == secondExchangeValue)
                {
                    secondExchangeValue = 0;
                }
                else if (firstExchangeValue == 0)
                {
                    firstExchangeValue = value;
                }
                else
                {
                    secondExchangeValue = value;
                }

                selectedTileValues.Clear();
                if (firstExchangeValue > 0) selectedTileValues.Add(firstExchangeValue);
                if (secondExchangeValue > 0) selectedTileValues.Add(secondExchangeValue);
                UpdateExchangePreview();
            }

            RefreshCurrentBoard(true);
            RefreshHardControls();
        }

        private void HandleSpecialSelectionCancelled()
        {
            if (specialSelection == HardSpecialSelection.None
                || !hardModeRuntime.CancelSpecialSelection())
            {
                return;
            }

            ResetSpecialSelection();
            gameScreen.SetHardStatus(string.Empty);
            RefreshCurrentBoard(true);
            RefreshHardControls();
        }

        private void HandleSpecialSelectionConfirmed()
        {
            if (specialSelection == HardSpecialSelection.NumberExchange)
            {
                ConfirmNumberExchange();
            }
            else if (specialSelection == HardSpecialSelection.Jump)
            {
                ConfirmJump();
            }
        }

        private void ConfirmNumberExchange()
        {
            if (firstExchangeValue <= 0 || secondExchangeValue <= 0
                || !hasPendingExchange)
            {
                gameScreen.SetHardStatus("해결 가능한 숫자 교환을 만들 수 없습니다.");
                return;
            }

            int selectedFirst = firstExchangeValue;
            int selectedSecond = secondExchangeValue;
            NumberExchangeResult exchange = pendingExchange;
            boardModel.Load(currentStage.GridSize, exchange.Board);
            if (!hardModeRuntime.CompleteNumberExchange())
            {
                Debug.LogError("Number exchange state could not be completed.");
                return;
            }
            assistActionCount++;
            ResetSpecialSelection();
            string correction = exchange.UsedCorrection
                ? $" 해결 가능성 유지를 위해 {exchange.CorrectionFirst}↔{exchange.CorrectionSecond}도 보정 교환했습니다."
                : string.Empty;
            gameScreen.SetHardStatus(
                $"{selectedFirst}↔{selectedSecond} 교환을 적용했습니다.{correction}");
            RefreshAfterSpecialAction();
        }

        private void ConfirmJump()
        {
            if (selectedJumpIndex < 0
                || !HardModeSpecialActions.TryApplyJump(
                    boardModel.Tiles,
                    currentStage.GridSize,
                    selectedJumpIndex,
                    out int[] jumpedBoard))
            {
                gameScreen.SetHardStatus("선택한 타일은 해결 가능한 점프 후보가 아닙니다.");
                return;
            }

            boardModel.Load(currentStage.GridSize, jumpedBoard);
            if (!hardModeRuntime.CompleteJump())
            {
                Debug.LogError("Jump state could not be completed.");
                return;
            }
            assistActionCount++;
            moveCount++;
            gameScreen.SetMoveCount(moveCount);
            ResetSpecialSelection();
            gameScreen.SetHardStatus("선택한 타일을 빈칸으로 점프했습니다.");
            RefreshAfterSpecialAction();
        }

        private void RefreshAfterSpecialAction()
        {
            RefreshCurrentBoard(true);
            RefreshHardControls();
            if (boardModel.IsSolved())
            {
                CompleteGame();
            }
            else if (hintVisible)
            {
                RefreshHint();
            }
        }

        private void ResetSpecialSelection()
        {
            specialSelection = HardSpecialSelection.None;
            selectedTileValues.Clear();
            correctionPreviewValues.Clear();
            jumpCandidateIndices.Clear();
            firstExchangeValue = 0;
            secondExchangeValue = 0;
            selectedJumpIndex = -1;
            pendingExchange = default;
            hasPendingExchange = false;
        }

        private void UpdateExchangePreview()
        {
            correctionPreviewValues.Clear();
            pendingExchange = default;
            hasPendingExchange = false;
            if (firstExchangeValue <= 0 || secondExchangeValue <= 0)
            {
                gameScreen.SetHardStatus("서로 바꿀 숫자 타일 두 개를 선택하세요.");
                return;
            }

            hasPendingExchange = HardModeSpecialActions.TryExchangeValues(
                boardModel.Tiles,
                currentStage.GridSize,
                firstExchangeValue,
                secondExchangeValue,
                hardModeRuntime.RewardTileValue,
                out pendingExchange);
            if (!hasPendingExchange)
            {
                gameScreen.SetHardStatus(
                    "이 교환은 현재 진행도를 개선하지 않습니다. 다른 타일을 선택하세요.");
                return;
            }

            if (pendingExchange.UsedCorrection)
            {
                correctionPreviewValues.Add(pendingExchange.CorrectionFirst);
                correctionPreviewValues.Add(pendingExchange.CorrectionSecond);
                gameScreen.SetHardStatus(
                    $"주 교환 {firstExchangeValue}↔{secondExchangeValue}, "
                    + $"보정 교환 {pendingExchange.CorrectionFirst}↔{pendingExchange.CorrectionSecond}. 확인할까요?");
            }
            else
            {
                gameScreen.SetHardStatus(
                    $"주 교환 {firstExchangeValue}↔{secondExchangeValue}. 확인할까요?");
            }
        }

        private void ToggleHint()
        {
            if (currentGameMode != GameMode.Normal
                || currentStage.GridSize != StageCatalog.StageOneGridSize
                || gameCompleted || gameFailed
                || specialSelection != HardSpecialSelection.None)
            {
                return;
            }

            hintVisible = !hintVisible;
            if (hintVisible) RefreshHint();
            else gameScreen.SetHint(false, string.Empty);
        }

        private void RefreshHint()
        {
            PuzzleHint hint = hintController.RequestHint(
                boardModel.CopyTiles(), currentStage.GridSize);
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
            if (currentGameMode == GameMode.Hard)
            {
                hardModeRuntime.MarkCleared();
            }
            RefreshCurrentBoard(false);
            gameScreen.ClearRuleToasts();
            gameScreen.SetRuleGuideButtonState(false, false);

            float clearTime = currentGameMode == GameMode.Hard
                ? hardModeRuntime.ActiveElapsedTime
                : gameTimer.ElapsedTime;
            completedRecord = new GameRecord
            {
                schemaVersion = GameRecord.CurrentSchemaVersion,
                recordUuid = Guid.NewGuid().ToString(),
                stageNumber = currentStage.StageNumber,
                gridSize = currentStage.GridSize,
                playerId = PlayerSession.PlayerId,
                moveCount = moveCount,
                clearTime = clearTime,
                completedAt = DateTime.UtcNow.ToString("O"),
                gameMode = currentGameMode,
                gameDifficulty = currentDifficulty,
                isCustomHardSetup = currentRunIsCustomHardSetup,
                hardRuleSetVersion = currentGameMode == GameMode.Hard
                    ? currentHardConfig.RuleSetVersion
                    : 0,
                selectedStartPerk = currentGameMode == GameMode.Hard
                    ? hardModeRuntime.SelectedStartPerk
                    : HardStartPerk.None,
                selectedHardRules = currentGameMode == GameMode.Hard
                    ? hardModeRuntime.SelectedRules
                    : HardRuleModifier.None,
                initialTimeLimit = currentGameMode == GameMode.Hard
                    ? hardModeRuntime.InitialTimeLimit
                    : 0f,
                remainingTime = currentGameMode == GameMode.Hard
                    ? hardModeRuntime.RemainingTime
                    : 0f,
                numberExchangeUsed = currentGameMode == GameMode.Hard
                                     && hardModeRuntime.NumberExchangeUsed,
                jumpUsed = currentGameMode == GameMode.Hard && hardModeRuntime.JumpUsed,
                assistActionCount = currentGameMode == GameMode.Hard
                    ? assistActionCount
                    : 0,
                boardSeed = boardSeed,
                hardRuleSeed = currentGameMode == GameMode.Hard ? hardRuleSeed : 0,
                usedOptimalHint = hintController.UsedAssist,
                eligibleForLeaderboard = !hintController.UsedAssist
                                             && !currentRunIsCustomHardSetup,
                clientVersion = Application.version
            };
            completedRecordRegistered =
                completedRecord.eligibleForLeaderboard;
            if (GameRecordRepository.AddRecord(completedRecord))
            {
                TilePuzzleNetworkRuntime.Instance.RecordSync.Enqueue(
                    completedRecord);
            }
            gameScreen.SetGuide("퍼즐을 완성했습니다!");
            gameScreen.SetHardStatus(string.Empty);
            resultPopup.Show(completedRecord, completedRecordRegistered, currentStage);
        }

        private void FailHardGame()
        {
            if (gameFailed)
            {
                return;
            }

            gameFailed = true;
            gameTimer.Stop();
            gameScreen.ShowStartPerkSelection(false);
            gameScreen.DisableBoardInput();
            gameScreen.ClearRuleToasts();
            gameScreen.SetRuleGuideButtonState(false, false);
            gameScreen.SetGuide("제한 시간이 끝났습니다.");
            gameScreen.SetHardStatus("실패 기록은 순위표에 저장되지 않습니다.");
            resultPopup.ShowFailure(PlayerSession.PlayerId, currentStage, currentDifficulty);
        }

        private void OpenRankingFromResult()
        {
            OpenRanking(true);
        }

        private void OpenRanking(bool fromResult)
        {
            rankingOpenedFromResult = fromResult && gameCompleted && completedRecord != null;
            resumeTimerAfterRanking = currentGameMode == GameMode.Normal
                                      && gameTimer.IsRunning
                                      && !gameCompleted;
            resumeHardAfterRanking = currentGameMode == GameMode.Hard
                                     && !gameCompleted
                                     && !gameFailed
                                     && hardModeRuntime.Phase != HardGamePhase.Inactive;

            if (currentGameMode == GameMode.Hard && resumeHardAfterRanking)
            {
                hardModeRuntime.Pause();
                gameScreen.DisableBoardInput();
            }
            else
            {
                gameTimer.Pause();
            }

            resultPopup.Hide();
            rankingScreen.OpenForStage(
                currentStage.StageNumber, currentStage.GridSize, currentDifficulty);
        }

        private void HandleRankingClosed()
        {
            if (rankingOpenedFromResult && completedRecord != null)
            {
                resultPopup.Show(completedRecord, completedRecordRegistered, currentStage);
            }
            else if (resumeHardAfterRanking && !gameCompleted && !gameFailed)
            {
                hardModeRuntime.Resume();
                RefreshCurrentBoard(
                    hardModeRuntime.IsPlaying
                    || specialSelection != HardSpecialSelection.None);
                RefreshHardControls();
            }
            else if (resumeTimerAfterRanking && !gameCompleted)
            {
                gameTimer.Resume();
            }

            rankingOpenedFromResult = false;
            resumeTimerAfterRanking = false;
            resumeHardAfterRanking = false;
        }

        private void HandleSystemBackRequested()
        {
            if (rankingScreen.IsVisible)
            {
                rankingScreen.Close();
                return;
            }

            if (gameScreen.IsBackConfirmationVisible)
            {
                gameScreen.CancelBackConfirmation();
                return;
            }

            if (gameScreen.IsRuleGuideVisible && gameScreen.TryHandleRuleGuideBack())
            {
                return;
            }

            if (resultPopup.IsVisible)
            {
                ReturnToGameSetup();
                return;
            }

            HandleBackRequested();
        }

        private void HandleBackRequested()
        {
            if (specialSelection != HardSpecialSelection.None)
            {
                HandleSpecialSelectionCancelled();
                return;
            }

            if (gameCompleted || gameFailed)
            {
                ReturnToGameSetup();
                return;
            }

            if (gameScreen.IsBackConfirmationVisible)
            {
                return;
            }

            resumeTimerAfterBackConfirmation = currentGameMode == GameMode.Normal
                                               && gameTimer.IsRunning;
            resumeHardAfterBackConfirmation = currentGameMode == GameMode.Hard
                                              && hardModeRuntime.Phase
                                              != HardGamePhase.Inactive
                                              && hardModeRuntime.Phase
                                              != HardGamePhase.Paused
                                              && hardModeRuntime.Phase
                                              != HardGamePhase.Cleared
                                              && hardModeRuntime.Phase
                                              != HardGamePhase.Failed;

            if (resumeHardAfterBackConfirmation)
            {
                hardModeRuntime.Pause();
            }
            else if (resumeTimerAfterBackConfirmation)
            {
                gameTimer.Pause();
            }

            gameScreen.DisableBoardInput();
            gameScreen.ShowBackConfirmation();
        }

        private void HandleBackCancelled()
        {
            if (resumeHardAfterBackConfirmation && !gameCompleted && !gameFailed)
            {
                hardModeRuntime.Resume();
                RefreshCurrentBoard(
                    hardModeRuntime.IsPlaying
                    || specialSelection != HardSpecialSelection.None);
                RefreshHardHud();
                RefreshHardControls();
            }
            else if (resumeTimerAfterBackConfirmation && !gameCompleted)
            {
                gameTimer.Resume();
                RefreshCurrentBoard(true);
            }

            resumeTimerAfterBackConfirmation = false;
            resumeHardAfterBackConfirmation = false;
        }

        private void ReturnToGameSetup()
        {
            gameTimer.Stop();
            if (currentGameMode == GameMode.Hard && !gameCompleted && !gameFailed)
            {
                hardModeRuntime.Pause();
            }
            resumeTimerAfterBackConfirmation = false;
            resumeHardAfterBackConfirmation = false;
            gameScreen.HideBackConfirmation();
            resultPopup.Hide();
            BackNavigationSession.RequestMainMenu(MainMenuReturnTarget.GameSetup);
            SceneNavigator.LoadMainMenu();
        }

        private void StartNextStage()
        {
            if (!gameCompleted
                || !StageCatalog.TryGetNextStage(currentStage, out RuntimeStageConfig nextStage))
            {
                return;
            }

            if (!StageSelectionSession.TrySelectGridSize(nextStage.GridSize))
            {
                Debug.LogError($"Could not select the next stage: {nextStage.DisplayName}.");
                return;
            }

            gameTimer.Stop();
            resultPopup.Hide();
            SceneNavigator.LoadGame();
        }

        private void HandleElapsedTimeChanged(float elapsedTime)
        {
            if (currentGameMode == GameMode.Normal)
            {
                gameScreen.SetElapsedTime(elapsedTime);
            }
        }

        private void RefreshHardHud()
        {
            gameScreen.SetHardHud(hardModeRuntime.RemainingTime);
        }

        private void RefreshCurrentBoard(bool inputEnabled)
        {
            if (currentGameMode == GameMode.Normal)
            {
                gameScreen.RefreshBoard(boardModel.Tiles, inputEnabled);
                return;
            }

            TilePresentationState[] presentation = HardModePresentationBuilder.Build(
                boardModel.Tiles,
                currentStage.GridSize,
                boardModel.EmptyIndex,
                hardModeRuntime,
                inputEnabled,
                specialSelection != HardSpecialSelection.None,
                selectedTileValues,
                correctionPreviewValues,
                jumpCandidateIndices,
                specialSelection == HardSpecialSelection.Jump,
                firstExchangeValue,
                secondExchangeValue,
                specialSelection == HardSpecialSelection.Jump);
            gameScreen.RefreshBoardPresentation(
                boardModel.Tiles, presentation, hardModeRuntime.VisualQuarterTurns);
        }

        private void RefreshHardControls()
        {
            if (currentGameMode != GameMode.Hard)
            {
                gameScreen.SetSpecialActionState(false, false, false, false);
                bool showRules = currentStage.GridSize > StageCatalog.StageOneGridSize
                                 && !gameCompleted && !gameFailed;
                gameScreen.SetRuleGuideButtonState(showRules, showRules);
                return;
            }

            bool normalPlay = hardModeRuntime.IsPlaying
                              && specialSelection == HardSpecialSelection.None;
            bool hasJumpCandidate = normalPlay
                                    && hardModeRuntime.JumpUses > 0
                                    && HardModeSpecialActions.GetSolvableJumpCandidates(
                                        boardModel.Tiles, currentStage.GridSize).Count > 0;
            bool selectionActive = specialSelection != HardSpecialSelection.None;
            bool confirmInteractable = specialSelection == HardSpecialSelection.NumberExchange
                ? hasPendingExchange
                : specialSelection == HardSpecialSelection.Jump && selectedJumpIndex >= 0;
            gameScreen.SetSpecialActionState(
                normalPlay && hardModeRuntime.ExchangeUses > 0,
                hasJumpCandidate,
                selectionActive,
                confirmInteractable,
                specialSelection == HardSpecialSelection.Jump);
            bool guideInteractable = HardRuleGuidePolicy.CanOpenManual(
                currentGameMode,
                hardModeRuntime.Phase,
                selectionActive,
                gameCompleted,
                gameFailed);
            gameScreen.SetRuleGuideButtonState(true, guideInteractable);
        }

        private static int ComputeStableBoardSeed(int[] board)
        {
            unchecked
            {
                int hash = 17;
                for (int index = 0; index < board.Length; index++)
                {
                    hash = hash * 31 + board[index];
                }
                return hash;
            }
        }

        private bool CaptureGameStartSnapshot()
        {
            RuntimeGameStartConfig start = ResolveGameStartSnapshot(stageConfig);
            stageSnapshotInitialized = start.IsValid;
            if (!stageSnapshotInitialized)
            {
                Debug.LogError(
                    "GameFlowController could not resolve a valid game start configuration.");
                return false;
            }

            currentStage = start.Stage;
            currentDifficulty = start.Difficulty;
            currentGameMode = start.GameMode;
            currentHardConfig = (hardModeConfig ?? new HardModeConfig()).CreateRuntimeSnapshot();
            return true;
        }

        public static RuntimeGameStartConfig ResolveGameStartSnapshot(StageConfig fallback)
        {
            RuntimeStageConfig stage = ResolveStageSnapshot(fallback);
            GameDifficulty difficulty = StageSelectionSession.HasSelection
                ? StageSelectionSession.CurrentDifficulty
                : GameDifficulty.Difficulty1;
            return new RuntimeGameStartConfig(stage, difficulty);
        }

        public static RuntimeStageConfig ResolveStageSnapshot(StageConfig fallback)
        {
            if (StageSelectionSession.HasSelection)
            {
                return StageSelectionSession.Current;
            }

            return fallback != null
                ? fallback.CreateRuntimeSnapshot()
                : StageCatalog.DefaultStage;
        }

        private void FailGameInitialization(string message)
        {
            Debug.LogError(message);
            gameTimer.Stop();
            gameScreen.DisableBoardInput();
            enabled = false;
        }
    }
}
