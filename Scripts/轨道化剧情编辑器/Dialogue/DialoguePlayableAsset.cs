// DialoguePlayableAsset.cs
using System;
using UnityEngine;
using UnityEngine.Playables;

// 对话剪辑资源：存储对话的配置数据
[Serializable]
public class DialoguePlayableAsset : PlayableAsset
{
    [Tooltip("说话人名称")]
    public string speakerName = "";

    [Tooltip("对话内容")]
    [TextArea(3, 8)]
    public string dialogueText = "";

    [Tooltip("逐字显示速度（秒/字）")]
    [Range(0.01f, 0.5f)]
    public float textSpeed = 0.05f;

    [Tooltip("显示人名的文本组件（支持Text和TMP_Text）")]
    public ExposedReference<Component> speakerTextComponent;

    [Tooltip("显示对话内容的文本组件（支持Text和TMP_Text）")]
    public ExposedReference<Component> dialogueTextComponent;
    
    [Tooltip("是否开启片段结束跳转（开启后片段播放到末尾时循环等待）")]
    public bool enableEndJump = false;
    
    [Tooltip("片段结束跳转时长（从片段末尾往前的秒数）")]
    public float endJumpDuration = 1.0f;
    
    // 由 DialogueTrack 在创建 Mixer 时注入
    [HideInInspector] public double clipStartTime;
    [HideInInspector] public double clipDuration;
    
    // 创建运行时行为实例
    public override Playable CreatePlayable(PlayableGraph graph, GameObject owner)
    {
        var playable = ScriptPlayable<DialogueBehaviour>.Create(graph);
        var behaviour = playable.GetBehaviour();

        // 传递文本数据到 Behaviour
        behaviour.speakerName = speakerName;
        behaviour.dialogueText = dialogueText;
        behaviour.textSpeed = textSpeed;

        // 解析 ExposedReference，将组件引用传递给 Behaviour
        behaviour.speakerComponent = speakerTextComponent.Resolve(graph.GetResolver());
        behaviour.dialogueComponent = dialogueTextComponent.Resolve(graph.GetResolver());
        
        // 传递结束跳转配置
        behaviour.enableEndJump = enableEndJump;
        behaviour.endJumpDuration = endJumpDuration;
        behaviour.clipStartTime = clipStartTime;
        behaviour.clipDuration = clipDuration;
        
        return playable;
    }

    public virtual void Test()
    {
        
    }
}
