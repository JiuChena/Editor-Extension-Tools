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
    // 注入剪辑时间信息到每个 DialoguePlayableAsset
    public override Playable CreateTrackMixer(PlayableGraph graph, GameObject go, int inputCount)
    {
        // 遍历轨道上的所有剪辑，将每个剪辑的起始时间和时长传给对应的 PlayableAsset
        foreach (var clip in GetClips())
        {
            var dialogueAsset = clip.asset as DialoguePlayableAsset;
            if (dialogueAsset != null)
            {
                dialogueAsset.clipStartTime = clip.start;
                dialogueAsset.clipDuration = clip.duration;
            }
        }
        return base.CreateTrackMixer(graph, go, inputCount);
    }
}
