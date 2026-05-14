// LuaScriptsTrack.cs
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

// Lua脚本轨道：用于在Timeline中执行Lua脚本
[TrackColor(0.4f, 0.5f, 0.9f)] // 蓝紫色（脚本主题色）
[TrackClipType(typeof(LuaScriptsPlayableAsset))]
public class LuaScriptsTrack : TrackAsset
{
    public override Playable CreateTrackMixer(PlayableGraph graph, GameObject go, int inputCount)
    {
        return base.CreateTrackMixer(graph, go, inputCount);
    }
}
