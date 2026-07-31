using System;

namespace TilePuzzle
{
    /// <summary>Visual/input state for one logical tile; it never changes puzzle data.</summary>
    public readonly struct TilePresentationState : IEquatable<TilePresentationState>
    {
        public TilePresentationState(
            bool showNumber,
            bool dimmed,
            bool inputEnabled,
            bool rewardHighlighted = false,
            bool selected = false,
            bool validCandidate = false,
            bool immediateUndoBlocked = false,
            bool exchangeCorrectionPreview = false,
            int selectionOrder = 0,
            bool jumpCandidate = false,
            bool jumpSelected = false)
        {
            ShowNumber = showNumber;
            Dimmed = dimmed;
            InputEnabled = inputEnabled;
            RewardHighlighted = rewardHighlighted;
            Selected = selected;
            ValidCandidate = validCandidate;
            ImmediateUndoBlocked = immediateUndoBlocked;
            ExchangeCorrectionPreview = exchangeCorrectionPreview;
            SelectionOrder = selectionOrder;
            JumpCandidate = jumpCandidate;
            JumpSelected = jumpSelected;
        }

        public bool ShowNumber { get; }
        public bool Dimmed { get; }
        public bool InputEnabled { get; }
        public bool RewardHighlighted { get; }
        public bool Selected { get; }
        public bool ValidCandidate { get; }
        public bool ImmediateUndoBlocked { get; }
        public bool ExchangeCorrectionPreview { get; }
        public int SelectionOrder { get; }
        public bool JumpCandidate { get; }
        public bool JumpSelected { get; }

        public static TilePresentationState Normal(bool inputEnabled)
        {
            return new TilePresentationState(true, false, inputEnabled);
        }

        public bool Equals(TilePresentationState other)
        {
            return ShowNumber == other.ShowNumber
                   && Dimmed == other.Dimmed
                   && InputEnabled == other.InputEnabled
                   && RewardHighlighted == other.RewardHighlighted
                   && Selected == other.Selected
                   && ValidCandidate == other.ValidCandidate
                   && ImmediateUndoBlocked == other.ImmediateUndoBlocked
                   && ExchangeCorrectionPreview == other.ExchangeCorrectionPreview
                   && SelectionOrder == other.SelectionOrder
                   && JumpCandidate == other.JumpCandidate
                   && JumpSelected == other.JumpSelected;
        }

        public override bool Equals(object obj)
        {
            return obj is TilePresentationState other && Equals(other);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                int hash = ShowNumber ? 1 : 0;
                hash = (hash * 397) ^ (Dimmed ? 1 : 0);
                hash = (hash * 397) ^ (InputEnabled ? 1 : 0);
                hash = (hash * 397) ^ (RewardHighlighted ? 1 : 0);
                hash = (hash * 397) ^ (Selected ? 1 : 0);
                hash = (hash * 397) ^ (ValidCandidate ? 1 : 0);
                hash = (hash * 397) ^ (ImmediateUndoBlocked ? 1 : 0);
                hash = (hash * 397) ^ (ExchangeCorrectionPreview ? 1 : 0);
                hash = (hash * 397) ^ SelectionOrder;
                hash = (hash * 397) ^ (JumpCandidate ? 1 : 0);
                hash = (hash * 397) ^ (JumpSelected ? 1 : 0);
                return hash;
            }
        }

        public static bool operator ==(
            TilePresentationState left,
            TilePresentationState right) => left.Equals(right);

        public static bool operator !=(
            TilePresentationState left,
            TilePresentationState right) => !left.Equals(right);
    }
}
