using UnityEditor;
using UnityEngine;

namespace Shaminator.AlternativeInputSystem
{
    // Shows an input's channel settings directly, rather than inside a "Channel" foldout,
    // with the live values greyed out so they read as output.
    [CustomEditor(typeof(SerialInput), true)]
    public class SerialInputEditor : UnityEditor.Editor
    {
        public override bool RequiresConstantRepaint() => Application.isPlaying;   // smooth live values

        public override void OnInspectorGUI()
        {
            var input = (SerialInput)target;
            if (input.GetComponentInParent<ControlsManager>(true) == null)
            {
                EditorGUILayout.HelpBox("Not under a Manager: this input won't receive data.", MessageType.Warning);
                var manager = Object.FindAnyObjectByType<ControlsManager>();
                if (manager != null && GUILayout.Button($"Move under '{manager.name}'"))
                    Undo.SetTransformParent(input.transform, manager.transform, "Move Serial Input");
            }

            serializedObject.Update();
            var property = serializedObject.GetIterator();
            bool enterChildren = true;
            while (property.NextVisible(enterChildren))
            {
                enterChildren = false;
                if (property.propertyPath == "m_Script")
                {
                    using (new EditorGUI.DisabledScope(true)) EditorGUILayout.PropertyField(property);
                }
                else if (property.propertyPath == "channel")
                {
                    SerialEditorUtility.DrawChildren(property, null, "raw", "value");
                }
                else
                {
                    EditorGUILayout.PropertyField(property, true);
                }
            }
            serializedObject.ApplyModifiedProperties();
        }
    }
}
