// Editor utility: prevent null objects in selection/inspector from breaking the Editor.

#if UNITY_EDITOR
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class SelectionNullGuard
{
    private static double _nextCheck;

    static SelectionNullGuard()
    {
        EditorApplication.delayCall += CleanupSelection;
        Selection.selectionChanged  += CleanupSelection;
        EditorApplication.update    += PeriodicCleanup;
    }

    private static void PeriodicCleanup()
    {
        if (EditorApplication.timeSinceStartup < _nextCheck) return;
        _nextCheck = EditorApplication.timeSinceStartup + 1.0;

        CleanupSelection();
        CleanupInspectorTracker();
    }

    private static void CleanupSelection()
    {
        var objects = Selection.objects;
        if (objects == null || objects.Length == 0) return;
        if (!objects.Any(o => o == null)) return;

        Selection.objects = objects.Where(o => o != null).ToArray();
        Debug.LogWarning("[Editor] Cleared null objects from selection. If this repeats, check for deleted assets or locked Inspectors.");
    }

    private static void CleanupInspectorTracker()
    {
        var tracker = ActiveEditorTracker.sharedTracker;
        if (tracker == null) return;

        var editors = tracker.activeEditors;
        if (editors == null || editors.Length == 0) return;
        if (!editors.Any(e => e == null || e.target == null)) return;

        tracker.isLocked = false;
        var method = typeof(ActiveEditorTracker).GetMethod("ForceRebuild",
                                                           BindingFlags.Instance | BindingFlags.Public |
                                                           BindingFlags.NonPublic);
        method?.Invoke(tracker, null);
    }
}
#endif
