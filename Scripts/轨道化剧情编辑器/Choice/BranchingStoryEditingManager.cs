using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;
using UnityEngine.UI;
using UnityEngine.Events;

// 辅助组件：挂载在 PlayableDirector 所在 GameObject 上，
// 负责在物体销毁、失活、游戏结束、Timeline播放结束时恢复所有分组的原始 muted 状态
public class BranchingStoryEditingManager : MonoBehaviour
{
    [Tooltip("跳过对话按钮（按下后跳过当前对话片段）")]
    public Button skipDialogueButton;

    private Dictionary<TrackAsset, bool> originalMutedStates = new Dictionary<TrackAsset, bool>();
    private bool hasSavedStates = false;
    private PlayableDirector director;
    private bool _skipRequested = false;
    
    [HideInInspector] public bool isRebuilding = false;

    // Timeline 开始播放时调用的事件容器
    private UnityEvent onTimelineStarted = new UnityEvent();
    // Timeline 结束播放时调用的事件容器
    private UnityEvent onTimelineStopped = new UnityEvent();

    private void Awake()
    {
        director = GetComponent<PlayableDirector>();
        if (director != null)
        {
            director.played += OnDirectorPlayed;
            director.stopped += OnDirectorStopped;
        }
        if (skipDialogueButton != null)
        {
            skipDialogueButton.onClick.AddListener(OnSkipDialogueClicked);
        }
    }
    
    private void OnSkipDialogueClicked()
    {
        _skipRequested = true;
    }
    
    public bool ConsumeSkipRequest()
    {
        if (_skipRequested)
        {
            _skipRequested = false;
            return true;
        }
        return false;
    }

    // Timeline 开始播放时调用
    private void OnDirectorPlayed(PlayableDirector obj)
    {
        if (!isRebuilding)
        {
            onTimelineStarted.Invoke();
        }
    }

    // Timeline 播放结束时恢复并触发事件
    private void OnDirectorStopped(PlayableDirector obj)
    {
        RestoreOriginalMutedStates();
        if (!isRebuilding)
        {
            onTimelineStopped.Invoke();
        }
    }

    // 保存所有轨道的原始 muted 状态（只在首次调用时保存，防止重复覆盖）
    public void SaveOriginalMutedStates(TimelineAsset timelineAsset)
    {
        if (hasSavedStates || timelineAsset == null) return;
        
        originalMutedStates.Clear();
        foreach (var rootTrack in timelineAsset.GetRootTracks())
        {
            SaveTrackMutedStateRecursive(rootTrack);
        }
        hasSavedStates = true;
    }

    private void SaveTrackMutedStateRecursive(TrackAsset track)
    {
        if (track == null) return;
        originalMutedStates[track] = track.muted;
        foreach (var childTrack in track.GetChildTracks())
        {
            SaveTrackMutedStateRecursive(childTrack);
        }
    }

    // 恢复所有轨道的原始 muted 状态
    public void RestoreOriginalMutedStates()
    {
        foreach (var kvp in originalMutedStates)
        {
            if (kvp.Key != null)
            {
                kvp.Key.muted = kvp.Value;
            }
        }
        originalMutedStates.Clear();
        hasSavedStates = false;
    }

    // 物体失活/禁用时恢复
    private void OnDisable()
    {
        RestoreOriginalMutedStates();
    }

    // 物体销毁时恢复并取消事件订阅
    private void OnDestroy()
    {
        RestoreOriginalMutedStates();
        UnsubscribeEvents();
    }

    // 游戏结束时恢复（编辑器中停止播放）
    private void OnApplicationQuit()
    {
        RestoreOriginalMutedStates();
    }

    // 添加 Timeline 开始播放时的回调
    public void AddOnTimelineStartedListener(UnityAction callback)
    {
        onTimelineStarted.AddListener(callback);
    }

    // 移除 Timeline 开始播放时的回调
    public void RemoveOnTimelineStartedListener(UnityAction callback)
    {
        onTimelineStarted.RemoveListener(callback);
    }

    // 添加 Timeline 结束播放时的回调
    public void AddOnTimelineStoppedListener(UnityAction callback)
    {
        onTimelineStopped.AddListener(callback);
    }

    // 移除 Timeline 结束播放时的回调
    public void RemoveOnTimelineStoppedListener(UnityAction callback)
    {
        onTimelineStopped.RemoveListener(callback);
    }

    // 取消事件订阅，防止内存泄漏
    private void UnsubscribeEvents()
    {
        if (director != null)
        {
            director.played -= OnDirectorPlayed;
            director.stopped -= OnDirectorStopped;
        }
        if (skipDialogueButton != null)
        {
            skipDialogueButton.onClick.RemoveListener(OnSkipDialogueClicked);
        }

        if (onTimelineStarted != null)
        {
            onTimelineStarted.RemoveAllListeners();
        }

        if (onTimelineStopped != null)
        {
            onTimelineStopped.RemoveAllListeners();
        }
    }
}
