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

        return playable;
    }

    public virtual void Test()
    {
        
    }
}
