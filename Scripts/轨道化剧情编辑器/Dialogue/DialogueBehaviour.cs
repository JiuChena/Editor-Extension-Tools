// DialogueBehaviour.cs
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;
using UnityEngine.UI;
using TMPro;

// 对话行为：运行时处理逐字显示逻辑
// 支持 UnityEngine.UI.Text 和 TMPro.TMP_Text 两种文本组件
public class DialogueBehaviour : PlayableBehaviour
{
    // 从 PlayableAsset 传递过来的数据
    public string speakerName = "";
    public string dialogueText = "";
    public float textSpeed = 0.05f;

    // 通过 ExposedReference 解析后传入的组件引用
    public Component speakerComponent;   // 人名文本组件
    public Component dialogueComponent;  // 对话内容文本组件
    
    // 结束跳转配置（由 PlayableAsset 传入）
    public bool enableEndJump = false;
    public float endJumpDuration = 1.0f;
    public double clipStartTime;
    public double clipDuration;
    
    // 缓存的 Director 和 Restorer
    private PlayableDirector director;
    private BranchingStoryEditingManager manager;
    
    // 每帧调用，处理逐字显示逻辑
    public override void ProcessFrame(Playable playable, FrameData info, object playerData)
    {
        // 获取并缓存 Director
        if (director == null)
        {
            director = playable.GetGraph().GetResolver() as PlayableDirector;
        }
        if (director == null) return;
    
        // 获取或创建 restorer 组件
        if (manager == null)
        {
            manager = director.GetComponent<BranchingStoryEditingManager>();
            if (manager == null)
                manager = director.gameObject.AddComponent<BranchingStoryEditingManager>();
        }
    
        double clipEndTime = clipStartTime + clipDuration;
    
        // 检查跳过对话请求
        if (manager.ConsumeSkipRequest())
        {
            if (enableEndJump && director.time >= clipEndTime - endJumpDuration && director.time < clipEndTime)
            {
                // 已在循环等待区内，彻底跳过该片段
                director.time = clipEndTime + 0.05;
                return;
            }
            else if (enableEndJump)
            {
                // 不在等待区，跳转到等待区起始位置
                director.time = clipEndTime - endJumpDuration;
                return;
            }
            else
            {
                // 未开启结束跳转，直接跳过该片段
                director.time = clipEndTime + 0.05;
                return;
            }
        }
    
        // 片段结束跳转：到达片段末尾时回拨到等待区起始
        if (enableEndJump)
        {
            if (director.time >= clipEndTime - 0.05)
            {
                director.time = clipEndTime - endJumpDuration;
            }
        }
    
        // === 处理人名显示（无打字机效果，直接显示） ===
        if (speakerComponent != null && !string.IsNullOrEmpty(speakerName))
        {
            // 智能查找人名文本组件
            TMP_Text speakerTmp = speakerComponent as TMP_Text;
            Text speakerUiText = speakerComponent as Text;
            if (speakerTmp == null && speakerUiText == null)
            {
                speakerTmp = speakerComponent.GetComponent<TMP_Text>();
                if (speakerTmp == null)
                    speakerUiText = speakerComponent.GetComponent<Text>();
            }

            // 直接显示人名
            if (speakerTmp != null)
                speakerTmp.text = speakerName;
            else if (speakerUiText != null)
                speakerUiText.text = speakerName;
        }

        // === 处理对话内容显示（逐字打字机效果） ===
        if (dialogueComponent != null && !string.IsNullOrEmpty(dialogueText))
        {
            // 智能查找对话文本组件
            TMP_Text dialogueTmp = dialogueComponent as TMP_Text;
            Text dialogueUiText = dialogueComponent as Text;
            if (dialogueTmp == null && dialogueUiText == null)
            {
                dialogueTmp = dialogueComponent.GetComponent<TMP_Text>();
                if (dialogueTmp == null)
                    dialogueUiText = dialogueComponent.GetComponent<Text>();
            }

            // 根据当前播放时间计算应显示的字符数
            double currentTime = playable.GetTime();
            int charCount = Mathf.FloorToInt((float)(currentTime / textSpeed));
            charCount = Mathf.Clamp(charCount, 0, dialogueText.Length);
            string displayText = dialogueText.Substring(0, charCount);

            // 赋值到对应组件
            if (dialogueTmp != null)
                dialogueTmp.text = displayText;
            else if (dialogueUiText != null)
                dialogueUiText.text = displayText;
        }
    }

    // 当剪辑结束或暂停时调用
    public override void OnBehaviourPause(Playable playable, FrameData info)
    {
        // 检查是否是因为剪辑播放完毕而暂停
        if (info.effectivePlayState == PlayState.Paused)
        {
            // 获取当前剪辑信息
            double clipEndTime = playable.GetDuration();
            double currentTime = playable.GetTime();
            
            // 如果已经播放到剪辑末尾（允许小误差），则清除文本
            if (currentTime >= clipEndTime - 0.05)
            {
                ClearDialogueText();
            }
        }
    }
    
    // 清除对话文本和人名
    private void ClearDialogueText()
    {
        // 清除人名
        if (speakerComponent != null)
        {
            TMP_Text speakerTmp = speakerComponent as TMP_Text;
            Text speakerUiText = speakerComponent as Text;
            if (speakerTmp == null && speakerUiText == null)
            {
                speakerTmp = speakerComponent.GetComponent<TMP_Text>();
                if (speakerTmp == null)
                    speakerUiText = speakerComponent.GetComponent<Text>();
            }
            
            if (speakerTmp != null)
                speakerTmp.text = "";
            else if (speakerUiText != null)
                speakerUiText.text = "";
        }
        
        // 清除对话内容
        if (dialogueComponent != null)
        {
            TMP_Text dialogueTmp = dialogueComponent as TMP_Text;
            Text dialogueUiText = dialogueComponent as Text;
            if (dialogueTmp == null && dialogueUiText == null)
            {
                dialogueTmp = dialogueComponent.GetComponent<TMP_Text>();
                if (dialogueTmp == null)
                    dialogueUiText = dialogueComponent.GetComponent<Text>();
            }
            
            if (dialogueTmp != null)
                dialogueTmp.text = "";
            else if (dialogueUiText != null)
                dialogueUiText.text = "";
        }
    }
}
