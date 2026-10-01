using System.Collections.Generic;

namespace BlastGame.Gameplay
{
    /// <summary>All combo rules in the game. Finds the one that applies to a group of adjacent special items.</summary>
    public class ComboRules
    {
        private readonly List<ComboRule> _rules;

        public ComboRules(IReadOnlyList<ComboRule> rules)
        {
            _rules = new List<ComboRule>(rules);
        }

        /// <summary>The combo for this group, or null if no rule applies.</summary>
        public ComboRule FindRule(IReadOnlyList<SpecialItem> group)
        {
            for (int i = 0; i < _rules.Count; i++)
            {
                if (_rules[i].Matches(group))
                    return _rules[i];
            }

            return null;
        }
    }
}