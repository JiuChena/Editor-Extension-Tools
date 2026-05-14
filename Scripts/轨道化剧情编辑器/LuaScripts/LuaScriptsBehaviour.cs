// LuaScriptsBehaviour.cs
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Playables;
using XLua;

// Lua脚本行为：运行时处理Lua脚本的执行逻辑
public class LuaScriptsBehaviour : PlayableBehaviour
{
    public bool runOnlyGamePlay;
    public TextAsset luaScript;

    private LuaTable luaScriptTable;
    private UnityAction OnStart, OnUpdate, OnEnd, OnDestroy;
    
    private PlayableDirector director;
    private BranchingStoryEditingManager manager;
    
    // 片段开始播放时执行（进入剪辑范围时调用一次）
    public override void OnBehaviourPlay(Playable playable, FrameData info)
    {
        if(runOnlyGamePlay && !Application.isPlaying) return;
        
        // 获取并缓存 director
        if (director == null) director = playable.GetGraph().GetResolver() as PlayableDirector;
    
        // 获取或创建 manager 组件
        if (manager == null)
        {
            manager = director.GetComponent<BranchingStoryEditingManager>();
            if (manager == null) manager = director.gameObject.AddComponent<BranchingStoryEditingManager>();
        }
        
        if(luaScript == null || manager.isRebuilding) return;
        
        luaScriptTable = LuaEnvManager.Instance.NewTable();
        
        LuaTable metaTable = LuaEnvManager.Instance.NewTable();
        metaTable.Set("__index", LuaEnvManager.Instance.Global);
        luaScriptTable.SetMetaTable(metaTable);
        metaTable.Dispose();
        
        luaScriptTable.Set("self", this);
        
        LuaEnvManager.Instance.DoString(luaScript.text, luaScript.name, luaScriptTable);
        
        OnStart = luaScriptTable.Get<UnityAction>("OnStart");
        OnUpdate = luaScriptTable.Get<UnityAction>("OnUpdate");
        OnEnd = luaScriptTable.Get<UnityAction>("OnEnd");
        OnDestroy = luaScriptTable.Get<UnityAction>("OnDestroy");
        
        OnStart?.Invoke();
    }

    // 片段播放期间每帧执行
    public override void ProcessFrame(Playable playable, FrameData info, object playerData)
    {
        if(runOnlyGamePlay && !Application.isPlaying) return;
        
        if(luaScript == null || manager.isRebuilding) return;
        
        OnUpdate?.Invoke();
    }

    // 片段结束播放时执行（离开剪辑范围时调用一次）
    public override void OnBehaviourPause(Playable playable, FrameData info)
    {
        if(runOnlyGamePlay && !Application.isPlaying) return;
        
        if(luaScript == null || manager == null || manager.isRebuilding) return;
        
        OnEnd?.Invoke();
    }

    // Playable 销毁时调用（用于清理资源）
    public override void OnPlayableDestroy(Playable playable)
    {
        if(runOnlyGamePlay && !Application.isPlaying) return;
        
        if(luaScript == null || manager.isRebuilding) return;
        
        OnDestroy?.Invoke();
    }
}
