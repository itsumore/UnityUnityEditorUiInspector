using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Codex.UnityEditorUiInspector
{
    public sealed class EditorUiInspectorWindow : EditorWindow
    {
        private Vector2 scroll;
        private EditorUiScanResult lastResult;

        [MenuItem("Window/Analysis/Editor UI Inspector", false, 20003)]
        public static void Open()
        {
            var window = GetWindow<EditorUiInspectorWindow>();
            window.titleContent = new GUIContent("Editor UI Inspector");
            window.minSize = new Vector2(560f, 320f);
            window.Show();
        }

        private void OnEnable()
        {
            EditorApplication.update -= RepaintWhileScanning;
            EditorApplication.update += RepaintWhileScanning;
        }

        private void OnDisable()
        {
            EditorApplication.update -= RepaintWhileScanning;
        }

        private void RepaintWhileScanning()
        {
            if (EditorUiScanner.IsRunning)
                Repaint();
        }

        private void OnGUI()
        {
            EditorGUILayout.LabelField("Passive inspection of visible Editor plugin UI", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("The scanner does not open plugin windows, switch dock tabs, invoke plugin methods, or export text input values.", MessageType.Info);
            using (new EditorGUI.DisabledScope(EditorUiScanner.IsRunning))
            {
                if (GUILayout.Button("Scan Visible Editor Windows", GUILayout.Height(28f)))
                {
                    EditorUiScanner.Start(result =>
                    {
                        lastResult = result;
                        Repaint();
                    });
                }
            }

            if (EditorUiScanner.IsRunning)
                EditorGUILayout.LabelField("Scanning...", EditorStyles.miniLabel);
            if (lastResult == null)
                return;

            EditorGUILayout.LabelField(string.Format("{0} windows, {1} visible, {2} controls", lastResult.windowCount, lastResult.visibleWindowCount, lastResult.controlCount), EditorStyles.boldLabel);
            EditorGUILayout.LabelField("Artifact", lastResult.artifactPath ?? string.Empty);
            scroll = EditorGUILayout.BeginScrollView(scroll);
            foreach (var window in lastResult.windows ?? new EditorUiWindowSnapshot[0])
            {
                EditorGUILayout.LabelField(string.Format("{0} [{1}]", window.title, window.assembly), EditorStyles.boldLabel);
                foreach (var control in window.controls ?? new EditorUiControl[0])
                {
                    var source = string.IsNullOrEmpty(control.sourceMethod) ? string.Empty : " @ " + control.sourceMethod;
                    EditorGUILayout.LabelField(string.Format("{0} {1}: {2}{3}", control.kind, control.source, control.text ?? control.name ?? "", source));
                }
            }
            EditorGUILayout.EndScrollView();
        }
    }
}
