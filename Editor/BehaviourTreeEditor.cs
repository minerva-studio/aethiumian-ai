using Aethiumian.AI.Nodes;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
namespace Aethiumian.AI.Editor
{
    [CustomPropertyDrawer(typeof(BehaviourTree))]
    public class BehaviourTreeEditor : PropertyDrawer
    {
        public const bool debug = false;

        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            AI aiComponent = property.serializedObject.targetObject as AI;
            BehaviourTree bt = aiComponent ? aiComponent.BehaviourTree : property.GetAIValue() as BehaviourTree;
            return GetTreeHeight(bt);
        }

        private static float GetTreeHeight(BehaviourTree bt)
        {
            if (bt == null) return 4 * EditorGUIUtility.singleLineHeight;

            int pCount = 0;
            pCount++;//header
            pCount++;//edit
            pCount++;//inspector
            pCount++;//initialized
            pCount++;//enable
            //pCount++;//breaks
            if (bt.IsRunning || debug)
            {
                pCount++;//paused
                if (bt.MainStack != null) pCount++;//sleep

                pCount++;//last stage
                pCount++;//current stage
                pCount++;//current stage time
                pCount++;//stack info
                if (bt.MainStack != null)
                {
                    pCount += bt.MainStack.Count;
                }
                pCount++;//ServiceStacks info
                if (bt.ServiceStacks != null)
                {
                    pCount += bt.ServiceStacks.Count;
                    if (bt.ServiceStacks.Count != 0)
                    {
                        pCount += bt.ServiceStacks.Sum(c => c.Value?.Count ?? 0);
                    }
                }
                pCount++;//ActiveStacks info
                if (bt.ActiveStacks != null)
                {
                    pCount += bt.ActiveStacks.Count;
                    if (bt.ActiveStacks.Count != 0)
                    {
                        pCount += bt.ActiveStacks.Sum(c => c.Key.Count);
                    }
                }
                pCount++;// pause/continue
            }
            else
            {
                pCount += 3;
            }
            return pCount * EditorGUIUtility.singleLineHeight;


        }

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            AI aiComponent = property.serializedObject.targetObject as AI;
            BehaviourTree bt = aiComponent ? aiComponent.BehaviourTree : property.GetAIValue() as BehaviourTree;
            BehaviourTreeData data = property.serializedObject.FindProperty(AI.DataFieldName)?.objectReferenceValue as BehaviourTreeData;
            using (new EditorGUI.PropertyScope(position, label, property))
                DrawTree(position, label, bt, data, aiComponent);
        }

        /// <summary>Draws the live tree without reading it from a serialized field on the AI component.</summary>
        internal void DrawRuntimeTree(AI ai)
        {
            BehaviourTree tree = ai.BehaviourTree;
            Rect position = EditorGUILayout.GetControlRect(false, GetTreeHeight(tree));
            DrawTree(position, new GUIContent("Behaviour Tree"), tree, ai.Data, ai);
        }

        private void DrawTree(Rect position, GUIContent label, BehaviourTree bt, BehaviourTreeData data, AI ai)
        {
            GUIContent label2;
            Rect singleRect = position;
            singleRect.height = EditorGUIUtility.singleLineHeight;

            //head
            EditorGUI.LabelField(singleRect, label);
            EditorGUI.indentLevel++;

            if (bt == null)
            {
                singleRect.y += EditorGUIUtility.singleLineHeight;
                EditorGUI.LabelField(singleRect, "Behaviour Tree not running");
                DrawButtons(data, ai, singleRect);
                EditorGUI.indentLevel--;
                return;
            }

            //initialize
            label = new GUIContent { text = nameof(bt.IsInitialized).ToTitleCase() };
            singleRect.y += EditorGUIUtility.singleLineHeight;
            using (new EditorGUI.DisabledScope(true))
            {
                EditorGUI.Toggle(singleRect, label, bt.IsInitialized);
            }

            //enabled
            label = new GUIContent { text = nameof(bt.IsRunning).ToTitleCase() };
            singleRect.y += EditorGUIUtility.singleLineHeight;

            using (new EditorGUI.DisabledScope(true))
            {
                EditorGUI.Toggle(singleRect, label, bt.IsRunning);
            }

            if (bt.IsRunning || debug)
            {
                //breaks
                label = new GUIContent { text = "Pause" };
                singleRect.y += EditorGUIUtility.singleLineHeight;
                if (bt.AIComponent != null)
                {
                    bool paused = EditorGUI.Toggle(singleRect, label, bt.AIComponent.IsPaused);
                    if (paused != bt.AIComponent.IsPaused)
                    {
                        if (paused) bt.AIComponent.Pause();
                        else bt.AIComponent.Resume();
                    }
                }

                //paused
                label = new GUIContent { text = nameof(bt.AIComponent.IsPaused).ToTitleCase() };
                singleRect.y += EditorGUIUtility.singleLineHeight;

                using (new EditorGUI.DisabledScope(true))
                {
                    EditorGUI.Toggle(singleRect, label, bt.AIComponent?.IsPaused == true);
                }

                //sleep
                if (bt.MainStack != null)
                {
                    singleRect.y += EditorGUIUtility.singleLineHeight;
                    using (new EditorGUI.DisabledScope(true))
                    {
                        EditorGUI.LabelField(singleRect, "State", bt.MainStack.State.ToString());
                    }
                }

                //Last stage
                label = new GUIContent { text = nameof(bt.LastExecutedNode).ToTitleCase() };
                label2 = new GUIContent { text = bt.LastExecutedNode?.name ?? "None" };
                singleRect.y += EditorGUIUtility.singleLineHeight;
                EditorGUI.LabelField(singleRect, label, label2);

                //current stage
                label = new GUIContent { text = nameof(bt.CurrentStage).ToTitleCase() };
                label2 = new GUIContent { text = bt.CurrentStage.Node?.name ?? "-" };
                singleRect.y += EditorGUIUtility.singleLineHeight;
                EditorGUI.LabelField(singleRect, label, label2);

                //current stage time
                label = new GUIContent { text = nameof(bt.CurrentStageDuration).ToTitleCase() };
                label2 = new GUIContent { text = bt.CurrentStageDuration.ToString() };
                singleRect.y += EditorGUIUtility.singleLineHeight;
                EditorGUI.LabelField(singleRect, label, label2);

                //stack
                singleRect = DrawMainStack(bt, singleRect);

                //service stack
                singleRect = DrawServiceStack(bt, singleRect);
                singleRect = DrawActiveStack(bt, singleRect);

            }
            else
            {
                //head 
                singleRect.y += EditorGUIUtility.singleLineHeight;
                if (bt.IsFaulted && !bt.IsInitialized)
                {
                    EditorGUI.LabelField(singleRect, "Status", "Initialization Failed");
                    singleRect.y += EditorGUIUtility.singleLineHeight;
                    var exception = bt.InitializationException;
                    EditorGUI.LabelField(singleRect, "Error", exception?.GetType().Name ?? "Unknown");
                    singleRect.y += EditorGUIUtility.singleLineHeight;
                    EditorGUI.LabelField(singleRect, "Message", exception?.Message ?? "No initialization error details available.");
                }
                else
                {
                    EditorGUI.LabelField(singleRect, "");
                    singleRect.y += EditorGUIUtility.singleLineHeight;
                    EditorGUI.LabelField(singleRect, "Behaviour Tree not running");
                    singleRect.y += EditorGUIUtility.singleLineHeight;
                    EditorGUI.LabelField(singleRect, "");
                }
            }
            DrawButtons(data, ai, singleRect);

            EditorGUI.indentLevel--;
        }

        private Rect DrawMainStack(BehaviourTree bt, Rect singleRect)
        {
            if (bt.MainStack != null)
            {
                var progressStack = bt.MainStack.Nodes;
                string name = "Progress Stack";
                singleRect = DrawStack(singleRect, progressStack, name);
            }

            return singleRect;
        }

        private Rect DrawServiceStack(BehaviourTree bt, Rect singleRect)
        {
            var label = new GUIContent { text = "Service" };
            var label2 = new GUIContent { text = bt.ServiceStacks?.Count.ToString() ?? "0" };

            singleRect.y += EditorGUIUtility.singleLineHeight;
            if (bt.ServiceStacks != null)
            {
                EditorGUI.LabelField(singleRect, label, label2);
                EditorGUI.indentLevel++;
                foreach (var item in bt.ServiceStacks)
                {
                    var progressStack = item.Value?.Nodes;
                    var name = item.Key.name ?? "Null";
                    singleRect = DrawStack(singleRect, progressStack, name);
                }
                EditorGUI.indentLevel--;
            }
            else
            {
                label2 = new GUIContent { text = "0" };
                EditorGUI.LabelField(singleRect, label, label2);
            }

            return singleRect;
        }

        private Rect DrawActiveStack(BehaviourTree bt, Rect singleRect)
        {
            var label = new GUIContent { text = "Active Stacks" };
            var label2 = new GUIContent { text = bt.ActiveStacks?.Count.ToString() ?? "0" };

            singleRect.y += EditorGUIUtility.singleLineHeight;
            if (bt.ActiveStacks != null)
            {
                EditorGUI.LabelField(singleRect, label, label2);
                EditorGUI.indentLevel++;
                foreach (var item in bt.ActiveStacks)
                {
                    var progressStack = item.Key.Nodes;
                    var metadata = item.Value;
                    var name = string.IsNullOrWhiteSpace(metadata.Label) ? metadata.Type.ToString() : $"{metadata.Type}: {metadata.Label}";
                    singleRect = DrawStack(singleRect, progressStack, name);
                }
                EditorGUI.indentLevel--;
            }
            else
            {
                label2 = new GUIContent { text = "0" };
                EditorGUI.LabelField(singleRect, label, label2);
            }

            return singleRect;
        }

        private static void DrawButtons(BehaviourTreeData data, AI ai, Rect singleRect)
        {
            //button
            GUIContent label;

            label = new GUIContent { text = "Open Editor" };
            singleRect.y += EditorGUIUtility.singleLineHeight;
            if (GUI.Button(singleRect, label))
            {
                AIEditorWindow.ShowWindow(data);
            }

            label = new GUIContent { text = "Open Inspector" };
            singleRect.y += EditorGUIUtility.singleLineHeight;
            if (GUI.Button(singleRect, label))
            {
                AIInspector.ShowWindow(ai);
            }

        }

        private Rect DrawStack(Rect singleRect, Stack<TreeNode> progressStack, string name)
        {
            singleRect.y += EditorGUIUtility.singleLineHeight;
            GUIContent label = new GUIContent { text = name.ToTitleCase() };
            GUIContent label2;
            if (progressStack != null)
            {
                label2 = new GUIContent { text = progressStack.Count.ToString() };
                EditorGUI.LabelField(singleRect, label, label2);

                EditorGUI.indentLevel++;
                foreach (var item in progressStack.Reverse())
                {
                    label = new GUIContent { text = item.name.ToTitleCase() };
                    singleRect.y += EditorGUIUtility.singleLineHeight;
                    EditorGUI.LabelField(singleRect, label);
                }
                EditorGUI.indentLevel--;
            }
            else
            {
                label2 = new GUIContent { text = "0" };
                EditorGUI.LabelField(singleRect, label, label2);
            }
            return singleRect;
        }
    }
}
