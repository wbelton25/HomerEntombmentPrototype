using UnityEditor;
using UnityEngine;

public class ResetAndRebuild : MonoBehaviour
{
    [MenuItem("Homer/Reset and Rebuild Scene")]
    static void ResetScene()
    {
        EditorPrefs.DeleteKey("HomerPrototypeSceneCreated");
        EditorPrefs.DeleteKey("HomerPrototypePrefabsCreated");
        Debug.Log("✅ Reset complete! Unity will rebuild prefabs and scene on next compile.");
        AssetDatabase.Refresh();
    }
}
