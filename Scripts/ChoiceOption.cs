// ChoiceOption.cs
using System;
using UnityEngine;

// 选项数据：存储单个选项的文字和目标分组名称
[Serializable]
public class ChoiceOption
{
    [Tooltip("选项显示文字")]
    public string choiceText = "";

    [Tooltip("选择后激活的目标分组名称")]
    public string targetGroupName = "";
}
