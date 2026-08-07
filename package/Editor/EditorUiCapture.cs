using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Codex.UnityEditorUiInspector
{
    internal static class EditorUiCapture
    {
        private const int MaximumElements = 4000;
        private const int MaximumStackFrames = 12;

        internal static bool TryStartImguiDebugger(EditorWindow window)
        {
            var helperType = typeof(EditorWindow).Assembly.GetType("UnityEditor.GUIViewDebuggerHelper", false);
            var parentField = typeof(EditorWindow).GetField("m_Parent", BindingFlags.Instance | BindingFlags.NonPublic);
            var view = parentField?.GetValue(window);
            var method = helperType?.GetMethod("DebugWindow", BindingFlags.Static | BindingFlags.NonPublic);
            if (view == null || method == null)
                return false;
            method.Invoke(null, new[] { view });
            return true;
        }

        internal static void StopImguiDebugger()
        {
            var helperType = typeof(EditorWindow).Assembly.GetType("UnityEditor.GUIViewDebuggerHelper", false);
            helperType?.GetMethod("StopDebugging", BindingFlags.Static | BindingFlags.NonPublic)?.Invoke(null, null);
        }

        internal static EditorUiElement[] CaptureUiToolkit(EditorWindow window)
        {
            if (window == null || window.rootVisualElement == null)
                return Array.Empty<EditorUiElement>();
            var output = new List<EditorUiElement>();
            CaptureElement(window, window.rootVisualElement, null, true, output);
            return output.ToArray();
        }

        internal static EditorUiDrawInstruction[] CaptureImguiInstructions(Rect windowRect)
        {
            var assembly = typeof(EditorWindow).Assembly;
            var helperType = assembly.GetType("UnityEditor.GUIViewDebuggerHelper", true);
            var instructionType = assembly.GetType("UnityEditor.IMGUIDrawInstruction", true);
            var listType = typeof(List<>).MakeGenericType(instructionType);
            var instructions = (IList)Activator.CreateInstance(listType);
            var method = helperType.GetMethod("GetDrawInstructions", BindingFlags.Static | BindingFlags.NonPublic);
            var arguments = method.GetParameters().Length == 1
                ? new object[] { instructions }
                : new object[] { instructions, true };
            method.Invoke(null, arguments);

            var output = new List<EditorUiDrawInstruction>(instructions.Count);
            foreach (var instruction in instructions)
            {
                var rect = (Rect)GetField(instruction, "rect");
                var visibleRect = (Rect)GetField(instruction, "visibleRect");
                var style = GetField(instruction, "usedGUIStyle") as GUIStyle;
                var content = GetField(instruction, "usedGUIContent") as GUIContent;
                var label = GetField(instruction, "label") as string;
                var stack = GetField(instruction, "stackframes") as IEnumerable;
                var styleName = style?.name;
                var text = content?.text;
                if (!string.IsNullOrEmpty(styleName) &&
                    (styleName.IndexOf("textfield", StringComparison.OrdinalIgnoreCase) >= 0 ||
                     styleName.IndexOf("password", StringComparison.OrdinalIgnoreCase) >= 0))
                    text = "<redacted-field-value>";

                output.Add(new EditorUiDrawInstruction
                {
                    text = Limit(text, 1200),
                    tooltip = Limit(content?.tooltip, 600),
                    imageName = content?.image?.name,
                    label = Limit(label, 600),
                    style = styleName,
                    interactionKind = ClassifyImguiInstruction(styleName, stack),
                    rect = SnapshotRect(rect),
                    visibleRect = SnapshotRect(visibleRect),
                    screenRect = SnapshotRect(new Rect(windowRect.x + rect.x, windowRect.y + rect.y,
                        rect.width, rect.height)),
                    stack = CaptureStack(stack)
                });
            }
            return output.ToArray();
        }

        private static void CaptureElement(EditorWindow window, VisualElement element, string parentPath,
            bool parentDisplayed, ICollection<EditorUiElement> output)
        {
            if (output.Count >= MaximumElements)
                return;

            var index = element.parent == null ? 0 : element.parent.IndexOf(element);
            var segment = index + ":" + element.GetType().Name +
                          (string.IsNullOrEmpty(element.name) ? string.Empty : "#" + element.name);
            var path = string.IsNullOrEmpty(parentPath) ? segment : parentPath + "/" + segment;
            var displayed = parentDisplayed && element.resolvedStyle.display != DisplayStyle.None &&
                            element.resolvedStyle.visibility == Visibility.Visible &&
                            element.resolvedStyle.opacity > 0f;
            var worldBound = element.worldBound;
            var screenRect = new Rect(window.position.x + worldBound.x, window.position.y + worldBound.y,
                worldBound.width, worldBound.height);

            output.Add(new EditorUiElement
            {
                path = path,
                type = element.GetType().FullName,
                name = element.name,
                text = element is TextElement textElement ? Limit(textElement.text, 1200) : null,
                tooltip = Limit(element.tooltip, 600),
                classes = element.GetClasses().ToArray(),
                enabled = element.enabledInHierarchy,
                displayed = displayed,
                interactive = element is Button || element is Toggle ||
                              element.GetType().Name.IndexOf("Field", StringComparison.OrdinalIgnoreCase) >= 0,
                interactionKind = ClassifyUiToolkitElement(element),
                panelRect = SnapshotRect(worldBound),
                screenRect = SnapshotRect(screenRect)
            });

            foreach (var child in element.Children())
                CaptureElement(window, child, path, displayed, output);
        }

        private static EditorUiStackFrame[] CaptureStack(IEnumerable stack)
        {
            if (stack == null)
                return Array.Empty<EditorUiStackFrame>();
            var output = new List<EditorUiStackFrame>();
            foreach (var frame in stack)
            {
                var methodName = GetField(frame, "methodName") as string;
                var sourceFile = GetField(frame, "sourceFile") as string;
                var moduleName = GetField(frame, "moduleName") as string;
                var interactionFrame = !string.IsNullOrEmpty(methodName) &&
                    (methodName.IndexOf("Button", StringComparison.OrdinalIgnoreCase) >= 0 ||
                     methodName.IndexOf("Toggle", StringComparison.OrdinalIgnoreCase) >= 0 ||
                     methodName.IndexOf("TextField", StringComparison.OrdinalIgnoreCase) >= 0 ||
                     methodName.IndexOf("Slider", StringComparison.OrdinalIgnoreCase) >= 0 ||
                     methodName.IndexOf("Scroller", StringComparison.OrdinalIgnoreCase) >= 0);
                var pluginFrame = !string.IsNullOrEmpty(sourceFile) ||
                    (!string.IsNullOrEmpty(moduleName) && !moduleName.StartsWith("UnityEngine", StringComparison.Ordinal) &&
                     !moduleName.StartsWith("UnityEditor", StringComparison.Ordinal) &&
                     !moduleName.StartsWith("System", StringComparison.Ordinal) && moduleName != "mscorlib");
                if (!interactionFrame && !pluginFrame)
                    continue;
                if (output.Count >= MaximumStackFrames)
                    break;
                output.Add(new EditorUiStackFrame
                {
                    sourceFile = sourceFile,
                    methodName = methodName,
                    signature = GetField(frame, "signature") as string,
                    moduleName = moduleName,
                    lineNumber = Convert.ToInt32(GetField(frame, "lineNumber"))
                });
            }
            return output.ToArray();
        }

        private static string ClassifyUiToolkitElement(VisualElement element)
        {
            if (element is Button) return "Button";
            if (element is Toggle) return "Toggle";
            var typeName = element.GetType().Name;
            if (typeName.IndexOf("TextField", StringComparison.OrdinalIgnoreCase) >= 0) return "TextInput";
            if (typeName.IndexOf("Popup", StringComparison.OrdinalIgnoreCase) >= 0 ||
                typeName.IndexOf("Dropdown", StringComparison.OrdinalIgnoreCase) >= 0) return "Choice";
            if (typeName.IndexOf("Slider", StringComparison.OrdinalIgnoreCase) >= 0) return "Slider";
            if (typeName.IndexOf("Foldout", StringComparison.OrdinalIgnoreCase) >= 0) return "Foldout";
            if (typeName.IndexOf("ScrollView", StringComparison.OrdinalIgnoreCase) >= 0) return "ScrollView";
            return null;
        }

        private static string ClassifyImguiInstruction(string styleName, IEnumerable stack)
        {
            if (!string.IsNullOrEmpty(styleName) && styleName.IndexOf("label", StringComparison.OrdinalIgnoreCase) >= 0)
                return null;
            var methods = new List<string>();
            if (stack != null)
                foreach (var frame in stack)
                    methods.Add(GetField(frame, "methodName") as string ?? string.Empty);
            if (methods.Any(name => name.IndexOf("DoButton", StringComparison.OrdinalIgnoreCase) >= 0)) return "Button";
            if (methods.Any(name => name.IndexOf("DoToggle", StringComparison.OrdinalIgnoreCase) >= 0)) return "Toggle";
            if (methods.Any(name => name.IndexOf("TextField", StringComparison.OrdinalIgnoreCase) >= 0)) return "TextInput";
            if (methods.Any(name => name.IndexOf("Slider", StringComparison.OrdinalIgnoreCase) >= 0)) return "Slider";
            if (methods.Any(name => name.IndexOf("Scroller", StringComparison.OrdinalIgnoreCase) >= 0)) return "Scrollbar";
            if (!string.IsNullOrEmpty(styleName) && styleName.IndexOf("button", StringComparison.OrdinalIgnoreCase) >= 0)
                return "ButtonLike";
            return null;
        }

        private static object GetField(object value, string name)
        {
            return value.GetType().GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                ?.GetValue(value);
        }

        private static EditorUiRect SnapshotRect(Rect rect)
        {
            return new EditorUiRect { x = Finite(rect.x), y = Finite(rect.y), width = Finite(rect.width), height = Finite(rect.height) };
        }

        private static float Finite(float value)
        {
            return float.IsNaN(value) || float.IsInfinity(value) ? 0f : value;
        }

        private static string Limit(string value, int maximum)
        {
            if (string.IsNullOrEmpty(value) || value.Length <= maximum)
                return value;
            return value.Substring(0, maximum) + "...<truncated>";
        }
    }
}
