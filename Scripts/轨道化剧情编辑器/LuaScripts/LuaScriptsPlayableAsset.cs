// LuaScriptsPlayableAsset.cs
using System;
using UnityEngine;
using UnityEngine.Playables;

// Lua脚本剪辑资源：存储Lua脚本的配置数据
[Serializable]
public class LuaScriptsPlayableAsset : PlayableAsset
{
    public bool runOnlyGamePlay = false;
    public TextAsset luaScript;
    
    // 创建运行时行为实例
    public override Playable CreatePlayable(PlayableGraph graph, GameObject owner)
    {
        var playable = ScriptPlayable<LuaScriptsBehaviour>.Create(graph);
        var behaviour = playable.GetBehaviour();

        // 在此处将数据传递给 Behaviour
        // behaviour.xxx = xxx;
        behaviour.luaScript = luaScript;
        behaviour.runOnlyGamePlay = runOnlyGamePlay;

        return playable;
    }
}
