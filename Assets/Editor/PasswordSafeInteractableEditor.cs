#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(PasswordSafeInteractable))]
public class PasswordSafeInteractableEditor : Editor
{
    private const float PreviewHeight = 280f;
    private const float PreviewPadding = 16f;
    private const float NodeHandleSize = 14f;

    private SerializedProperty puzzleNodesProperty;
    private SerializedProperty puzzleEdgesProperty;

    private void OnEnable()
    {
        puzzleNodesProperty = serializedObject.FindProperty("puzzleNodes");
        puzzleEdgesProperty = serializedObject.FindProperty("puzzleEdges");
    }

    public override void OnInspectorGUI()
    {
        serializedObject.Update();

        DrawPropertiesExcluding(serializedObject, "m_Script");

        EditorGUILayout.Space(8f);
        EditorGUILayout.LabelField("Puzzle Preview", EditorStyles.boldLabel);

        Rect previewRect = GUILayoutUtility.GetRect(GUIContent.none, GUIStyle.none, GUILayout.Height(PreviewHeight), GUILayout.ExpandWidth(true));
        DrawPreview(previewRect);
        HandleNodeDragging(previewRect);

        serializedObject.ApplyModifiedProperties();
    }

    private void DrawPreview(Rect rect)
    {
        EditorGUI.DrawRect(rect, new Color(0.13f, 0.15f, 0.19f, 1f));

        Rect graphRect = new Rect(
            rect.x + PreviewPadding,
            rect.y + PreviewPadding,
            rect.width - PreviewPadding * 2f,
            rect.height - PreviewPadding * 2f);

        EditorGUI.DrawRect(graphRect, new Color(0.18f, 0.21f, 0.27f, 1f));

        Handles.BeginGUI();

        for (int i = 0; i < puzzleEdgesProperty.arraySize; i++)
        {
            SerializedProperty edgeProperty = puzzleEdgesProperty.GetArrayElementAtIndex(i);
            int fromIndex = edgeProperty.FindPropertyRelative("from").intValue;
            int toIndex = edgeProperty.FindPropertyRelative("to").intValue;

            if (!IsValidNodeIndex(fromIndex) || !IsValidNodeIndex(toIndex))
            {
                continue;
            }

            Vector2 from = GetNodePosition(graphRect, fromIndex);
            Vector2 to = GetNodePosition(graphRect, toIndex);
            Handles.color = new Color(0.58f, 0.7f, 0.84f, 1f);
            Handles.DrawAAPolyLine(4f, from, to);
        }

        for (int i = 0; i < puzzleNodesProperty.arraySize; i++)
        {
            Vector2 nodePosition = GetNodePosition(graphRect, i);
            Rect nodeRect = new Rect(
                nodePosition.x - NodeHandleSize * 0.5f,
                nodePosition.y - NodeHandleSize * 0.5f,
                NodeHandleSize,
                NodeHandleSize);

            EditorGUI.DrawRect(nodeRect, new Color(0.98f, 0.84f, 0.38f, 1f));
            GUIStyle labelStyle = new GUIStyle(EditorStyles.boldLabel)
            {
                normal = { textColor = Color.white },
                alignment = TextAnchor.LowerCenter
            };
            GUI.Label(new Rect(nodeRect.x - 10f, nodeRect.y - 22f, nodeRect.width + 20f, 18f), i.ToString(), labelStyle);
        }

        Handles.EndGUI();
    }

    private void HandleNodeDragging(Rect rect)
    {
        Rect graphRect = new Rect(
            rect.x + PreviewPadding,
            rect.y + PreviewPadding,
            rect.width - PreviewPadding * 2f,
            rect.height - PreviewPadding * 2f);

        Event currentEvent = Event.current;
        if (currentEvent == null)
        {
            return;
        }

        if (currentEvent.type != EventType.MouseDown &&
            currentEvent.type != EventType.MouseDrag)
        {
            return;
        }

        if (currentEvent.button != 0)
        {
            return;
        }

        for (int i = 0; i < puzzleNodesProperty.arraySize; i++)
        {
            Vector2 nodePosition = GetNodePosition(graphRect, i);
            if (Vector2.Distance(currentEvent.mousePosition, nodePosition) > NodeHandleSize)
            {
                continue;
            }

            if (currentEvent.type == EventType.MouseDrag || currentEvent.type == EventType.MouseDown)
            {
                Vector2 normalizedPosition = new Vector2(
                    Mathf.InverseLerp(graphRect.x, graphRect.xMax, currentEvent.mousePosition.x),
                    Mathf.InverseLerp(graphRect.y, graphRect.yMax, currentEvent.mousePosition.y));
                normalizedPosition.x = Mathf.Clamp01(normalizedPosition.x);
                normalizedPosition.y = Mathf.Clamp01(normalizedPosition.y);

                SerializedProperty nodeProperty = puzzleNodesProperty.GetArrayElementAtIndex(i);
                nodeProperty.FindPropertyRelative("normalizedPosition").vector2Value = normalizedPosition;
                serializedObject.ApplyModifiedProperties();
                GUI.changed = true;
                currentEvent.Use();
            }

            break;
        }
    }

    private Vector2 GetNodePosition(Rect graphRect, int nodeIndex)
    {
        SerializedProperty nodeProperty = puzzleNodesProperty.GetArrayElementAtIndex(nodeIndex);
        Vector2 normalizedPosition = nodeProperty.FindPropertyRelative("normalizedPosition").vector2Value;
        return new Vector2(
            Mathf.Lerp(graphRect.x, graphRect.xMax, normalizedPosition.x),
            Mathf.Lerp(graphRect.y, graphRect.yMax, normalizedPosition.y));
    }

    private bool IsValidNodeIndex(int index)
    {
        return index >= 0 && index < puzzleNodesProperty.arraySize;
    }
}
#endif
