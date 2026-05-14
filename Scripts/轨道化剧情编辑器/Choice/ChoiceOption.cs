// ChoiceOption.cs
using System;
using System.Collections.Generic;
using UnityEngine;

// 选项数据：存储单个选项的文字和目标分组名称
[Serializable]
public class ChoiceOption
{
    [Tooltip("选项显示文字")]
    public string choiceText = "";

    [Tooltip("选择后激活的目标分组名称列表（支持多个）")]
    public List<string> targetGroupNames = new List<string>();

    [Tooltip("是否指定跳转时间点（关闭则默认跳转到选项剪辑末尾）")]
    public bool useCustomJumpTime = false;

    [Tooltip("选择后时间轴跳转到的时间点（秒）")]
    public double jumpTime = 0;
    
    // 向后兼容：保留单个目标分组字段
    [HideInInspector]
    public string targetGroupName = "";
}
