using System;

namespace Codex.UnityEditorUiInspector
{
    [Serializable]
    public sealed class EditorUiRect
    {
        public float x;
        public float y;
        public float width;
        public float height;
    }

    [Serializable]
    public sealed class EditorUiStackFrame
    {
        public string sourceFile;
        public string methodName;
        public string signature;
        public string moduleName;
        public int lineNumber;
    }

    [Serializable]
    public sealed class EditorUiElement
    {
        public string path;
        public string type;
        public string name;
        public string text;
        public string tooltip;
        public string[] classes;
        public bool enabled;
        public bool displayed;
        public bool interactive;
        public string interactionKind;
        public EditorUiRect panelRect;
        public EditorUiRect screenRect;
    }

    [Serializable]
    public sealed class EditorUiDrawInstruction
    {
        public string text;
        public string tooltip;
        public string imageName;
        public string label;
        public string style;
        public string interactionKind;
        public EditorUiRect rect;
        public EditorUiRect visibleRect;
        public EditorUiRect screenRect;
        public EditorUiStackFrame[] stack;
    }

    [Serializable]
    public sealed class EditorUiControl
    {
        public string source;
        public string kind;
        public string selector;
        public string name;
        public string text;
        public bool enabled;
        public bool enabledKnown;
        public EditorUiRect localRect;
        public EditorUiRect screenRect;
        public string sourceAssembly;
        public string sourceMethod;
        public string sourceFile;
        public int sourceLine;
    }

    [Serializable]
    public sealed class EditorUiWindowSnapshot
    {
        public int instanceId;
        public string windowType;
        public string assembly;
        public string title;
        public bool focused;
        public bool visible;
        public EditorUiRect windowRect;
        public int uiToolkitElementCount;
        public int visibleUiToolkitElementCount;
        public int imguiDrawInstructionCount;
        public int controlCount;
        public string imguiCaptureStatus;
        public EditorUiElement[] uiToolkitElements;
        public EditorUiDrawInstruction[] imguiDrawInstructions;
        public EditorUiControl[] controls;
    }

    [Serializable]
    public sealed class EditorUiScanResult
    {
        public string capturedUtc;
        public string unityVersion;
        public string projectPath;
        public string artifactPath;
        public int windowCount;
        public int visibleWindowCount;
        public int controlCount;
        public string[] notes;
        public EditorUiWindowSnapshot[] windows;
    }
}
