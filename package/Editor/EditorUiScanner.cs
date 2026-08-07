using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace Codex.UnityEditorUiInspector
{
    public static class EditorUiScanner
    {
        private const double PerWindowRepaintSeconds = 0.4d;
        private const double TimeoutSeconds = 60d;
        private static Action<EditorUiScanResult> completion;
        private static List<EditorWindow> windows;
        private static readonly List<EditorUiWindowSnapshot> snapshots = new List<EditorUiWindowSnapshot>();
        private static EditorWindow currentWindow;
        private static EditorUiWindowSnapshot currentSnapshot;
        private static int currentIndex;
        private static double startedAt;
        private static double debuggerStartedAt;
        private static bool waitingForRepaint;

        public static bool IsRunning { get; private set; }

        public static void Start(Action<EditorUiScanResult> onComplete)
        {
            if (IsRunning)
                throw new InvalidOperationException("An Editor UI scan is already running.");

            completion = onComplete;
            snapshots.Clear();
            windows = Resources.FindObjectsOfTypeAll<EditorWindow>()
                .Where(window => window != null && window.GetType() != typeof(EditorUiInspectorWindow) && GetParentView(window) != null)
                .GroupBy(window => window.GetInstanceID())
                .Select(group => group.First())
                .OrderBy(window => window.titleContent?.text, StringComparer.Ordinal)
                .ThenBy(window => window.GetType().FullName, StringComparer.Ordinal)
                .ToList();
            currentIndex = 0;
            currentWindow = null;
            currentSnapshot = null;
            waitingForRepaint = false;
            startedAt = EditorApplication.timeSinceStartup;
            IsRunning = true;
            EditorApplication.update -= Tick;
            EditorApplication.update += Tick;
        }

        private static void Tick()
        {
            try
            {
                if (EditorApplication.timeSinceStartup - startedAt > TimeoutSeconds)
                    throw new TimeoutException("Timed out while scanning visible Editor windows.");
                if (waitingForRepaint)
                {
                    if (EditorApplication.timeSinceStartup - debuggerStartedAt < PerWindowRepaintSeconds)
                    {
                        currentWindow?.Repaint();
                        return;
                    }
                    try
                    {
                        currentSnapshot.imguiDrawInstructions = EditorUiCapture.CaptureImguiInstructions(currentWindow.position);
                        currentSnapshot.imguiDrawInstructionCount = currentSnapshot.imguiDrawInstructions.Length;
                        currentSnapshot.controls = BuildControlIndex(currentSnapshot);
                        currentSnapshot.controlCount = currentSnapshot.controls.Length;
                        currentSnapshot.imguiCaptureStatus = "captured";
                    }
                    catch (Exception exception)
                    {
                        currentSnapshot.imguiCaptureStatus = "failed: " + Limit(Unwrap(exception).Message, 600);
                    }
                    finally
                    {
                        EditorUiCapture.StopImguiDebugger();
                    }
                    snapshots.Add(currentSnapshot);
                    currentIndex++;
                    currentWindow = null;
                    currentSnapshot = null;
                    waitingForRepaint = false;
                    return;
                }
                if (currentIndex >= windows.Count)
                {
                    Complete();
                    return;
                }
                BeginWindow(windows[currentIndex]);
            }
            catch (Exception exception)
            {
                try { EditorUiCapture.StopImguiDebugger(); } catch { }
                Complete(CreateFailure(Unwrap(exception).ToString()));
            }
        }

        private static void BeginWindow(EditorWindow window)
        {
            currentWindow = window;
            var elements = EditorUiCapture.CaptureUiToolkit(window);
            currentSnapshot = new EditorUiWindowSnapshot
            {
                instanceId = window.GetInstanceID(),
                windowType = window.GetType().FullName,
                assembly = window.GetType().Assembly.GetName().Name,
                title = window.titleContent?.text,
                focused = EditorWindow.focusedWindow == window,
                visible = IsActualView(window),
                windowRect = new EditorUiRect { x = window.position.x, y = window.position.y, width = window.position.width, height = window.position.height },
                uiToolkitElements = elements,
                uiToolkitElementCount = elements.Length,
                visibleUiToolkitElementCount = elements.Count(element => element.displayed),
                imguiDrawInstructions = Array.Empty<EditorUiDrawInstruction>(),
                controls = BuildControlIndex(new EditorUiWindowSnapshot { uiToolkitElements = elements })
            };
            currentSnapshot.controlCount = currentSnapshot.controls.Length;

            if (!currentSnapshot.visible)
            {
                currentSnapshot.imguiCaptureStatus = "skipped-hidden-dock-tab";
                snapshots.Add(currentSnapshot);
                currentIndex++;
                currentWindow = null;
                currentSnapshot = null;
                return;
            }
            if (!EditorUiCapture.TryStartImguiDebugger(window))
            {
                currentSnapshot.imguiCaptureStatus = "debugger-unavailable";
                snapshots.Add(currentSnapshot);
                currentIndex++;
                currentWindow = null;
                currentSnapshot = null;
                return;
            }
            debuggerStartedAt = EditorApplication.timeSinceStartup;
            waitingForRepaint = true;
            window.Repaint();
        }

        private static EditorUiControl[] BuildControlIndex(EditorUiWindowSnapshot window)
        {
            var output = new List<EditorUiControl>();
            if (window.uiToolkitElements != null)
                foreach (var element in window.uiToolkitElements.Where(element => element.displayed && !string.IsNullOrEmpty(element.interactionKind)))
                    output.Add(new EditorUiControl
                    {
                        source = "UIToolkit", kind = element.interactionKind, selector = element.path,
                        name = element.name, text = element.text, enabled = element.enabled, enabledKnown = true,
                        localRect = element.panelRect, screenRect = element.screenRect
                    });

            var occurrences = new Dictionary<string, int>(StringComparer.Ordinal);
            if (window.imguiDrawInstructions != null)
                foreach (var instruction in window.imguiDrawInstructions.Where(instruction => !string.IsNullOrEmpty(instruction.interactionKind)))
                {
                    var pluginFrame = instruction.stack.FirstOrDefault(frame => !string.IsNullOrEmpty(frame.sourceFile)) ??
                                      instruction.stack.FirstOrDefault(frame => !string.IsNullOrEmpty(frame.moduleName) && !frame.moduleName.StartsWith("Unity", StringComparison.Ordinal));
                    if (pluginFrame == null && instruction.style != null && instruction.style.StartsWith("WinBtn", StringComparison.Ordinal))
                        continue;
                    var selector = string.Join("|", new[] { pluginFrame?.moduleName ?? window.assembly, pluginFrame?.methodName ?? "unknown", instruction.interactionKind, instruction.text ?? instruction.label ?? string.Empty });
                    occurrences.TryGetValue(selector, out var occurrence);
                    occurrences[selector] = occurrence + 1;
                    output.Add(new EditorUiControl
                    {
                        source = "IMGUI", kind = instruction.interactionKind, selector = selector + "|" + occurrence,
                        text = instruction.text, enabledKnown = false, localRect = instruction.rect, screenRect = instruction.screenRect,
                        sourceAssembly = pluginFrame?.moduleName, sourceMethod = pluginFrame?.methodName,
                        sourceFile = pluginFrame?.sourceFile, sourceLine = pluginFrame?.lineNumber ?? 0
                    });
                }
            return output.ToArray();
        }

        private static object GetParentView(EditorWindow window)
        {
            return typeof(EditorWindow).GetField("m_Parent", BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(window);
        }

        private static bool IsActualView(EditorWindow window)
        {
            var parent = GetParentView(window);
            if (parent == null) return false;
            var type = parent.GetType();
            while (type != null)
            {
                var property = type.GetProperty("actualView", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
                if (property != null) return ReferenceEquals(property.GetValue(parent), window);
                type = type.BaseType;
            }
            return true;
        }

        private static void Complete(EditorUiScanResult result = null)
        {
            EditorApplication.update -= Tick;
            if (result == null)
            {
                result = new EditorUiScanResult
                {
                    capturedUtc = DateTime.UtcNow.ToString("O"), unityVersion = Application.unityVersion,
                    projectPath = Directory.GetParent(Application.dataPath).FullName, windowCount = snapshots.Count,
                    visibleWindowCount = snapshots.Count(window => window.visible), controlCount = snapshots.Sum(window => window.controlCount),
                    notes = new[] { "No plugin window was opened and no dock tab was switched.", "Input values are redacted.", "IMGUI types are inferred from draw-call stack frames." },
                    windows = snapshots.ToArray()
                };
                var path = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Library", "EditorUiInspector", "latest-scan.json");
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllText(path, JsonUtility.ToJson(result, true) + Environment.NewLine);
                result.artifactPath = path;
            }
            var callback = completion;
            completion = null;
            windows = null;
            snapshots.Clear();
            currentWindow = null;
            currentSnapshot = null;
            waitingForRepaint = false;
            IsRunning = false;
            callback?.Invoke(result);
        }

        private static EditorUiScanResult CreateFailure(string error)
        {
            return new EditorUiScanResult { capturedUtc = DateTime.UtcNow.ToString("O"), unityVersion = Application.unityVersion, projectPath = Directory.GetParent(Application.dataPath).FullName, notes = new[] { Limit(error, 4000) }, windows = Array.Empty<EditorUiWindowSnapshot>() };
        }

        private static Exception Unwrap(Exception exception)
        {
            return exception is TargetInvocationException && exception.InnerException != null ? exception.InnerException : exception;
        }

        private static string Limit(string value, int maximum)
        {
            if (string.IsNullOrEmpty(value) || value.Length <= maximum) return value;
            return value.Substring(0, maximum) + "...<truncated>";
        }
    }
}
