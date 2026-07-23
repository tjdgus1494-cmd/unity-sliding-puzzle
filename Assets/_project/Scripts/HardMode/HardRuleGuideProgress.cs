using System;
using UnityEngine;

namespace TilePuzzle
{
    /// <summary>Versioned PlayerPrefs wrapper for rule-by-rule onboarding progress.</summary>
    public sealed class HardRuleGuideProgress
    {
        public const string DefaultKeyPrefix = "tilepuzzle.hard-guide";
        private readonly string keyPrefix;

        public HardRuleGuideProgress(string customKeyPrefix = null)
        {
            keyPrefix = string.IsNullOrWhiteSpace(customKeyPrefix)
                ? DefaultKeyPrefix
                : customKeyPrefix.TrimEnd('.');
        }

        public bool IsAcknowledged(HardRuleModifier rule)
        {
            return IsAcknowledged(rule, HardRuleGuideCatalog.GetContentVersion(rule));
        }

        public bool IsAcknowledged(HardRuleModifier rule, int contentVersion)
        {
            return PlayerPrefs.GetInt(BuildKey(rule, contentVersion), 0) == 1;
        }

        public HardRuleModifier GetUnacknowledgedRules(HardRuleModifier activeRules)
        {
            HardRuleModifier unseen = HardRuleModifier.None;
            foreach (HardRuleModifier rule in new[]
                     {
                         HardRuleModifier.Blind,
                         HardRuleModifier.Fog,
                         HardRuleModifier.ImmediateUndoLock,
                         HardRuleModifier.Rotation
                     })
            {
                if ((activeRules & rule) != 0 && !IsAcknowledged(rule))
                {
                    unseen |= rule;
                }
            }
            return unseen;
        }

        public void Acknowledge(HardRuleModifier rule)
        {
            Acknowledge(rule, HardRuleGuideCatalog.GetContentVersion(rule));
        }

        public void Acknowledge(HardRuleModifier rule, int contentVersion)
        {
            PlayerPrefs.SetInt(BuildKey(rule, contentVersion), 1);
            PlayerPrefs.Save();
        }

        public void AcknowledgeAll(HardRuleModifier rules)
        {
            foreach (HardRuleModifier rule in new[]
                     {
                         HardRuleModifier.Blind,
                         HardRuleModifier.Fog,
                         HardRuleModifier.ImmediateUndoLock,
                         HardRuleModifier.Rotation
                     })
            {
                if ((rules & rule) != 0)
                {
                    PlayerPrefs.SetInt(BuildKey(
                        rule, HardRuleGuideCatalog.GetContentVersion(rule)), 1);
                }
            }
            PlayerPrefs.Save();
        }

        public void ResetAllCurrentVersions()
        {
            foreach (HardRuleModifier rule in new[]
                     {
                         HardRuleModifier.Blind,
                         HardRuleModifier.Fog,
                         HardRuleModifier.ImmediateUndoLock,
                         HardRuleModifier.Rotation
                     })
            {
                PlayerPrefs.DeleteKey(BuildKey(
                    rule, HardRuleGuideCatalog.GetContentVersion(rule)));
            }
            PlayerPrefs.Save();
        }

        public void DeleteVersionForTesting(HardRuleModifier rule, int contentVersion)
        {
            PlayerPrefs.DeleteKey(BuildKey(rule, contentVersion));
            PlayerPrefs.Save();
        }

        private string BuildKey(HardRuleModifier rule, int contentVersion)
        {
            if (contentVersion < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(contentVersion));
            }

            string slug;
            switch (rule)
            {
                case HardRuleModifier.Blind: slug = "blind"; break;
                case HardRuleModifier.Fog: slug = "fog"; break;
                case HardRuleModifier.ImmediateUndoLock: slug = "undo-lock"; break;
                case HardRuleModifier.Rotation: slug = "rotation"; break;
                default: throw new ArgumentOutOfRangeException(nameof(rule));
            }
            return $"{keyPrefix}.{slug}.v{contentVersion}";
        }
    }
}
