using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace TilePuzzle
{
    public enum PuzzleTutorialTopic
    {
        BasicMovement,
        Blind,
        Fog,
        ImmediateUndoLock,
        Rotation,
        RewardTile,
        NumberExchange,
        Jump
    }

    /// <summary>
    /// Independent practice board. It reuses the production model, board view,
    /// Tile prefab and special-action rules without touching game records.
    /// </summary>
    public sealed class HardRuleGuideDemoController : MonoBehaviour
    {
        private const float RotationWarningPreviewDelay = 2f;
        private const float RotationStartPreviewDelay = 3f;
        [SerializeField] private PuzzleBoardView boardView;
        [SerializeField] private Text captionText;
        [SerializeField] private Button exchangeActionButton;
        [SerializeField] private Button jumpActionButton;

        private readonly PuzzleBoardModel boardModel = new PuzzleBoardModel();
        private readonly PuzzleGenerator practiceGenerator = new PuzzleGenerator();
        private readonly HashSet<int> selectedValues = new HashSet<int>();
        private readonly HashSet<int> candidateIndices = new HashSet<int>();
        private readonly Dictionary<int, HashSet<int>> exchangePartnersByValue =
            new Dictionary<int, HashSet<int>>();
        private HardModeRuntime runtime;
        private RuntimeHardModeConfig config;
        private PuzzleTutorialTopic activeTopic;
        private HardRuleModifier activeRule = HardRuleModifier.None;
        private float rotationPreviewElapsed;
        private bool rotationWarningShown;
        private bool rotationStarted;
        private string interactionFeedback = string.Empty;
        private float interactionFeedbackRemaining;
        private int firstExchangeValue;
        private int secondExchangeValue;
        private int selectedJumpIndex = -1;
        private bool exchangeInputArmed;
        private bool jumpInputArmed;
        private bool rewardExchangeUnlocked;
        private int[] lastRandomPracticeBoard;

        public HardRuleModifier ActiveRule => activeRule;
        public PuzzleTutorialTopic ActiveTopic => activeTopic;
        public int GridSize => boardModel.GridSize;
        public bool RewardExchangeUnlocked => rewardExchangeUnlocked;
        public int RewardTileValue => runtime?.RewardTileValue ?? 0;
        public int PracticeCandidateCount => candidateIndices.Count;
        public int ExchangeCandidateValueCount => exchangePartnersByValue.Count;
        public float BlindChangeInterval => config.BlindChangeInterval;
        public float BlindCountdown => runtime?.BlindCountdown ?? 0f;
        public bool HasPendingExchange =>
            firstExchangeValue > 0 && secondExchangeValue > 0;
        public bool HasPendingJump => selectedJumpIndex >= 0;
        public bool ExchangeInputArmed => exchangeInputArmed;
        public bool JumpInputArmed => jumpInputArmed;

        private void Awake()
        {
            if (boardView != null)
            {
                boardView.TileClicked += HandleTileClicked;
            }
            if (exchangeActionButton != null)
            {
                exchangeActionButton.onClick.AddListener(BeginExchangeSelection);
            }
            if (jumpActionButton != null)
            {
                jumpActionButton.onClick.AddListener(BeginJumpSelection);
            }
        }

        private void OnDestroy()
        {
            if (boardView != null)
            {
                boardView.TileClicked -= HandleTileClicked;
            }
            if (exchangeActionButton != null)
            {
                exchangeActionButton.onClick.RemoveListener(BeginExchangeSelection);
            }
            if (jumpActionButton != null)
            {
                jumpActionButton.onClick.RemoveListener(BeginJumpSelection);
            }
        }

        private void Update()
        {
            if (runtime == null)
            {
                return;
            }

            float deltaTime = Mathf.Max(0f, Time.unscaledDeltaTime);
            if (interactionFeedbackRemaining > 0f)
            {
                interactionFeedbackRemaining = Mathf.Max(
                    0f, interactionFeedbackRemaining - deltaTime);
            }

            if (activeTopic == PuzzleTutorialTopic.Rotation)
            {
                UpdateRotationPreview(deltaTime);
            }
            else if (activeRule != HardRuleModifier.None)
            {
                int presentationRevision = runtime.PresentationRevision;
                runtime.Tick(deltaTime);
                if (runtime.PresentationRevision != presentationRevision)
                {
                    RefreshBoard();
                }
            }

            RefreshCaption();
        }

        public bool ShowRule(
            HardRuleModifier rule,
            RuntimeHardModeConfig runtimeConfig,
            int requestedGridSize)
        {
            if (!TryGetTopic(rule, out PuzzleTutorialTopic topic))
            {
                return false;
            }
            return ShowTopic(topic, runtimeConfig, requestedGridSize);
        }

        public bool ShowTopic(
            PuzzleTutorialTopic topic,
            RuntimeHardModeConfig runtimeConfig,
            int requestedGridSize)
        {
            if (boardView == null || captionText == null)
            {
                return false;
            }

            int gridSize = StageConfig.IsSupportedGridSize(requestedGridSize)
                ? requestedGridSize
                : StageCatalog.StageOneGridSize;
            gameObject.SetActive(true);
            ConfigureCaptionLayout();
            Canvas.ForceUpdateCanvases();

            config = runtimeConfig;
            activeTopic = topic;
            activeRule = GetRule(topic);
            runtime = new HardModeRuntime();
            runtime.Initialize(config, gridSize, 4173 + (int)topic, activeRule);
            runtime.SelectStartPerk(
                topic == PuzzleTutorialTopic.Jump
                    ? HardStartPerk.JumpCharge
                    : HardStartPerk.None);
            runtime.Tick(config.FullBoardPreviewDuration + 0.01f);

            selectedValues.Clear();
            candidateIndices.Clear();
            exchangePartnersByValue.Clear();
            firstExchangeValue = 0;
            secondExchangeValue = 0;
            selectedJumpIndex = -1;
            exchangeInputArmed = false;
            jumpInputArmed = false;
            rewardExchangeUnlocked = false;

            bool boardPrepared;
            if (topic == PuzzleTutorialTopic.NumberExchange)
            {
                boardPrepared = LoadRandomExchangePracticeBoard(gridSize);
            }
            else if (topic == PuzzleTutorialTopic.Jump)
            {
                boardPrepared = LoadRandomJumpPracticeBoard(gridSize);
            }
            else
            {
                boardModel.Load(gridSize, CreatePracticeBoard(gridSize, topic));
                boardPrepared = true;
            }

            if (!boardPrepared)
            {
                return false;
            }

            if (topic == PuzzleTutorialTopic.RewardTile)
            {
                runtime.ConfigureRewardTile(boardModel.Tiles);
            }

            rotationPreviewElapsed = 0f;
            rotationWarningShown = false;
            rotationStarted = false;
            interactionFeedback = string.Empty;
            interactionFeedbackRemaining = 0f;

            if (!boardView.Initialize(gridSize))
            {
                return false;
            }

            UpdatePracticeActionButtons();
            RefreshBoard();
            RefreshCaption();
            return true;
        }

        public void HideRule()
        {
            activeRule = HardRuleModifier.None;
            runtime = null;
            selectedValues.Clear();
            candidateIndices.Clear();
            exchangePartnersByValue.Clear();
            interactionFeedback = string.Empty;
            interactionFeedbackRemaining = 0f;
            rewardExchangeUnlocked = false;
            firstExchangeValue = 0;
            secondExchangeValue = 0;
            selectedJumpIndex = -1;
            exchangeInputArmed = false;
            jumpInputArmed = false;
            UpdatePracticeActionButtons();
            gameObject.SetActive(false);
        }

        public static bool SupportsRule(HardRuleModifier rule)
        {
            return TryGetTopic(rule, out _);
        }

        public int[] GetPracticeCandidateIndices()
        {
            int[] result = new int[candidateIndices.Count];
            candidateIndices.CopyTo(result);
            Array.Sort(result);
            return result;
        }

        public int FindPracticeTileIndex(int tileValue)
        {
            for (int index = 0; index < boardModel.CellCount; index++)
            {
                if (boardModel.Tiles[index] == tileValue)
                {
                    return index;
                }
            }
            return -1;
        }

        public int[] CopyPracticeTiles()
        {
            return boardModel.CopyTiles();
        }

        public int[] GetCurrentBlindValues()
        {
            var values = new List<int>();
            for (int value = 1; value < boardModel.CellCount; value++)
            {
                if (runtime != null && runtime.IsBlindValue(value))
                {
                    values.Add(value);
                }
            }
            values.Sort();
            return values.ToArray();
        }

        public void SelectPracticeTile(int logicalIndex)
        {
            HandleTileClicked(logicalIndex);
        }

        private void HandleTileClicked(int logicalIndex)
        {
            if (runtime == null
                || runtime.Phase == HardGamePhase.Rotating
                || logicalIndex < 0
                || logicalIndex >= boardModel.CellCount)
            {
                return;
            }

            if (activeTopic == PuzzleTutorialTopic.RewardTile
                && rewardExchangeUnlocked)
            {
                HandleExchangePractice(logicalIndex);
                return;
            }
            if (activeTopic == PuzzleTutorialTopic.NumberExchange)
            {
                HandleExchangePractice(logicalIndex);
                return;
            }
            if (activeTopic == PuzzleTutorialTopic.Jump)
            {
                HandleJumpPractice(logicalIndex);
                return;
            }

            int tileValue = boardModel.Tiles[logicalIndex];
            if (!runtime.CanMakeNormalMove(tileValue))
            {
                ShowInteractionFeedback(
                    $"타일 {tileValue}은 방금 움직였습니다. 즉시 되돌리기 X");
                boardView?.PlayInvalidFeedback(logicalIndex);
                RefreshBoard();
                return;
            }

            int destinationIndex = boardModel.EmptyIndex;
            if (!boardModel.TryMove(logicalIndex))
            {
                ShowInteractionFeedback("빈칸과 붙어 있는 타일을 눌러 보세요.");
                boardView?.PlayInvalidFeedback(logicalIndex);
                return;
            }

            bool rewardGranted = runtime.NotifyNormalMove(tileValue, destinationIndex);
            switch (activeTopic)
            {
                case PuzzleTutorialTopic.BasicMovement:
                    ShowInteractionFeedback(
                        $"타일 {tileValue}을 빈칸으로 이동했습니다.");
                    break;
                case PuzzleTutorialTopic.Blind:
                    // The live Blind explanation stays visible above the board.
                    break;
                case PuzzleTutorialTopic.Fog:
                    ShowInteractionFeedback("빈칸을 따라 밝은 시야 영역이 이동했습니다.");
                    break;
                case PuzzleTutorialTopic.ImmediateUndoLock:
                    ShowInteractionFeedback(
                        $"타일 {tileValue}을 움직였습니다. 같은 타일을 바로 다시 눌러 보세요.");
                    break;
                case PuzzleTutorialTopic.Rotation:
                    ShowInteractionFeedback(
                        "화면이 돌아가도 타일은 논리적 빈칸으로 이동합니다.\n"
                        + "클리어는 회전 전과 같은 숫자 순서로 판정합니다.");
                    break;
                case PuzzleTutorialTopic.RewardTile:
                    if (rewardGranted)
                    {
                        rewardExchangeUnlocked = true;
                        if (LoadRandomExchangePracticeBoard(boardModel.GridSize))
                        {
                            ShowInteractionFeedback(
                                "선물상자 보상 획득! 타일을 무작위로 섞었습니다. "
                                + "청록색 타일 두 개를 눌러 교환해 보세요.");
                        }
                        else
                        {
                            rewardExchangeUnlocked = false;
                            ShowInteractionFeedback(
                                "교환 연습 보드를 만들지 못했습니다. 다시 체험해 주세요.");
                        }
                    }
                    else
                    {
                        ShowInteractionFeedback(
                            "노란 선물상자 타일을 정답 칸으로 이동해 보세요.");
                    }
                    break;
            }

            UpdatePracticeActionButtons();
            RefreshBoard();
            if (!rewardGranted)
            {
                boardView?.PlayMoveFeedback(destinationIndex);
            }
        }

        private void HandleExchangePractice(int logicalIndex)
        {
            if (!exchangeInputArmed)
            {
                ShowInteractionFeedback(
                    "아래 교환 버튼을 먼저 누르면 타일을 선택할 수 있습니다.");
                return;
            }

            int value = boardModel.Tiles[logicalIndex];
            if (firstExchangeValue == 0)
            {
                if (!exchangePartnersByValue.ContainsKey(value))
                {
                    ShowInteractionFeedback(
                        "청록색으로 표시된 여러 숫자 중 하나를 먼저 선택하세요.");
                    return;
                }
                firstExchangeValue = value;
                secondExchangeValue = 0;
                selectedValues.Add(value);
                ShowExchangePartners(value);
                UpdatePracticeActionButtons();
                ShowInteractionFeedback(
                    $"타일 {value} 선택. 함께 교환할 청록색 타일을 하나 고르세요.");
                RefreshBoard();
                return;
            }
            if (value == firstExchangeValue)
            {
                ShowAllExchangeCandidates();
                firstExchangeValue = 0;
                secondExchangeValue = 0;
                selectedValues.Clear();
                UpdatePracticeActionButtons();
                ShowInteractionFeedback("첫 번째 선택을 취소했습니다.");
                RefreshBoard();
                return;
            }
            if (!exchangePartnersByValue.TryGetValue(
                    firstExchangeValue,
                    out HashSet<int> partners)
                || !partners.Contains(value))
            {
                ShowInteractionFeedback("현재 선택과 안전하게 교환 가능한 타일을 고르세요.");
                return;
            }

            if (secondExchangeValue > 0)
            {
                selectedValues.Remove(secondExchangeValue);
            }
            secondExchangeValue = value;
            selectedValues.Add(value);
            ShowInteractionFeedback(
                "두 타일을 선택했습니다. 숫자를 교환합니다.");
            ExecuteSelectedExchange();
        }

        public void ExecuteSelectedExchange()
        {
            bool exchangeTopic =
                activeTopic == PuzzleTutorialTopic.NumberExchange
                || (activeTopic == PuzzleTutorialTopic.RewardTile
                    && rewardExchangeUnlocked);
            if (!exchangeTopic || !HasPendingExchange)
            {
                return;
            }

            if (!HardModeSpecialActions.TryExchangeValues(
                    boardModel.Tiles,
                    boardModel.GridSize,
                    firstExchangeValue,
                    secondExchangeValue,
                    runtime?.RewardTileValue ?? 0,
                    out NumberExchangeResult result,
                    false))
            {
                ShowInteractionFeedback("이 조합은 해결 가능성을 유지할 수 없습니다.");
                return;
            }

            boardModel.Load(boardModel.GridSize, result.Board);
            selectedValues.Clear();
            firstExchangeValue = 0;
            secondExchangeValue = 0;
            exchangeInputArmed = false;
            ShowAllExchangeCandidates();
            ShowInteractionFeedback(
                result.UsedCorrection
                    ? "교환 완료! 현재 배치를 유지하며 안전한 교환 조합을 다시 표시했습니다."
                    : "교환 완료! 현재 배치 그대로 다른 타일도 계속 교환할 수 있습니다.");
            UpdatePracticeActionButtons();
            RefreshBoard();
        }

        private void HandleJumpPractice(int logicalIndex)
        {
            if (!jumpInputArmed)
            {
                ShowInteractionFeedback(
                    "아래 점프 버튼을 먼저 누르면 타일을 선택할 수 있습니다.");
                return;
            }

            if (!candidateIndices.Contains(logicalIndex))
            {
                ShowInteractionFeedback("초록색 점프 후보를 선택하세요.");
                return;
            }

            if (selectedJumpIndex == logicalIndex)
            {
                selectedJumpIndex = -1;
                selectedValues.Clear();
                ShowInteractionFeedback("점프 타일 선택을 취소했습니다.");
                UpdatePracticeActionButtons();
                RefreshBoard();
                return;
            }

            selectedJumpIndex = logicalIndex;
            selectedValues.Clear();
            selectedValues.Add(boardModel.Tiles[logicalIndex]);
            ShowInteractionFeedback(
                "선택한 타일을 빈칸으로 점프합니다.");
            ExecuteSelectedJump();
        }

        public void ExecuteSelectedJump()
        {
            int logicalIndex = selectedJumpIndex;
            if (activeTopic != PuzzleTutorialTopic.Jump
                || !HasPendingJump
                || !candidateIndices.Contains(logicalIndex)
                || !HardModeSpecialActions.TryApplyJump(
                    boardModel.Tiles,
                    boardModel.GridSize,
                    logicalIndex,
                    out int[] jumpedBoard,
                    false))
            {
                ShowInteractionFeedback("청록색 점프 후보를 선택하세요.");
                return;
            }

            int value = boardModel.Tiles[logicalIndex];
            boardModel.Load(boardModel.GridSize, jumpedBoard);
            selectedJumpIndex = -1;
            jumpInputArmed = false;
            selectedValues.Clear();
            PrepareJumpCandidates();
            ShowInteractionFeedback(
                $"타일 {value}을 빈칸으로 점프했습니다. 현재 배치 그대로 계속 점프할 수 있습니다.");
            UpdatePracticeActionButtons();
            RefreshBoard();
        }

        private void PrepareExchangeCandidates()
        {
            selectedValues.Clear();
            candidateIndices.Clear();
            exchangePartnersByValue.Clear();
            firstExchangeValue = 0;
            secondExchangeValue = 0;
            int count = boardModel.CellCount;
            for (int first = 1; first < count; first++)
            {
                for (int second = first + 1; second < count; second++)
                {
                    // In unlimited practice, any two numbered tiles can be paired.
                    // The atomic exchange applies a solvability-preserving correction.
                    AddExchangePartners(first, second);
                }
            }
            ShowAllExchangeCandidates();
        }

        private bool LoadRandomExchangePracticeBoard(int gridSize)
        {
            for (int attempt = 0; attempt < 256; attempt++)
            {
                int[] board = practiceGenerator.Generate(
                    gridSize,
                    StageCatalog.StageTwoShuffleMoves + 20 + attempt % 31);
                if (!IsSuitableRandomPracticeBoard(board))
                {
                    continue;
                }

                boardModel.Load(gridSize, board);
                PrepareExchangeCandidates();
                if (exchangePartnersByValue.Count < 4
                    || candidateIndices.Count < 4)
                {
                    continue;
                }

                RememberRandomPracticeBoard(board);
                return true;
            }
            return false;
        }

        private void AddExchangePartners(int first, int second)
        {
            if (!exchangePartnersByValue.TryGetValue(
                    first,
                    out HashSet<int> firstPartners))
            {
                firstPartners = new HashSet<int>();
                exchangePartnersByValue.Add(first, firstPartners);
            }
            if (!exchangePartnersByValue.TryGetValue(
                    second,
                    out HashSet<int> secondPartners))
            {
                secondPartners = new HashSet<int>();
                exchangePartnersByValue.Add(second, secondPartners);
            }
            firstPartners.Add(second);
            secondPartners.Add(first);
        }

        private void ShowAllExchangeCandidates()
        {
            candidateIndices.Clear();
            foreach (int value in exchangePartnersByValue.Keys)
            {
                AddValueIndex(value);
            }
        }

        private void ShowExchangePartners(int selectedValue)
        {
            candidateIndices.Clear();
            if (!exchangePartnersByValue.TryGetValue(
                    selectedValue,
                    out HashSet<int> partners))
            {
                return;
            }
            foreach (int value in partners)
            {
                AddValueIndex(value);
            }
        }

        private bool LoadRandomJumpPracticeBoard(int gridSize)
        {
            for (int attempt = 0; attempt < 256; attempt++)
            {
                int[] board = practiceGenerator.Generate(
                    gridSize,
                    StageCatalog.StageTwoShuffleMoves + 20 + attempt % 31);
                if (!IsSuitableRandomPracticeBoard(board))
                {
                    continue;
                }

                List<int> candidates =
                    HardModeSpecialActions.GetSolvableJumpCandidates(
                        board, gridSize, false);
                if (candidates.Count == 0)
                {
                    continue;
                }

                boardModel.Load(gridSize, board);
                PrepareJumpCandidates(candidates);
                RememberRandomPracticeBoard(board);
                return true;
            }
            return false;
        }

        private void PrepareJumpCandidates(IReadOnlyList<int> candidates = null)
        {
            selectedJumpIndex = -1;
            selectedValues.Clear();
            candidateIndices.Clear();
            IReadOnlyList<int> safeCandidates = candidates
                ?? HardModeSpecialActions.GetSolvableJumpCandidates(
                    boardModel.Tiles,
                    boardModel.GridSize,
                    false);
            for (int index = 0; index < safeCandidates.Count; index++)
            {
                candidateIndices.Add(safeCandidates[index]);
            }
        }

        public void BeginExchangeSelection()
        {
            bool exchangeTopic =
                activeTopic == PuzzleTutorialTopic.NumberExchange
                || (activeTopic == PuzzleTutorialTopic.RewardTile
                    && rewardExchangeUnlocked);
            if (!exchangeTopic || candidateIndices.Count == 0)
            {
                return;
            }

            exchangeInputArmed = true;
            jumpInputArmed = false;
            firstExchangeValue = 0;
            secondExchangeValue = 0;
            selectedValues.Clear();
            ShowAllExchangeCandidates();
            ShowInteractionFeedback(
                "교환할 첫 번째 타일과 두 번째 타일을 차례로 누르세요.");
            UpdatePracticeActionButtons();
            RefreshBoard();
        }

        public void BeginJumpSelection()
        {
            if (activeTopic != PuzzleTutorialTopic.Jump
                || candidateIndices.Count == 0)
            {
                return;
            }

            jumpInputArmed = true;
            exchangeInputArmed = false;
            selectedJumpIndex = -1;
            selectedValues.Clear();
            ShowInteractionFeedback(
                "빈칸으로 이동할 점프 후보 타일을 누르세요.");
            UpdatePracticeActionButtons();
            RefreshBoard();
        }

        private void UpdatePracticeActionButtons()
        {
            bool showExchange =
                activeTopic == PuzzleTutorialTopic.NumberExchange
                || (activeTopic == PuzzleTutorialTopic.RewardTile
                    && rewardExchangeUnlocked);
            if (exchangeActionButton != null)
            {
                exchangeActionButton.gameObject.SetActive(showExchange);
                exchangeActionButton.interactable =
                    showExchange
                    && candidateIndices.Count > 0
                    && !exchangeInputArmed;
            }

            bool showJump = activeTopic == PuzzleTutorialTopic.Jump;
            if (jumpActionButton != null)
            {
                jumpActionButton.gameObject.SetActive(showJump);
                jumpActionButton.interactable =
                    showJump
                    && candidateIndices.Count > 0
                    && !jumpInputArmed;
            }
        }

        private bool IsSuitableRandomPracticeBoard(IReadOnlyList<int> board)
        {
            if (board == null || board.Count != StageCatalog.StageTwoGridSize
                                             * StageCatalog.StageTwoGridSize)
            {
                return false;
            }

            int misplacedTiles = 0;
            for (int index = 0; index < board.Count; index++)
            {
                int value = board[index];
                if (value > 0 && value != index + 1)
                {
                    misplacedTiles++;
                }
            }
            return misplacedTiles >= 6 && !BoardsEqual(board, lastRandomPracticeBoard);
        }

        private void RememberRandomPracticeBoard(IReadOnlyList<int> board)
        {
            lastRandomPracticeBoard = new int[board.Count];
            for (int index = 0; index < board.Count; index++)
            {
                lastRandomPracticeBoard[index] = board[index];
            }
        }

        private static bool BoardsEqual(
            IReadOnlyList<int> first,
            IReadOnlyList<int> second)
        {
            if (first == null || second == null || first.Count != second.Count)
            {
                return false;
            }
            for (int index = 0; index < first.Count; index++)
            {
                if (first[index] != second[index])
                {
                    return false;
                }
            }
            return true;
        }

        private void AddValueIndex(int value)
        {
            for (int index = 0; index < boardModel.CellCount; index++)
            {
                if (boardModel.Tiles[index] == value)
                {
                    candidateIndices.Add(index);
                    return;
                }
            }
        }

        private void UpdateRotationPreview(float deltaTime)
        {
            if (runtime.Phase == HardGamePhase.Rotating)
            {
                runtime.Tick(deltaTime);
                if (runtime.Phase != HardGamePhase.Rotating)
                {
                    rotationPreviewElapsed = 0f;
                    rotationWarningShown = false;
                    rotationStarted = false;
                    RefreshBoard();
                }
                return;
            }

            rotationPreviewElapsed += deltaTime;
            if (!rotationWarningShown
                && rotationPreviewElapsed >= RotationWarningPreviewDelay)
            {
                runtime.Tick(Mathf.Max(
                    0f, runtime.RotationCountdown - config.RotationWarningDuration + 0.01f));
                rotationWarningShown = true;
            }

            if (!rotationStarted
                && rotationPreviewElapsed >= RotationStartPreviewDelay)
            {
                runtime.Tick(runtime.RotationCountdown + 0.01f);
                rotationStarted = true;
                boardView.AnimateQuarterTurn(
                    config.RotationAnimationDuration,
                    !runtime.NextRotationReturnsToOrigin);
                RefreshBoard();
            }
        }

        private void RefreshBoard()
        {
            if (boardView == null || runtime == null || boardModel.CellCount == 0)
            {
                return;
            }

            bool isExchange = activeTopic == PuzzleTutorialTopic.NumberExchange
                              || (activeTopic == PuzzleTutorialTopic.RewardTile
                                  && rewardExchangeUnlocked);
            bool isJump = activeTopic == PuzzleTutorialTopic.Jump;
            bool specialInputArmed =
                (isExchange && exchangeInputArmed)
                || (isJump && jumpInputArmed);
            TilePresentationState[] presentation = HardModePresentationBuilder.Build(
                boardModel.Tiles,
                boardModel.GridSize,
                boardModel.EmptyIndex,
                runtime,
                runtime.Phase != HardGamePhase.Rotating,
                specialInputArmed,
                selectedValues,
                null,
                specialInputArmed ? candidateIndices : null,
                isExchange || isJump,
                firstExchangeValue,
                secondExchangeValue,
                isJump);
            boardView.RefreshPresentation(
                boardModel.Tiles, presentation, runtime.VisualQuarterTurns);
        }

        private void RefreshCaption()
        {
            if (captionText == null || runtime == null)
            {
                return;
            }

            if (activeTopic != PuzzleTutorialTopic.Blind
                && interactionFeedbackRemaining > 0f
                && !string.IsNullOrWhiteSpace(interactionFeedback))
            {
                captionText.text = interactionFeedback;
                return;
            }

            switch (activeTopic)
            {
                case PuzzleTutorialTopic.BasicMovement:
                    captionText.text =
                        "빈칸 옆 숫자 타일을 눌러 직접 움직여 보세요.";
                    break;
                case PuzzleTutorialTopic.Blind:
                {
                    int[] hiddenValues = GetCurrentBlindValues();
                    captionText.text =
                        $"숫자 {config.BlindTileCount}개가 "
                        + $"{config.BlindChangeInterval:0.#}초마다 바뀝니다.\n"
                        + $"현재 숨김: {string.Join(", ", hiddenValues)}"
                        + $" · 다음 변경 {Mathf.CeilToInt(runtime.BlindCountdown)}초";
                    break;
                }
                case PuzzleTutorialTopic.Fog:
                    captionText.text =
                        "타일을 움직여 빈칸 주변의 밝은 영역을 이동해 보세요.";
                    break;
                case PuzzleTutorialTopic.ImmediateUndoLock:
                    captionText.text = runtime.ImmediateUndoBlockedTileValue > 0
                        ? $"방금 움직인 {runtime.ImmediateUndoBlockedTileValue}번을 바로 되돌려 보세요."
                        : "타일을 한 번 움직인 뒤 같은 타일을 바로 다시 눌러 보세요.";
                    break;
                case PuzzleTutorialTopic.Rotation:
                    captionText.text =
                        "화면만 0°↔90°로 바뀝니다. 회전 뒤에도 타일을 움직여 보세요.";
                    break;
                case PuzzleTutorialTopic.RewardTile:
                    captionText.text = rewardExchangeUnlocked
                        ? (!exchangeInputArmed
                            ? "아래 교환 버튼을 누른 뒤 교환할 타일 두 개를 고르세요."
                            : firstExchangeValue > 0
                            ? $"타일 {firstExchangeValue}과 교환할 청록색 타일을 고르세요."
                            : "교환할 첫 번째 청록색 타일을 고르세요.")
                        : "노란 선물상자 타일을 정답 칸으로 옮기면 숫자 교환이 열립니다.";
                    break;
                case PuzzleTutorialTopic.NumberExchange:
                    captionText.text = !exchangeInputArmed
                        ? "아래 교환 버튼을 누른 뒤 교환할 타일 두 개를 고르세요."
                        : firstExchangeValue > 0
                            ? $"타일 {firstExchangeValue}과 교환할 청록색 타일을 고르세요."
                            : "교환할 첫 번째 청록색 타일을 고르세요.";
                    break;
                case PuzzleTutorialTopic.Jump:
                    captionText.text = !jumpInputArmed
                        ? "아래 점프 버튼을 누른 뒤 빈칸으로 옮길 타일을 고르세요."
                        : candidateIndices.Count > 0
                        ? "청록색 점프 후보 하나를 누르세요."
                        : "현재 배치에는 해결 가능한 점프 후보가 없습니다.";
                    break;
            }
        }

        private void ShowInteractionFeedback(string message)
        {
            interactionFeedback = message ?? string.Empty;
            interactionFeedbackRemaining = 2.4f;
            RefreshCaption();
        }

        private void ConfigureCaptionLayout()
        {
            if (captionText == null)
            {
                return;
            }
            RectTransform rect = captionText.rectTransform;
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(0f, 480f);
            rect.sizeDelta = new Vector2(740f, 100f);
            captionText.alignment = TextAnchor.MiddleCenter;
            captionText.horizontalOverflow = HorizontalWrapMode.Wrap;
            captionText.verticalOverflow = VerticalWrapMode.Truncate;
        }

        private static int[] CreatePracticeBoard(
            int gridSize,
            PuzzleTutorialTopic topic)
        {
            int[] solved = PuzzleGenerator.CreateSolved(gridSize);
            var model = new PuzzleBoardModel();
            model.Load(gridSize, solved);
            model.TryMove(solved.Length - 2);
            if (topic == PuzzleTutorialTopic.NumberExchange
                || topic == PuzzleTutorialTopic.Jump)
            {
                model.TryMove(solved.Length - 2 - gridSize);
                model.TryMove(solved.Length - 1 - gridSize);
                model.TryMove(solved.Length - 1);
                model.TryMove(solved.Length - 2);
                model.TryMove(solved.Length - 2 - gridSize);
            }
            return model.CopyTiles();
        }

        private static HardRuleModifier GetRule(PuzzleTutorialTopic topic)
        {
            switch (topic)
            {
                case PuzzleTutorialTopic.Blind: return HardRuleModifier.Blind;
                case PuzzleTutorialTopic.Fog: return HardRuleModifier.Fog;
                case PuzzleTutorialTopic.ImmediateUndoLock:
                    return HardRuleModifier.ImmediateUndoLock;
                case PuzzleTutorialTopic.Rotation: return HardRuleModifier.Rotation;
                default: return HardRuleModifier.None;
            }
        }

        private static bool TryGetTopic(
            HardRuleModifier rule,
            out PuzzleTutorialTopic topic)
        {
            switch (rule)
            {
                case HardRuleModifier.Blind:
                    topic = PuzzleTutorialTopic.Blind;
                    return true;
                case HardRuleModifier.Fog:
                    topic = PuzzleTutorialTopic.Fog;
                    return true;
                case HardRuleModifier.ImmediateUndoLock:
                    topic = PuzzleTutorialTopic.ImmediateUndoLock;
                    return true;
                case HardRuleModifier.Rotation:
                    topic = PuzzleTutorialTopic.Rotation;
                    return true;
                default:
                    topic = default;
                    return false;
            }
        }
    }
}
