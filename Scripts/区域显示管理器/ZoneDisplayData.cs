using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 用于在Inspector中序列化展示每个分区的数据
/// </summary>
[System.Serializable]
public class ZoneDisplayData
{
    public Vector3 center;
    public Vector3 size;
    public List<GameObject> objects = new List<GameObject>();
    public bool showGizmo = false;
}
