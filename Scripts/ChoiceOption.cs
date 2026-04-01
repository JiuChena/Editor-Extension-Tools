// ChoiceOption.cs
using System;
using UnityEngine;

// 选项数据：存储单个选项的文字和跳转时间
[Serializable]
public class ChoiceOption
{
    [Tooltip("选项显示文字")]
    public string choiceText = "";

    [Tooltip("选择后跳转的Timeline时间点（秒）")]
    public double targetTime = 0;
}
