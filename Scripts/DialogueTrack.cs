// DialogueTrack.cs
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

// 对话轨道：用于在Timeline中播放对话内容
// 人名和对话文本组件通过剪辑的 Inspector（ExposedReference）单独指定
[TrackColor(0.2f, 0.8f, 0.6f)] // 蓝绿色（对话主题色）
[TrackClipType(typeof(DialoguePlayableAsset))]
public class DialogueTrack : TrackAsset
{
    // 可选：自定义混合逻辑（默认已足够）
    public override Playable CreateTrackMixer(PlayableGraph graph, GameObject go, int inputCount)
    {
        return base.CreateTrackMixer(graph, go, inputCount);
    }
}
