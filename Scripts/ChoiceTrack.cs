// ChoiceTrack.cs
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

// 选项轨道：用于在Timeline中显示选项分支
// 遍历剪辑并传递起始时间给 PlayableAsset，以支持循环回拨
[TrackColor(0.9f, 0.6f, 0.1f)] // 橙色（选项主题色）
[TrackClipType(typeof(ChoicePlayableAsset))]
public class ChoiceTrack : TrackAsset
{
    public override Playable CreateTrackMixer(PlayableGraph graph, GameObject go, int inputCount)
    {
        // 遍历轨道上的所有剪辑，将每个剪辑的起始时间传给对应的 PlayableAsset
        foreach (var clip in GetClips())
        {
            var choiceAsset = clip.asset as ChoicePlayableAsset;
            if (choiceAsset != null)
            {
                choiceAsset.clipStartTime = clip.start;
                choiceAsset.clipDuration = clip.duration;
            }
        }
        return base.CreateTrackMixer(graph, go, inputCount);
    }
}
