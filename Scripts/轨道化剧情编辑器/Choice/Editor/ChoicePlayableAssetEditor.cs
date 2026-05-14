// ChoicePlayableAssetEditor.cs
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(ChoicePlayableAsset))]
public class ChoicePlayableAssetEditor : Editor
{
    // ChoicePlayableAsset 字段
    private SerializedProperty _branchJump;
    private SerializedProperty _choices;
    private SerializedProperty _choiceButtonPrefab;
    private SerializedProperty _choiceContainer;

    // choices 列表折叠状态
    private bool _choicesExpanded = true;

    private void OnEnable()
    {
        _branchJump          = serializedObject.FindProperty("branchJump");
        _choices             = serializedObject.FindProperty("choices");
        _choiceButtonPrefab  = serializedObject.FindProperty("choiceButtonPrefab");
        _choiceContainer     = serializedObject.FindProperty("choiceContainer");
    }

    public override void OnInspectorGUI()
    {
        serializedObject.Update();

        // --- 顶层字段分组（帮助框卡片） ---
        EditorGUILayout.BeginVertical(EditorStyles.helpBox);
        EditorGUILayout.PropertyField(_branchJump);
        EditorGUILayout.PropertyField(_choiceButtonPrefab);
        EditorGUILayout.PropertyField(_choiceContainer);
        EditorGUILayout.EndVertical();

        EditorGUILayout.Space(4);

        // --- Choices 列表 ---
        GUIStyle foldoutStyle = new GUIStyle(EditorStyles.foldout);
        foldoutStyle.fontStyle = FontStyle.Bold;
        _choicesExpanded = EditorGUILayout.Foldout(_choicesExpanded, $"Choices  [{_choices.arraySize}]", true, foldoutStyle);
        if (_choicesExpanded)
        {
            EditorGUILayout.Space(2);
            EditorGUI.indentLevel++;
            DrawChoicesList();
            EditorGUI.indentLevel--;
        }

        serializedObject.ApplyModifiedProperties();
    }

    private void DrawChoicesList()
    {
        bool showTargetGroups = _branchJump.boolValue;

        // 列表元素
        for (int i = 0; i < _choices.arraySize; i++)
        {
            SerializedProperty element = _choices.GetArrayElementAtIndex(i);
            DrawChoiceElement(element, i, showTargetGroups);
            if (i < _choices.arraySize - 1)
                EditorGUILayout.Space(4);
        }

        EditorGUILayout.Space(4);

        // 增删按钮行
        using (new EditorGUILayout.HorizontalScope())
        {
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("+", EditorStyles.miniButtonLeft, GUILayout.Width(24)))
            {
                _choices.InsertArrayElementAtIndex(_choices.arraySize);
            }
            using (new EditorGUI.DisabledScope(_choices.arraySize == 0))
            {
                if (GUILayout.Button("-", EditorStyles.miniButtonRight, GUILayout.Width(24)))
                {
                    _choices.DeleteArrayElementAtIndex(_choices.arraySize - 1);
                }
            }
        }
    }

    private void DrawChoiceElement(SerializedProperty element, int index, bool showTargetGroups)
    {
        SerializedProperty choiceText        = element.FindPropertyRelative("choiceText");
        SerializedProperty targetGroupNames  = element.FindPropertyRelative("targetGroupNames");
        SerializedProperty useCustomJumpTime = element.FindPropertyRelative("useCustomJumpTime");
        SerializedProperty jumpTime          = element.FindPropertyRelative("jumpTime");
        // targetGroupName ([HideInInspector]) 不绘制

        // 每个 Choice 用帮助框包裹，营造卡片感
        EditorGUILayout.BeginVertical(EditorStyles.helpBox);

        // 折叠标题（粗体）
        string label = string.IsNullOrEmpty(choiceText.stringValue)
            ? $"Choice {index}"
            : $"Choice {index}  \"{choiceText.stringValue}\"";

        GUIStyle foldoutStyle = new GUIStyle(EditorStyles.foldout);
        foldoutStyle.fontStyle = FontStyle.Bold;
        element.isExpanded = EditorGUILayout.Foldout(element.isExpanded, label, true, foldoutStyle);

        if (element.isExpanded)
        {
            EditorGUI.indentLevel++;

            EditorGUILayout.PropertyField(choiceText);

            // 仅在 branchJump == true 时显示 targetGroupNames
            if (showTargetGroups)
            {
                EditorGUILayout.PropertyField(targetGroupNames, true);
            }

            EditorGUILayout.PropertyField(useCustomJumpTime);

            // 仅在 useCustomJumpTime == true 时显示 jumpTime
            if (useCustomJumpTime.boolValue)
            {
                EditorGUILayout.PropertyField(jumpTime);
            }

            // 删除当前元素按钮（红色小按钮）
            EditorGUILayout.Space(2);
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.FlexibleSpace();
                Color prevColor = GUI.backgroundColor;
                GUI.backgroundColor = new Color(1f, 0.4f, 0.4f);
                if (GUILayout.Button("Remove", EditorStyles.miniButton, GUILayout.Width(60)))
                {
                    // 先清除引用型字段再删除，避免留下空元素
                    _choices.DeleteArrayElementAtIndex(index);
                }
                GUI.backgroundColor = prevColor;
            }

            EditorGUI.indentLevel--;
            EditorGUILayout.Space(2);
        }

        EditorGUILayout.EndVertical();
    }
}
