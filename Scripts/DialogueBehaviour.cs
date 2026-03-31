// DialogueBehaviour.cs
using UnityEngine;
using UnityEngine.Playables;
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

    // 每帧调用，处理逐字显示逻辑
    public override void ProcessFrame(Playable playable, FrameData info, object playerData)
    {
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
        // 不清空文本，保留最终文本状态
        // 这样对话结束后文字仍然可见
        if (info.effectivePlayState == PlayState.Paused)
        {
        }
    }
}
