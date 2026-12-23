using UnityEditor;
using UnityEngine;

namespace Shaminator.AlternativeInputSystem
{
    [InitializeOnLoad]
    static class SerialHierarchyIcons
    {
        static SerialHierarchyIcons() => EditorApplication.hierarchyWindowItemByEntityIdOnGUI += OnItemGUI;

        static void OnItemGUI(EntityId instanceID, Rect row)
        {
            var go = EditorUtility.EntityIdToObject(instanceID) as GameObject;
            if (go == null) return;

            Component c = go.GetComponent<ControlsManager>();
            if (c == null) c = go.GetComponent<SerialInput>();
            if (c == null) return;

            EditorGUI.DrawRect(new Rect(row.xMax - 16, row.y, 16, 16), Color.red);
            // Reuses the icon assigned to the script in Step 1
            // Texture icon = EditorGUIUtility.ObjectContent(c, c.GetType()).image;
            // if (icon != null)
            //     GUI.DrawTexture(new Rect(row.xMax - 16, row.y, 16, 16), icon);   // right-hand end of the row
        }
    }
}
