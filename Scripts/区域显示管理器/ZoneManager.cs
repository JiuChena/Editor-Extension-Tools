using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Unity.EditorCoroutines.Editor;
using UnityEngine;

public enum ScanMode
{
    ListGlobalSearch,       // 全局搜索（从开发者提供的列表中检索）
    AreaColliderSearch  // 区域内Collider搜索（使用OverlapBox）
}

public class ZoneManager : MonoBehaviour
{
    [Header("区域设置")]
    public Vector3 ZoneCenter = Vector3.zero;
    public Vector3 ZoneSize = new Vector3(50, 50, 50);

    [Header("八叉树参数")]
    [Tooltip("单个节点最多容纳多少个物体才触发细分")]
    public int MaxObjectsPerNode = 5;
    [Tooltip("节点最小尺寸，防止无限细分")]
    public float MinNodeSize = 2f;

    [Header("动态更新")]
    [Tooltip("每隔多少秒重建一次树（0表示每帧重建）")]
    public float RebuildInterval = 0.5f;

    [Header("运行时区域检测")]
    [Tooltip("检测间隔时间")]
    [Range(0f, 1f)]
    public float detectionInterval = 0.2f;

    [Tooltip("需要检测的目标物体层级")]
    public LayerMask detectionLayers;

    [Header("编辑器扫描设置")]
    public ScanMode scanMode = ScanMode.AreaColliderSearch;

    [Tooltip("全局搜索模式下，将需要管理的物体拖入此列表")] 
    public List<Transform> globalSearchTargets = new List<Transform>();

    public LayerMask scanLayers = ~0; // 默认扫描所有层级
    public float objectBoundRadius = 0.5f;

    [HideInInspector]
    public List<ZoneDisplayData> zoneDataList = new List<ZoneDisplayData>();

    private OctreeNode rootNode;
    private List<OctreeElement> allManagedObjects = new List<OctreeElement>();
    private float rebuildTimer;
    private float detectionTimer;

    // 记录每个检测目标当前所在的分区索引（key: collider instanceID, value: zone index）
    private Dictionary<int, int> objectZoneMap = new Dictionary<int, int>();
    
    private List<GameObject> gos = new List<GameObject>();
    private List<bool> gosActive = new List<bool>();
    
    void Start()
    {
        Bounds initialBounds = new Bounds(ZoneCenter, ZoneSize);
        rootNode = new OctreeNode(initialBounds, MinNodeSize, MaxObjectsPerNode);
    }

    void Update()
    {
        rebuildTimer += Time.deltaTime;
        if (rebuildTimer >= RebuildInterval)
        {
            rebuildTimer = 0f;
            RebuildTree();
        }

        // 运行时区域检测
        detectionTimer += Time.deltaTime;
        if (detectionTimer >= detectionInterval)
        {
            detectionTimer = 0f;
            PerformDetection();
        }
    }

    /// <summary>
    /// 注册物体到管理器（例如物体生成时调用）
    /// </summary>
    public void RegisterObject(Transform obj, float boundRadius = 0.5f)
    {
        allManagedObjects.Add(new OctreeElement(obj, boundRadius));
    }

    /// <summary>
    /// 注销物体（例如物体销毁时调用）
    /// </summary>
    public void UnregisterObject(Transform obj)
    {
        allManagedObjects.RemoveAll(e => e.Transform == obj);
    }

    /// <summary>
    /// 重建八叉树（处理动态物体移动的核心）
    /// </summary>
    private void RebuildTree()
    {
        // 1. 重新创建根节点（清空旧树）
        Bounds newBounds = new Bounds(ZoneCenter, ZoneSize);
        rootNode = new OctreeNode(newBounds, MinNodeSize, MaxObjectsPerNode);

        // 2. 更新所有物体位置并重新插入
        foreach (var element in allManagedObjects)
        {
            // 如果物体被销毁了，顺便清理掉
            if (element.Transform == null)
            {
                continue;
            }
            
            element.UpdatePosition();
            rootNode.Insert(element);
        }

        // 清理空引用
        allManagedObjects.RemoveAll(e => e.Transform == null);
    }

    /// <summary>
    /// 对外暴露的查询接口：获取某区域内的所有物体
    /// </summary>
    public List<Transform> GetObjectsInArea(Vector3 center, float radius)
    {
        Bounds queryBounds = new Bounds(center, Vector3.one * radius * 2f);
        List<OctreeElement> results = new List<OctreeElement>();
        
        rootNode.Query(queryBounds, ref results);

        List<Transform> transforms = new List<Transform>();
        foreach (var el in results)
        {
            transforms.Add(el.Transform);
        }
        return transforms;
    }

    /// <summary>
    /// 获取某区域内的物体数量
    /// </summary>
    public int GetObjectCountInArea(Vector3 center, float radius)
    {
        return GetObjectsInArea(center, radius).Count;
    }

