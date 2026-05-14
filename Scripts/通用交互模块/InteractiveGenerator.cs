using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using XLua;
using Color = System.Drawing.Color;

public class InteractiveGenerator : MonoBehaviour
{
    [Header("基础设置")]
    public LayerMask interactionLayer;
    [Space(10)]
    [Tooltip("一次性交互")] public bool disposable = false;
    
    [Tooltip("Lua脚本")] public TextAsset luaScript;
    [Tooltip("交互函数")] public string actionName;

    [Header("交互外观")] [Space(10)]
    [Tooltip("交互图标")] public Sprite interactionSprite;
    [Tooltip("交互文本")] public string interactionText;
    [Header("选项混合色")] public Color blendColor = Color.White;

    private bool interactedState = true;
    private LuaTable envTable;
    private UnityAction InteractionEvent;
    private BoxCollider collider;
    
    private void Start()
    {
        collider = GetComponent<BoxCollider>();

        if (luaScript != null)
        {
            envTable = LuaEnvManager.Instance.NewTable();
            LuaTable meta = LuaEnvManager.Instance.NewTable();
            meta.Set("__index", LuaEnvManager.Instance.Global);
            envTable.SetMetaTable(meta);
            meta.Dispose();
            envTable.Set("self", this);
        
            LuaEnvManager.Instance.DoString(luaScript.text, luaScript.name, envTable);
            InteractionEvent += envTable.Get<UnityAction>(actionName);
            if (disposable) InteractionEvent += Dispose;
        }
    }

    private void OnDestroy()
    {
        Dispose();
        
        if(luaScript == null) return;
        
        //清理交互事件，Lua区域环境
        InteractionEvent = null;
        envTable.Dispose();
        envTable = null;
    }

    public void OnEnable()
    {
        if(disposable && interactedState) this.gameObject.SetActive(false);
    }

    private void Dispose()
    {
        interactedState = false;
        
        foreach (var receiver in receivers.Values) receiver.RemoveInteractionEvent(InteractionEvent);
        receivers.Clear();
        
        this.gameObject.SetActive(false);
    }

    //交互物必须是满足交互层级并且触发交互的物体拥有交互接收器
    //交互发生器 ->  交互接收器，收到传讯之后添加一个交互选项与交互事件
    
    //通过交互区域管理器的区域检测器使得某一区域交互发生器生效，管理器使用对象池为每一个交互物激活交互发生器
    
    private InteractiveReceiver receiver;
    private Dictionary<GameObject, InteractiveReceiver> receivers = new Dictionary<GameObject, InteractiveReceiver>();

    private void OnTriggerEnter(Collider other)
    {
        if ((1 << other.gameObject.layer & interactionLayer) != 0)
        {
            if((receiver = other.GetComponent<InteractiveReceiver>()) == null) return;
            
            //向接收者发送交互信息
            receiver.AddInteractionEvent(InteractionEvent, new OptionInformation() { color = blendColor, sprite = interactionSprite, text = interactionText});
            
            receivers.Add(other.gameObject, receiver);
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (receivers.ContainsKey(other.gameObject))
        {
            //向接收者移除交互信息
            receivers[other.gameObject].RemoveInteractionEvent(InteractionEvent);
            
            receivers.Remove(other.gameObject);
        }
    }
}