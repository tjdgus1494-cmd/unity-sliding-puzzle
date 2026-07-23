using System;
using System.Collections.Generic;

namespace TilePuzzle
{
    public enum HardRuleToastPriority
    {
        General = 0,
        BlindOrFog = 10,
        UndoBlocked = 20,
        RotationWarning = 30,
        Result = 40
    }

    public sealed class HardRuleGuideToastQueue
    {
        private readonly List<ToastItem> pending = new List<ToastItem>();
        private ToastItem current;

        public string CurrentMessage => current?.Message ?? string.Empty;
        public bool IsVisible => current != null;

        public void Enqueue(
            string message,
            HardRuleToastPriority priority,
            float duration = 2.5f)
        {
            if (string.IsNullOrWhiteSpace(message))
            {
                return;
            }

            var item = new ToastItem(message.Trim(), priority, Math.Max(0.1f, duration));
            if (current == null)
            {
                current = item;
                return;
            }

            if (priority > current.Priority)
            {
                InsertPending(current);
                current = item;
                return;
            }
            InsertPending(item);
        }

        public void Tick(float deltaTime)
        {
            if (current == null)
            {
                return;
            }

            current.Remaining -= Math.Max(0f, deltaTime);
            if (current.Remaining > 0f)
            {
                return;
            }

            current = pending.Count > 0 ? pending[0] : null;
            if (pending.Count > 0)
            {
                pending.RemoveAt(0);
            }
        }

        public void Clear()
        {
            current = null;
            pending.Clear();
        }

        private void InsertPending(ToastItem item)
        {
            int index = 0;
            while (index < pending.Count && pending[index].Priority >= item.Priority)
            {
                index++;
            }
            pending.Insert(index, item);
        }

        private sealed class ToastItem
        {
            public ToastItem(string message, HardRuleToastPriority priority, float remaining)
            {
                Message = message;
                Priority = priority;
                Remaining = remaining;
            }

            public string Message { get; }
            public HardRuleToastPriority Priority { get; }
            public float Remaining { get; set; }
        }
    }

    public sealed class HardRuleSituationGuideTracker
    {
        private readonly HashSet<HardRuleModifier> shown =
            new HashSet<HardRuleModifier>();

        public bool TryMarkFirst(HardRuleModifier rule)
        {
            return rule != HardRuleModifier.None && shown.Add(rule);
        }

        public bool HasShown(HardRuleModifier rule) => shown.Contains(rule);
        public void Reset() => shown.Clear();
    }
}
