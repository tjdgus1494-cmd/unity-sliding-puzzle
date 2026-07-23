using System;
using System.Collections.Generic;
using System.Globalization;

namespace TilePuzzle
{
    public readonly struct HardRuleGuideEntry
    {
        public HardRuleGuideEntry(
            HardRuleModifier rule,
            int displayOrder,
            string title,
            string summary,
            string details,
            string example,
            string triggerMessage,
            int contentVersion)
        {
            Rule = rule;
            DisplayOrder = displayOrder;
            Title = title ?? string.Empty;
            Summary = summary ?? string.Empty;
            Details = details ?? string.Empty;
            Example = example ?? string.Empty;
            TriggerMessage = triggerMessage ?? string.Empty;
            ContentVersion = Math.Max(1, contentVersion);
        }

        public HardRuleModifier Rule { get; }
        public int DisplayOrder { get; }
        public string Title { get; }
        public string Summary { get; }
        public string Details { get; }
        public string Example { get; }
        public string TriggerMessage { get; }
        public int ContentVersion { get; }
    }

    /// <summary>Single source of player-facing descriptions for existing hard rules.</summary>
    public static class HardRuleGuideCatalog
    {
        private const int BlindContentVersion = 2;
        private const int FogContentVersion = 2;
        private const int UndoLockContentVersion = 2;
        private const int RotationContentVersion = 4;
        private static readonly HardRuleModifier[] OrderedRules =
        {
            HardRuleModifier.Blind,
            HardRuleModifier.Fog,
            HardRuleModifier.ImmediateUndoLock,
            HardRuleModifier.Rotation
        };

        public static IReadOnlyList<HardRuleGuideEntry> GetEntries(
            HardRuleModifier activeRules,
            RuntimeHardModeConfig config)
        {
            HardRuleModifier filtered = activeRules & HardRuleModifier.All;
            var entries = new List<HardRuleGuideEntry>(OrderedRules.Length);
            for (int index = 0; index < OrderedRules.Length; index++)
            {
                HardRuleModifier rule = OrderedRules[index];
                if ((filtered & rule) != 0)
                {
                    entries.Add(CreateEntry(rule, config));
                }
            }
            return entries;
        }

        public static HardRuleGuideEntry GetEntry(
            HardRuleModifier rule,
            RuntimeHardModeConfig config)
        {
            EnsureSingleKnownRule(rule);
            return CreateEntry(rule, config);
        }

        public static int GetContentVersion(HardRuleModifier rule)
        {
            EnsureSingleKnownRule(rule);
            switch (rule)
            {
                case HardRuleModifier.Blind: return BlindContentVersion;
                case HardRuleModifier.Fog: return FogContentVersion;
                case HardRuleModifier.ImmediateUndoLock: return UndoLockContentVersion;
                case HardRuleModifier.Rotation: return RotationContentVersion;
                default: throw new ArgumentOutOfRangeException(nameof(rule));
            }
        }

        public static string GetRuleNameSummary(HardRuleModifier activeRules)
        {
            IReadOnlyList<HardRuleGuideEntry> entries = GetEntries(
                activeRules, new HardModeConfig().CreateRuntimeSnapshot());
            if (entries.Count == 0)
            {
                return "기본 규칙";
            }

            var names = new string[entries.Count];
            for (int index = 0; index < entries.Count; index++)
            {
                names[index] = entries[index].Title;
            }
            return string.Join(" · ", names);
        }

        public static string BuildPanelBody(
            HardRuleModifier activeRules,
            RuntimeHardModeConfig config)
        {
            IReadOnlyList<HardRuleGuideEntry> entries = GetEntries(activeRules, config);
            if (entries.Count == 0)
            {
                return "기본 슬라이딩 퍼즐 규칙이 적용됩니다.";
            }

            var sections = new string[entries.Count];
            for (int index = 0; index < entries.Count; index++)
            {
                HardRuleGuideEntry entry = entries[index];
                sections[index] = $"■ {entry.Title}\n{entry.Details}\n\n"
                                  + $"[퍼즐 예시]\n{entry.Example}";
            }
            return string.Join("\n\n", sections);
        }