    /// <summary>
    /// 执行运行时区域检测
    /// </summary>
    private void PerformDetection()
    {
        if (zoneDataList == null || zoneDataList.Count == 0) return;

        Collider[] detected = Physics.OverlapBox(ZoneCenter, ZoneSize / 2f, Quaternion.identity, detectionLayers);

        // 记录本帧检测到的 collider instanceID 集合
        HashSet<int> currentDetected = new HashSet<int>();

        foreach (var col in detected)
        {
            int id = col.GetInstanceID();
            Vector3 pos = col.transform.position;

            // 找到包含该物体的最小区域
            int bestIndex = -1;
            float bestVolume = float.MaxValue;

            for (int i = 0; i < zoneDataList.Count; i++)
            {
                var zone = zoneDataList[i];
                Bounds zoneBounds = new Bounds(zone.center, zone.size);
                if (OctreeNode.BoundsContainsInclusive(zoneBounds, pos))
                {
                    float volume = zone.size.x * zone.size.y * zone.size.z;
                    if (volume < bestVolume)
                    {
                        bestVolume = volume;
                        bestIndex = i;
                    }
                }
            }

            if (bestIndex >= 0)
            {
                currentDetected.Add(id);

                // 判断是否为新进入或切换了分区
                bool isNewEntry = !objectZoneMap.ContainsKey(id) || objectZoneMap[id] != bestIndex;
                if (isNewEntry)
                {
                    objectZoneMap[id] = bestIndex;
                    StartCoroutine(OnObjectsDetectedInZone(zoneDataList[bestIndex].objects));
                }
            }
        }

        // 检查上一帧存在但本帧不在任何分区内的物体，触发离开事件
        List<int> exitedIds = new List<int>();
        foreach (var kv in objectZoneMap)
        {
            if (!currentDetected.Contains(kv.Key))
            {
                exitedIds.Add(kv.Key);
            }
        }
        foreach (int id in exitedIds)
        {
            int zoneIndex = objectZoneMap[id];
            objectZoneMap.Remove(id);
            StartCoroutine(OnObjectsDetectedOutZone(zoneDataList[zoneIndex].objects));
        }
    }

    /// <summary>
    /// 当检测到目标物体进入某个分区时调用此协程
    /// 参数为该分区内事先分好的所有物体列表
    /// </summary>
    private IEnumerator OnObjectsDetectedInZone(List<GameObject> objectsInZone)
    {
        // TODO: 此处编写检测到物体后的处理逻辑

        int count = 0;
        for (int i = 0; i < objectsInZone.Count; i++)
        {
            int index = gos.IndexOf(objectsInZone[i]);
            if(index == -1) continue;
            
            objectsInZone[i].SetActive(gosActive[index]);
            count++;
            
            if(count % 100 == 0) yield return null;
        }
    }
    
    /// <summary>
    /// 当检测到目标物体进入某个分区时调用此协程
    /// 参数为该分区内事先分好的所有物体列表
    /// </summary>
    private IEnumerator OnObjectsDetectedOutZone(List<GameObject> objectsInZone)
    {
        // TODO: 此处编写检测到物体后的处理逻辑

        int count = 0;
        for (int i = 0; i < objectsInZone.Count; i++)
        {
            objectsInZone[i].SetActive(false);
            count++;
            
            if(count % 100 == 0) yield return null;
        }
    }

    /// <summary>
    /// 编辑器中扫描区域内指定层级的所有物体并分区（供Editor脚本调用）
    /// </summary>
    public void ScanAndPartition()
    {
        CancelBake();
        
        zoneDataList.Clear();

        // 创建临时八叉树
        Bounds zoneBounds = new Bounds(ZoneCenter, ZoneSize);
        OctreeNode tempRoot = new OctreeNode(zoneBounds, MinNodeSize, MaxObjectsPerNode);
        List<OctreeElement> elements = new List<OctreeElement>();

        switch (scanMode)
        {
            case ScanMode.ListGlobalSearch:
                // 从开发者指定的列表中获取物体
                foreach (var trans in globalSearchTargets)
                {
                    if (trans == null) continue;
                    if (((1 << trans.gameObject.layer) & scanLayers) == 0) continue;
                    if (!OctreeNode.BoundsContainsInclusive(zoneBounds, trans.position)) continue;
                    
                    gos.Add(trans.gameObject);

                    OctreeElement elem = new OctreeElement(trans, objectBoundRadius);
                    elements.Add(elem);
                    tempRoot.Insert(elem);
                }
                break;
            case ScanMode.AreaColliderSearch:
                // 使用 OverlapBox 搜索区域内带 Collider 的物体
                Collider[] colliders = Physics.OverlapBox(ZoneCenter, ZoneSize / 2f, Quaternion.identity, scanLayers);
                foreach (var col in colliders)
                {
                    gos.Add(col.gameObject);
                    
                    OctreeElement elem = new OctreeElement(col.transform, objectBoundRadius);
                    elements.Add(elem);
                    tempRoot.Insert(elem);
                }
                break;
        }

        // 收集非空节点
        List<OctreeNode> nonEmptyNodes = new List<OctreeNode>();
        tempRoot.CollectNonEmptyNodes(nonEmptyNodes);

        // 填充 zoneDataList
        foreach (var node in nonEmptyNodes)
        {
            ZoneDisplayData data = new ZoneDisplayData();
            data.center = node.Bounds.center;
            data.size = node.Bounds.size;
            data.objects = new List<GameObject>();
            foreach (var elem in node.Objects)
            {
                if (elem.Transform != null) data.objects.Add(elem.Transform.gameObject);
            }
            zoneDataList.Add(data);
        }
    }

    public void StartBake()
    {
        EditorCoroutineUtility.StartCoroutine(OnObjectsDetectedOutZone(gos), this);
        
        //为每个物体添加数据控制脚本
    }

    public void CancelBake()
    {
        EditorCoroutineUtility.StartCoroutine(OnObjectsDetectedInZone(gos), this);
    }

    // 编辑器下绘制辅助线框
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireCube(ZoneCenter, ZoneSize);

        // 如果在运行且树已创建，绘制细分后的节点
        if (rootNode != null)
        {
            Gizmos.color = Color.green;
            rootNode.DrawGizmos();
        }

        if (zoneDataList != null)
        {
            Gizmos.color = Color.yellow;
            foreach (var zone in zoneDataList)
            {
                if (zone.showGizmo)
                {
                    Gizmos.DrawWireCube(zone.center, zone.size);
                }
            }
        }
    }
}
