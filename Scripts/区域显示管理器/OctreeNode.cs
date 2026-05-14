using System.Collections.Generic;
using UnityEngine;

public class OctreeNode
{
    private Bounds bounds;
    private float minSize;
    private int maxObjectsPerNode;

    private List<OctreeElement> objects;
    private OctreeNode[] children;
    private bool isDivided;

    public Bounds Bounds => bounds;
    public List<OctreeElement> Objects => objects;
    public bool IsDivided => isDivided;
    public OctreeNode[] Children => children;

    public OctreeNode(Bounds bounds, float minSize, int maxObjects)
    {
        this.bounds = bounds;
        this.minSize = minSize;
        this.maxObjectsPerNode = maxObjects;
        this.objects = new List<OctreeElement>();
        this.children = new OctreeNode[8];
    }

    /// <summary>
    /// 向当前节点插入物体（递归）
    /// </summary>
    public void Insert(OctreeElement element)
    {
        // 1. 如果物体不在当前节点范围内，直接拒绝
        if (!BoundsContainsInclusive(bounds, element.Position)) return;

        // 2. 如果已经细分，尝试插入子节点
        if (isDivided)
        {
            int index = GetChildIndex(element.Position);
            if (index >= 0) // 如果物体完全在某个子节点内
            {
                children[index].Insert(element);
                return;
            }
        }

        // 3. 添加到当前节点
        objects.Add(element);

        // 4. 检查是否需要细分
        if (objects.Count > maxObjectsPerNode && !isDivided)
        {
            // 防止无限细分：检查尺寸是否小于最小尺寸
            if (bounds.size.x / 2f < minSize)
            {
                return; // 达到最小尺寸，不再细分，充当普通列表
            }

            Subdivide();
        }
    }

    /// <summary>
    /// 将当前节点一分为八
    /// </summary>
    private void Subdivide()
    {
        Vector3 childSize = bounds.size / 2f;
        Vector3 childOffset = childSize / 2f;  // 关键修正：偏移为子节点尺寸的一半
        Vector3 center = bounds.center;

        children[0] = new OctreeNode(new Bounds(center + new Vector3(-childOffset.x, -childOffset.y, -childOffset.z), childSize), minSize, maxObjectsPerNode); // 左下后
        children[1] = new OctreeNode(new Bounds(center + new Vector3( childOffset.x, -childOffset.y, -childOffset.z), childSize), minSize, maxObjectsPerNode); // 右下后
        children[2] = new OctreeNode(new Bounds(center + new Vector3(-childOffset.x,  childOffset.y, -childOffset.z), childSize), minSize, maxObjectsPerNode); // 左上后
        children[3] = new OctreeNode(new Bounds(center + new Vector3( childOffset.x,  childOffset.y, -childOffset.z), childSize), minSize, maxObjectsPerNode); // 右上后
        children[4] = new OctreeNode(new Bounds(center + new Vector3(-childOffset.x, -childOffset.y,  childOffset.z), childSize), minSize, maxObjectsPerNode); // 左下前
        children[5] = new OctreeNode(new Bounds(center + new Vector3( childOffset.x, -childOffset.y,  childOffset.z), childSize), minSize, maxObjectsPerNode); // 右下前
        children[6] = new OctreeNode(new Bounds(center + new Vector3(-childOffset.x,  childOffset.y,  childOffset.z), childSize), minSize, maxObjectsPerNode); // 左上前
        children[7] = new OctreeNode(new Bounds(center + new Vector3( childOffset.x,  childOffset.y,  childOffset.z), childSize), minSize, maxObjectsPerNode); // 右上前

        isDivided = true;

        // 将当前节点的物体重新分配到子节点
        for (int i = objects.Count - 1; i >= 0; i--)
        {
            int index = GetChildIndex(objects[i].Position);
            if (index >= 0)
            {
                children[index].Insert(objects[i]);
                objects.RemoveAt(i);
            }
            // 如果 index == -1，说明物体跨越了子节点边界，保留在当前父节点中
        }
    }

    /// <summary>
    /// 判断点属于哪个子节点（返回索引 0-7），如果跨越边界返回 -1
    /// </summary>
    private int GetChildIndex(Vector3 position)
    {
        // 这里我们使用简化的中心点判断。
        // 对于更精确的判断（结合物体半径），可以使用上面的 IsFullyContained
        bool right = position.x >= bounds.center.x;
        bool top = position.y >= bounds.center.y;
        bool front = position.z >= bounds.center.z;

        int index = 0;
        if (right) index += 1;
        if (top) index += 2;
        if (front) index += 4;

        return index;
    }

    /// <summary>
    /// 查询指定范围内的物体（递归）
    /// </summary>
    public void Query(Bounds queryBounds, ref List<OctreeElement> result)
    {
        // 如果查询范围与当前节点不相交，直接返回
        if (!bounds.Intersects(queryBounds)) return;

        // 检查当前节点的物体
        foreach (var obj in objects)
        {
            if (BoundsContainsInclusive(queryBounds, obj.Position))
            {
                result.Add(obj);
            }
        }

        // 如果有子节点，递归查询
        if (isDivided)
        {
            for (int i = 0; i < 8; i++)
            {
                children[i].Query(queryBounds, ref result);
            }
        }
    }

    /// <summary>
    /// 包含边界的位置判断（Bounds.Contains使用开区间，边界上的点会被排除）
    /// </summary>
    public static bool BoundsContainsInclusive(Bounds bounds, Vector3 position, float margin = 0.001f)
    {
        Vector3 min = bounds.min;
        Vector3 max = bounds.max;
        return position.x >= min.x - margin && position.x <= max.x + margin
            && position.y >= min.y - margin && position.y <= max.y + margin
            && position.z >= min.z - margin && position.z <= max.z + margin;
    }

    /// <summary>
    /// 绘制调试线框（在ZoneManager中调用）
    /// </summary>
    public void DrawGizmos()
    {
        Gizmos.DrawWireCube(bounds.center, bounds.size);

        if (isDivided)
        {
            for (int i = 0; i < 8; i++)
            {
                children[i].DrawGizmos();
            }
        }
    }

    /// <summary>
    /// 绘制调试线框（带颜色）
    /// </summary>
    public void DrawGizmos(Color color)
    {
        Gizmos.color = color;
        Gizmos.DrawWireCube(bounds.center, bounds.size);

        if (isDivided)
        {
            for (int i = 0; i < 8; i++)
            {
                children[i].DrawGizmos(color);
            }
        }
    }

    /// <summary>
    /// 收集所有含物体的节点（递归）
    /// </summary>
    public void CollectNonEmptyNodes(List<OctreeNode> result)
    {
        if (objects.Count > 0)
        {
            result.Add(this);
        }

        if (isDivided)
        {
            for (int i = 0; i < 8; i++)
            {
                children[i].CollectNonEmptyNodes(result);
            }
        }
    }
}
