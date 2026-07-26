using UnityEditor;
using UnityEngine;

namespace DreamHotel.UnlockSystem.Editor
{
    [CustomEditor(typeof(UnlockPad))]
    public class UnlockPadEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Quick Actions", EditorStyles.boldLabel);

            UnlockPad pad = (UnlockPad)target;

            if (GUILayout.Button("Reset Cost"))
            {
                pad.ResetCost();
                EditorUtility.SetDirty(pad);
            }

            if (GUILayout.Button("Unlock Instantly"))
            {
                pad.UnlockInstantly();
                EditorUtility.SetDirty(pad);
            }
        }
    }
}
