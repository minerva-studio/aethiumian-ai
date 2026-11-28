using UnityEditor;
using UnityEngine;

namespace Aethiumian.AI.Editor
{
    /// <summary>
    /// Minimal AI component inspector with direct field-level drawing rules.
    /// </summary>
    [CustomEditor(typeof(AI))]
    internal sealed class AIComponentEditor : UnityEditor.Editor
    {
        private readonly BehaviourTreeEditor behaviourTreeEditor = new();

        public override void OnInspectorGUI()
        {
            AI ai = (AI)target;
            serializedObject.Update();

            SerializedProperty iterator = serializedObject.GetIterator();
            bool enterChildren = true;
            while (iterator.NextVisible(enterChildren))
            {
                enterChildren = false;
                DrawProperty(iterator);
            }

            serializedObject.ApplyModifiedProperties();
            behaviourTreeEditor.DrawRuntimeTree(ai);
            if (Application.isPlaying)
            {
                EditorGUILayout.Space();
                ai.SingleNodeStepPerTick = EditorGUILayout.Toggle(
                    new GUIContent("Single Step Per Tick",
                        "Limit each behaviour-tree call stack to one node step per rendered frame."),
                    ai.SingleNodeStepPerTick);
            }
        }

        private static void DrawProperty(SerializedProperty property)
        {
            if (Application.isPlaying && property.name == nameof(AI.autoRestart))
            {
                return;
            }

            bool readOnly = property.propertyPath == "m_Script";
            using (new EditorGUI.DisabledScope(readOnly))
            {
                EditorGUILayout.PropertyField(property, includeChildren: true);
            }
        }
    }
}
