// ChoiceBehaviour.cs
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;
using UnityEngine.UI;
using TMPro;

// 选项行为：运行时处理选项显示和跳转逻辑
public class ChoiceBehaviour : PlayableBehaviour
{
    // 从 PlayableAsset 传递过来的数据
    public List<ChoiceOption> choices;
    public GameObject choiceButtonPrefab;
    public Transform container;
    public double clipStartTime;
    public double clipDuration;

    private bool hasShownUI = false;
    private bool choiceMade = false;
    private PlayableDirector director;
    private List<GameObject> spawnedButtons = new List<GameObject>();

    // 剪辑开始播放时调用
    public override void OnBehaviourPlay(Playable playable, FrameData info)
    {
        hasShownUI = false;
        choiceMade = false;
    }

    // 每帧调用，处理选项显示和循环检测
    public override void ProcessFrame(Playable playable, FrameData info, object playerData)
    {
        // 获取并缓存 Director
        if (director == null)
        {
            director = playable.GetGraph().GetResolver() as PlayableDirector;
        }
        if (director == null) return;

        // 首次进入：显示选项UI
        if (!hasShownUI)
        {
            ShowChoiceUI();
            hasShownUI = true;
        }

        // 循环播放检测：未做选择时，到达剪辑尾部则回拨到起始
        if (!choiceMade)
        {
            double clipEndTime = clipStartTime + clipDuration;
            // 使用一个小的缓冲值避免精度问题
            if (director.time >= clipEndTime - 0.05)
            {
                director.time = clipStartTime;
            }
        }
    }

    // 显示选项UI
    private void ShowChoiceUI()
    {
        if (choiceButtonPrefab == null || container == null || choices == null) return;

        // 清理旧按钮
        CleanupButtons();

        for (int i = 0; i < choices.Count; i++)
        {
            var choice = choices[i];
            GameObject buttonObj = Object.Instantiate(choiceButtonPrefab, container);
            spawnedButtons.Add(buttonObj);

            // 智能查找文本组件并设置选项文字（TMP_Text 优先，Text 兜底）
            TMP_Text tmpText = buttonObj.GetComponentInChildren<TMP_Text>();
            if (tmpText != null)
            {
                tmpText.text = choice.choiceText;
            }
            else
            {
                Text uiText = buttonObj.GetComponentInChildren<Text>();
                if (uiText != null)
                    uiText.text = choice.choiceText;
            }

            // 绑定按钮点击事件
            var button = buttonObj.GetComponent<Button>();
            if (button != null)
            {
                var groupName = choice.targetGroupName; // 闭包捕获
                button.onClick.AddListener(() => OnChoiceSelected(groupName));
            }
        }
    }

    // 选项被选中时的回调
    private void OnChoiceSelected(string targetGroupName)
    {
        choiceMade = true;
        CleanupButtons();
    
        if (director == null) return;
    
        TimelineAsset timelineAsset = director.playableAsset as TimelineAsset;
        if (timelineAsset == null) return;
    
        // 遍历所有根轨道，将所有 GroupTrack 失活，仅激活目标分组
        foreach (var rootTrack in timelineAsset.GetRootTracks())
        {
            if (rootTrack is GroupTrack groupTrack)
            {
                groupTrack.muted = (groupTrack.name != targetGroupName);
            }
        }
    
        // 重建图表使 muted 更改生效
        double currentTime = director.time;
        director.RebuildGraph();
        director.time = currentTime;
        director.Play();
    }

    // 清理生成的按钮
    private void CleanupButtons()
    {
        foreach (var btn in spawnedButtons)
        {
            if (btn != null)
                Object.Destroy(btn);
        }
        spawnedButtons.Clear();
    }

    // Playable 销毁时清理
    public override void OnPlayableDestroy(Playable playable)
    {
        CleanupButtons();
    }

    // 剪辑暂停或结束时清理
    public override void OnBehaviourPause(Playable playable, FrameData info)
    {
        // 如果已做出选择且剪辑结束，清理按钮
        if (choiceMade)
        {
            CleanupButtons();
        }
    }
}
