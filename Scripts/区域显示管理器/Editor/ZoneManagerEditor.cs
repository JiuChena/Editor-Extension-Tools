using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(ZoneManager))]
public class ZoneManagerEditor : Editor
{
    private List<bool> foldoutStates = new List<bool>();

    public override void OnInspectorGUI()
    {
        ZoneManager manager = (ZoneManager)target;
        serializedObject.Update();

        // 绘制脚本引用栏
        GUI.enabled = false;
        EditorGUILayout.ObjectField("Script", MonoScript.FromMonoBehaviour(manager), typeof(ZoneManager), false);
        GUI.enabled = true;
        EditorGUILayout.Space(5);

        // 1. 手动绘制各个字段（替代 DrawDefaultInspector）
        EditorGUILayout.PropertyField(serializedObject.FindProperty("ZoneCenter"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("ZoneSize"));

        EditorGUILayout.Space(4);
        EditorGUILayout.PropertyField(serializedObject.FindProperty("MaxObjectsPerNode"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("MinNodeSize"));

        EditorGUILayout.Space(4);
        EditorGUILayout.PropertyField(serializedObject.FindProperty("RebuildInterval"));

        EditorGUILayout.Space(4);
        EditorGUILayout.PropertyField(serializedObject.FindProperty("detectionInterval"), new GUIContent("检测间隔"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("detectionLayers"), new GUIContent("检测目标层级"));

        EditorGUILayout.Space(4);

        // 搜索模式选择
        SerializedProperty scanModeProp = serializedObject.FindProperty("scanMode");

        // 根据搜索模式条件显示不同字段
        if ((ScanMode)scanModeProp.enumValueIndex == ScanMode.ListGlobalSearch)
        {
            EditorGUILayout.PropertyField(serializedObject.FindProperty("globalSearchTargets"), new GUIContent("目标物体列表"), true);
        }
        else
        {
            EditorGUILayout.PropertyField(serializedObject.FindProperty("scanLayers"), new GUIContent("扫描层级"));
        }

        EditorGUILayout.PropertyField(serializedObject.FindProperty("objectBoundRadius"));

        serializedObject.ApplyModifiedProperties();

        EditorGUILayout.Space(10);

        // 2. 扫描按钮
        GUIStyle buttonStyle = new GUIStyle(GUI.skin.button)
        {
            fontSize = 14,
            fontStyle = FontStyle.Bold
        };
        if (GUILayout.Button("Sreach Area", buttonStyle, GUILayout.Height(30)))
        {
            manager.ScanAndPartition();
            EditorUtility.SetDirty(target);
        }
        
        if (GUILayout.Button("Start Bake", buttonStyle, GUILayout.Height(30)))
        {
            manager.StartBake();
            EditorUtility.SetDirty(target);
        }
        
        if (GUILayout.Button("Cancel Bake", buttonStyle, GUILayout.Height(30)))
        {
            manager.CancelBake();
            EditorUtility.SetDirty(target);
        }

        EditorGUILayout.Space(6);

        // 3. 统计信息
        int totalZones = manager.zoneDataList != null ? manager.zoneDataList.Count : 0;
        int totalObjects = 0;
        if (manager.zoneDataList != null)
        {
            foreach (var zone in manager.zoneDataList)
            {
                if (zone.objects != null)
                    totalObjects += zone.objects.Count;
            }
        }

        if (totalZones > 0)
        {
            EditorGUILayout.HelpBox($"共 {totalZones} 个分区，{totalObjects} 个物体", MessageType.Info);
        }
        else
        {
            EditorGUILayout.HelpBox("请点击上方按钮扫描区域物体", MessageType.Warning);
        }

        EditorGUILayout.Space(6);

        // 4. 分区列表
        if (manager.zoneDataList == null || manager.zoneDataList.Count == 0)
            return;

        // 同步 foldout 状态列表长度
        while (foldoutStates.Count < manager.zoneDataList.Count)
            foldoutStates.Add(false);
        while (foldoutStates.Count > manager.zoneDataList.Count)
            foldoutStates.RemoveAt(foldoutStates.Count - 1);

        for (int i = 0; i < manager.zoneDataList.Count; i++)
        {
            ZoneDisplayData zone = manager.zoneDataList[i];
            int objCount = zone.objects != null ? zone.objects.Count : 0;

            EditorGUILayout.Space(4);

            // Foldout 标题
            foldoutStates[i] = EditorGUILayout.Foldout(
                foldoutStates[i],
                $"区域 #{i + 1}（{objCount} 个物体）",
                true
            );

            if (foldoutStates[i])
            {
                EditorGUI.indentLevel++;

                // 中心点（只读）
                GUI.enabled = false;
                EditorGUILayout.Vector3Field("中心点", zone.center);
                EditorGUILayout.Vector3Field("尺寸", zone.size);
                GUI.enabled = true;

                // showGizmo 开关
                bool newShowGizmo = EditorGUILayout.Toggle("显示区域范围", zone.showGizmo);
                if (newShowGizmo != zone.showGizmo)
                {
                    zone.showGizmo = newShowGizmo;
                    SceneView.RepaintAll();
                    EditorUtility.SetDirty(target);
                }

                // 物体列表
                if (zone.objects != null && zone.objects.Count > 0)
                {
                    EditorGUI.indentLevel++;
                    for (int j = 0; j < zone.objects.Count; j++)
                    {
                        GUI.enabled = false;
                        EditorGUILayout.ObjectField(
                            $"物体 {j + 1}",
                            zone.objects[j],
                            typeof(GameObject),
                            true
                        );
                        GUI.enabled = true;
                    }
                    EditorGUI.indentLevel--;
                }

                EditorGUI.indentLevel--;
            }

            // 分隔线
            EditorGUILayout.Space(2);
            Rect lineRect = EditorGUILayout.GetControlRect(false, 1f);
            EditorGUI.DrawRect(lineRect, new Color(0.5f, 0.5f, 0.5f, 0.4f));
        }
    }
}
