// ChoicePlayableAsset.cs
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Playables;

// 选项剪辑资源：存储选项的配置数据
[Serializable]
public class ChoicePlayableAsset : PlayableAsset
{
    [Tooltip("分支跳转(涉及Timeline重建，如需大量分支跳转请选择时间轴跳转方式)")] public bool branchJump = true;
    
    [Tooltip("选项列表")] public List<ChoiceOption> choices = new List<ChoiceOption>();

    [Tooltip("选项按钮预制体（需包含Button和文本组件）")]
    public GameObject choiceButtonPrefab;

    [Tooltip("选项按钮的父容器")]
    public ExposedReference<Transform> choiceContainer;

    // 由 ChoiceTrack 在创建 Mixer 时注入
    [HideInInspector] public double clipStartTime;
    [HideInInspector] public double clipDuration;
    [HideInInspector] public string currentGroupName;

    // 创建运行时行为实例
    public override Playable CreatePlayable(PlayableGraph graph, GameObject owner)
    {
        var playable = ScriptPlayable<ChoiceBehaviour>.Create(graph);
        var behaviour = playable.GetBehaviour();

        // 传递数据到 Behaviour
        behaviour.branchJump = branchJump;
        behaviour.choices = choices;
        behaviour.choiceButtonPrefab = choiceButtonPrefab;
        behaviour.container = choiceContainer.Resolve(graph.GetResolver());
        behaviour.clipStartTime = clipStartTime;
        behaviour.clipDuration = clipDuration;
        behaviour.currentGroupName = currentGroupName;

        return playable;
    }
}
