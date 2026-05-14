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
    public bool branchJump;
    public List<ChoiceOption> choices;
    public GameObject choiceButtonPrefab;
    public Transform container;
    public double clipStartTime;
    public double clipDuration;
    public string currentGroupName; // 当前选项轨道所在分组的名称

    private bool hasShownUI = false;
    private bool choiceMade = false;
    private PlayableDirector director;
    private List<GameObject> spawnedButtons = new List<GameObject>();
    private BranchingStoryEditingManager manager;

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

        // 首次进入时，在 director 的 GameObject 上获取或创建恢复组件
        if (manager == null && director != null)
        {
            manager = director.GetComponent<BranchingStoryEditingManager>();
            if (manager == null)
                manager = director.gameObject.AddComponent<BranchingStoryEditingManager>();
        }

        // 首次进入：显示选项UI
        if (!hasShownUI)
        {
            // 通过 restorer 保存原始状态
            TimelineAsset timelineAsset = director.playableAsset as TimelineAsset;
            if (timelineAsset != null)
                manager.SaveOriginalMutedStates(timelineAsset);
            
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
                var groupNames = choice.targetGroupNames;
                var useCustomJump = choice.useCustomJumpTime;
                var jumpTime = choice.jumpTime;
                button.onClick.AddListener(() => OnChoiceSelected(groupNames, useCustomJump, jumpTime));
            }
        }
    }

    // 选项被选中时的回调
    private void OnChoiceSelected(List<string> targetGroupNames, bool useCustomJumpTime, double jumpTime)
    {
        choiceMade = true;
        CleanupButtons();
    
        if (director == null) return;
    
        TimelineAsset timelineAsset = director.playableAsset as TimelineAsset;
        if (timelineAsset == null) return;
    
        // 遍历所有根轨道下的分组

        if (branchJump)
        {
            foreach (var rootTrack in timelineAsset.GetRootTracks())
            {

                if (rootTrack is GroupTrack groupTrack)
                {
                    ProcessGroupMutedState(groupTrack, targetGroupNames, false);
                }
            }
        
            // 重建图表使 muted 更改生效
            manager.isRebuilding = true;
        
            director.Pause();
            director.RebuildGraph();
            director.Resume();
        
            manager.isRebuilding = false;
        }
        
        // 跳转时间点：如果开发者指定了自定义跳转时间则跳转到该时间点，否则跳转到剪辑末尾
        if (useCustomJumpTime)
        {
            director.time = jumpTime;
        }
        else
        {
            double clipEndTime = clipStartTime + clipDuration;
            director.time = clipEndTime;
        }
        
        director.Play();
    }
    
    // 递归设置分组的 muted 状态（只处理 GroupTrack，不处理普通子轨道）
    private void SetGroupMuted(GroupTrack groupTrack, bool muted)
    {
        groupTrack.muted = muted;
        foreach (var childTrack in groupTrack.GetChildTracks())
        {
            // 只递归处理子分组，普通轨道不修改 muted
            if (childTrack is GroupTrack childGroup)
            {
                SetGroupMuted(childGroup, muted);
            }
        }
    }
    
    // 处理分组的 muted 状态（递归处理嵌套分组，不处理普通子轨道）
    private void ProcessGroupMutedState(GroupTrack groupTrack, List<string> targetGroupNames, bool isUnderTarget)
    {
        string groupName = groupTrack.name;
            
        // 计算当前分组是否是目标分组
        bool isTargetGroup = targetGroupNames != null && targetGroupNames.Contains(groupName);
    
        // 计算当前分组是否在目标分组的层级结构内部
        bool isCurrentlyUnderTarget = isUnderTarget || isTargetGroup;
    
        // 情况a: 当前选项轨道所在的分组 - 保持不变（不修改 muted）
        if (!string.IsNullOrEmpty(currentGroupName) && groupName == currentGroupName)
        {
            // 保持原状，不做任何修改
        }
        // 情况b: 目标分组或处于目标分组层级内部 - 激活（同时激活所有子轨道）
        else if (isCurrentlyUnderTarget)
        {
            SetGroupMuted(groupTrack, false);
        }
        // 情况c: 其余所有分组 - 禁用（同时禁用所有子轨道）
        else
        {
            SetGroupMuted(groupTrack, true);
        }
    
        // 递归处理子分组，传递 isCurrentlyUnderTarget 状态
        foreach (var childTrack in groupTrack.GetChildTracks())
        {
            if (childTrack is GroupTrack childGroup)
            {
                ProcessGroupMutedState(childGroup, targetGroupNames, isCurrentlyUnderTarget);
            }
        }
    }

    // 清理生成的按钮
    private void CleanupButtons()
    {
        foreach (var btn in spawnedButtons)
        {
            if (btn != null)
            {
                if (Application.isPlaying)
                    Object.Destroy(btn);
                else
                    Object.DestroyImmediate(btn);
            }
        }
        spawnedButtons.Clear();
    }
    
    // Playable 销毁时清理
    public override void OnPlayableDestroy(Playable playable)
    {
        CleanupButtons();
        // 恢复逻辑已委托给 restorer 组件，无需在此处理
    }

    // 剪辑暂停或结束时清理
    public override void OnBehaviourPause(Playable playable, FrameData info)
    {
        // 如果已做出选择，清理自身生成的按钮
        if (choiceMade)
        {
            CleanupButtons();
        }

        // 片段结束时检查容器中是否有残留子物体，如果有则清除
        if (container != null && container.childCount > 0)
        {
            for (int i = container.childCount - 1; i >= 0; i--)
            {
                var child = container.GetChild(i).gameObject;
                if (Application.isPlaying)
                    Object.Destroy(child);
                else
                    Object.DestroyImmediate(child);
            }
        }
    }
}
