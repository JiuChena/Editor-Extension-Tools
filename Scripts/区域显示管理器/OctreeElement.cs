using UnityEngine;

/// <summary>
/// 存入八叉树的物体包装类
/// </summary>
public class OctreeElement
{
    public Transform Transform { get; private set; }
    public Vector3 Position { get; private set; }
    public float Radius { get; private set; } // 物体的包围球半径，用于判断是否跨越边界

    public OctreeElement(Transform trans, float radius)
    {
        Transform = trans;
        Radius = radius;
        UpdatePosition();
    }

    public void UpdatePosition()
    {
        Position = Transform.position;
    }

    // 判断该物体的包围球是否完全包含在指定边界内
    public bool IsFullyContained(Bounds bounds)
    {
        return bounds.Contains(new Vector3(
            Position.x + Radius,
            Position.y + Radius,
            Position.z + Radius
        )) && bounds.Contains(new Vector3(
            Position.x - Radius,
            Position.y - Radius,
            Position.z - Radius
        ));
    }
}