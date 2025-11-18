using UnityEditor;
using UnityEngine;

public class FixAudioListeners : MonoBehaviour
{
    [MenuItem("Homer/Fix Audio Listeners")]
    static void FixListeners()
    {
        // Find all audio listeners in the scene
        AudioListener[] listeners = FindObjectsByType<AudioListener>(FindObjectsSortMode.None);

        if (listeners.Length <= 1)
        {
            Debug.Log($"✅ Audio listeners OK ({listeners.Length} found)");
            return;
        }

        Debug.Log($"Found {listeners.Length} audio listeners. Keeping only the one on Player camera...");

        // Find the player's camera listener
        AudioListener playerListener = null;
        foreach (var listener in listeners)
        {
            if (listener.transform.parent != null &&
                listener.transform.parent.name == "Player")
            {
                playerListener = listener;
                break;
            }
        }

        // Remove all other listeners
        int removed = 0;
        foreach (var listener in listeners)
        {
            if (listener != playerListener)
            {
                DestroyImmediate(listener);
                removed++;
            }
        }

        Debug.Log($"✅ Removed {removed} extra audio listeners. Only Player camera listener remains.");
    }

    [InitializeOnLoadMethod]
    static void AutoFixOnLoad()
    {
        EditorApplication.delayCall += () =>
        {
            if (!Application.isPlaying)
            {
                AudioListener[] listeners = FindObjectsByType<AudioListener>(FindObjectsSortMode.None);
                if (listeners.Length > 1)
                {
                    Debug.LogWarning($"⚠️ Found {listeners.Length} audio listeners. Run 'Homer → Fix Audio Listeners' to fix.");
                }
            }
        };
    }
}
