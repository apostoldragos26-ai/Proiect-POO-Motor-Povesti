using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Story.Model
{
    public class StoryDefinition
    {
        [JsonPropertyName("title")]
        public string Title { get; set; } = string.Empty;

        [JsonPropertyName("startBlock")]
        public string StartBlock { get; set; } = string.Empty;

        [JsonPropertyName("properties")]
        public List<StatePropertyDefinition> Properties { get; set; } = new List<StatePropertyDefinition>();

        [JsonPropertyName("blocks")]
        public List<StoryBlock> Blocks { get; set; } = new List<StoryBlock>();
    }

    public class StatePropertyDefinition
    {
        [JsonPropertyName("key")]
        public string Key { get; set; } = string.Empty;

        [JsonPropertyName("hudLabel")]
        public string HudLabel { get; set; } = string.Empty;

        [JsonPropertyName("min")]
        public int Min { get; set; }

        [JsonPropertyName("max")]
        public int Max { get; set; }

        [JsonPropertyName("initial")]
        public int Initial { get; set; }

        [JsonPropertyName("visibleInHud")]
        public bool VisibleInHud { get; set; }

        [JsonPropertyName("hudOrder")]
        public int HudOrder { get; set; }

        [JsonPropertyName("onMinBlock")]
        public string? OnMinBlock { get; set; }

        [JsonPropertyName("onMaxBlock")]
        public string? OnMaxBlock { get; set; }
    }

    public class StoryBlock
    {
        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;

        [JsonPropertyName("text")]
        public string Text { get; set; } = string.Empty;

        [JsonPropertyName("isFinal")]
        public bool IsFinal { get; set; }

        [JsonPropertyName("backgroundImage")]
        public string? BackgroundImage { get; set; }

        [JsonPropertyName("decisions")]
        public List<DecisionDefinition> Decisions { get; set; } = new List<DecisionDefinition>();
    }

    public class DecisionDefinition
    {
        [JsonPropertyName("text")]
        public string Text { get; set; } = string.Empty;

        [JsonPropertyName("targetBlock")]
        public string TargetBlock { get; set; } = string.Empty;

        [JsonPropertyName("icon")]
        public string? Icon { get; set; }

        [JsonPropertyName("condition")]
        public ConditionNode? Condition { get; set; }

        [JsonPropertyName("effects")]
        public List<EffectDefinition>? Effects { get; set; }
    }

    public class EffectDefinition
    {
        [JsonPropertyName("type")]
        public string Type { get; set; } = "ADD";

        [JsonPropertyName("property")]
        public string Property { get; set; } = string.Empty;

        [JsonPropertyName("value")]
        public int Value { get; set; }
    }

    
    [JsonDerivedType(typeof(ComparisonNode), typeDiscriminator: "COMPARISON")]
    [JsonDerivedType(typeof(AndNode), typeDiscriminator: "AND")]
    [JsonDerivedType(typeof(OrNode), typeDiscriminator: "OR")]
    public abstract class ConditionNode
    {
    }

    public class ComparisonNode : ConditionNode
    {
        [JsonPropertyName("property")]
        public string Property { get; set; } = string.Empty;

        [JsonPropertyName("operator")]
        public string Operator { get; set; } = string.Empty;

        [JsonPropertyName("value")]
        public int Value { get; set; }
    }

    public class AndNode : ConditionNode
    {
        [JsonPropertyName("conditions")]
        public List<ConditionNode> Conditions { get; set; } = new List<ConditionNode>();
    }

    public class OrNode : ConditionNode
    {
        [JsonPropertyName("conditions")]
        public List<ConditionNode> Conditions { get; set; } = new List<ConditionNode>();
    }
}