        private static HardRuleGuideEntry CreateEntry(
            HardRuleModifier rule,
            RuntimeHardModeConfig config)
        {
            switch (rule)
            {
                case HardRuleModifier.Blind:
                    return new HardRuleGuideEntry(
                        rule,
                        0,
                        "블라인드",
                        "일부 타일의 숫자가 주기적으로 가려집니다.",
                        $"숫자 타일 {config.BlindTileCount}개의 숫자가 가려집니다.\n"
                        + $"{FormatSeconds(config.BlindChangeInterval)}초마다 가려지는 타일이 변경됩니다.\n"
                        + "가려진 타일은 사라지거나 이동 불가능한 것이 아닙니다. "
                        + $"움직이면 숫자가 {FormatSeconds(config.MovedBlindTileRevealDuration)}초 동안 잠시 표시됩니다.",
                        "[ 1 ][ ? ][ 3 ]\n"
                        + "[ 4 ][ 5 ][ ? ]\n"
                        + "[ 7 ][ 8 ][   ]\n"
                        + "? 타일을 움직이면 숫자가 잠시 보입니다.",
                        "가려지는 타일이 변경되었습니다. 움직인 타일의 숫자는 잠시 보입니다.",
                        BlindContentVersion);
                case HardRuleModifier.Fog:
                    int visibleWidth = config.VisibleRadius * 2 + 1;
                    return new HardRuleGuideEntry(
                        rule,
                        1,
                        "주변 시야",
                        "빈칸 주변의 영역만 밝게 보입니다.",
                        $"현재 빈칸을 중심으로 최대 {visibleWidth}×{visibleWidth} 영역만 밝게 보입니다.\n"
                        + "빈칸을 움직이면 볼 수 있는 영역도 함께 이동합니다.\n"
                        + "어두운 영역의 타일도 그대로 존재하며, 빈칸을 이동해 다시 확인할 수 있습니다.",
                        "밝게 보이는 3×3 영역\n"
                        + "[ 6 ][ 7 ][ 8 ]\n"
                        + "[11 ][   ][12 ]\n"
                        + "[16 ][17 ][18 ]\n"
                        + "이 영역 밖의 타일은 어둡게 보입니다.",
                        "밝은 시야 영역은 빈칸을 따라 이동합니다.",
                        FogContentVersion);
                case HardRuleModifier.ImmediateUndoLock:
                    return new HardRuleGuideEntry(
                        rule,
                        2,
                        "즉시 되돌리기 제한",
                        "방금 움직인 같은 타일을 즉시 원래 위치로 돌릴 수 없습니다.",
                        "타일을 움직인 직후 같은 타일로 방금 이동을 바로 취소할 수 없습니다.\n"
                        + "다른 타일을 한 번 정상적으로 움직이면 다시 이동할 수 있습니다.\n"
                        + "이 규칙은 일반적인 Undo 기능 전체를 금지한다는 의미가 아닙니다.",
                        "[ 7 ][   ]  →  [   ][ 7 ]\n"
                        + "바로 7을 다시 누르면  X\n"
                        + "다른 타일을 한 번 움직인 뒤에는  O",
                        "직전 이동은 바로 되돌릴 수 없습니다. 다른 타일을 먼저 이동하세요.",
                        UndoLockContentVersion);
                case HardRuleModifier.Rotation:
                    return new HardRuleGuideEntry(
                        rule,
                        3,
                        "보드 회전",
                        "보드 화면이 원래 방향과 90도 방향을 번갈아 전환합니다.",
                        $"첫 {FormatSeconds(config.RotationInterval)}초 후 화면이 시계 방향으로 90도 회전합니다.\n"
                        + $"다음 {FormatSeconds(config.RotationInterval)}초 후에는 반시계 방향으로 90도 돌아 원상 복귀합니다.\n"
                        + "180도와 270도로 누적 회전하지 않습니다.\n"
                        + "타일의 실제 상태, 빈칸 위치, 정답 순서는 바뀌지 않고 화면 방향만 변경됩니다.\n"
                        + "클리어 기준도 회전된 화면 방향이 아니라, 회전 전과 같은 "
                        + "1 → 2 → … → 빈칸의 논리적 정답 순서입니다.\n"
                        + $"회전 {FormatSeconds(config.RotationWarningDuration)}초 전에 경고가 표시됩니다.",
                        "[1][2][3]      [7][4][1]\n"
                        + "[4][5][6]  →  [8][5][2]\n"
                        + "[7][8][ ]      [ ][6][3]\n"
                        + "다음 회전에는  ←  원래 방향으로 복귀\n"
                        + "화면만 0도 ↔ 90도로 바뀌며 클리어 기준은 그대로입니다.",
                        "보드 화면이 곧 0도·90도 상태 사이로 전환됩니다. 퍼즐 상태와 클리어 기준은 그대로입니다.",
                        RotationContentVersion);
                default:
                    throw new ArgumentOutOfRangeException(nameof(rule), rule, null);
            }
        }

        private static string FormatSeconds(float seconds)
        {
            float rounded = (float)Math.Round(seconds, 1);
            return rounded.ToString(rounded % 1f == 0f ? "0" : "0.0",
                CultureInfo.InvariantCulture);
        }

        private static void EnsureSingleKnownRule(HardRuleModifier rule)
        {
            if (Array.IndexOf(OrderedRules, rule) < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(rule), rule,
                    "A guide entry must identify one known hard rule.");
            }
        }
    }

    public static class HardRuleGuidePolicy
    {
        public static bool ShouldShowInitial(
            GameMode gameMode,
            bool balanceTestUiAllowed,
            HardRuleModifier unseenRules)
        {
            return gameMode == GameMode.Hard
                   && !balanceTestUiAllowed
                   && (unseenRules & HardRuleModifier.All) != HardRuleModifier.None;
        }

        public static bool CanOpenManual(
            GameMode gameMode,
            HardGamePhase phase,
            bool specialSelectionActive,
            bool gameCompleted,
            bool gameFailed)
        {
            return gameMode == GameMode.Hard
                   && !specialSelectionActive
                   && !gameCompleted
                   && !gameFailed
                   && (phase == HardGamePhase.Playing
                       || phase == HardGamePhase.RotationWarning);
        }
    }
}
