using System;
using System.Collections.Generic;
using System.Linq;
using Story.Model;

namespace Story.Engine
{
    public class GameState
    {
        private readonly Dictionary<string, int> _properties = new Dictionary<string, int>();

        public IReadOnlyDictionary<string, int> Properties => _properties;

        public void Initialize(StoryDefinition story)
        {
            _properties.Clear();
            foreach (var prop in story.Properties)
            {
                _properties[prop.Key] = prop.Initial;
            }
        }

        public int GetValue(string key)
        {
            return _properties.TryGetValue(key, out int value) ? value : 0;
        }

        public void SetValue(string key, int value)
        {
            _properties[key] = value;
        }
    }

    public class StoryEvaluator
    {
        public bool EvaluateCondition(ConditionNode? node, GameState state)
        {
            if (node == null) return true;

            return node switch
            {
                ComparisonNode comp => EvaluateComparison(comp, state),
                AndNode andNode => andNode.Conditions.All(c => EvaluateCondition(c, state)),
                OrNode orNode => orNode.Conditions.Any(c => EvaluateCondition(c, state)),
                _ => throw new InvalidOperationException("Tip de nod AST necunoscut.")
            };
        }

        private bool EvaluateComparison(ComparisonNode comp, GameState state)
        {
            int actualValue = state.GetValue(comp.Property);
            return comp.Operator switch
            {
                "<" => actualValue < comp.Value,
                "<=" => actualValue <= comp.Value,
                ">" => actualValue > comp.Value,
                ">=" => actualValue >= comp.Value,
                "==" => actualValue == comp.Value,
                "!=" => actualValue != comp.Value,
                _ => false
            };
        }

        public string? ProcessEffects(List<EffectDefinition>? effects, GameState state, StoryDefinition story)
        {
            if (effects == null || effects.Count == 0) return null;

            string? forcedRedirectBlockId = null;

            foreach (var effect in effects)
            {
                var propertyDef = story.Properties.FirstOrDefault(p => p.Key == effect.Property);
                if (propertyDef == null) continue;

                int currentValue = state.GetValue(effect.Property);
                int newValue = currentValue;

                if (effect.Type.Equals("ADD", StringComparison.OrdinalIgnoreCase))
                {
                    newValue += effect.Value;
                }
                else if (effect.Type.Equals("SET", StringComparison.OrdinalIgnoreCase))
                {
                    newValue = effect.Value;
                }

                
                newValue = Math.Max(propertyDef.Min, Math.Min(propertyDef.Max, newValue));
                state.SetValue(effect.Property, newValue);

                if (newValue == propertyDef.Min && !string.IsNullOrEmpty(propertyDef.OnMinBlock))
                {
                    forcedRedirectBlockId = propertyDef.OnMinBlock;
                }
                else if (newValue == propertyDef.Max && !string.IsNullOrEmpty(propertyDef.OnMaxBlock))
                {
                    forcedRedirectBlockId = propertyDef.OnMaxBlock;
                }
            }

            return forcedRedirectBlockId;
        }
    }
}