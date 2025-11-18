using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

[Serializable]
public class ClaudeRequest {
    public string model = "claude-3-5-sonnet-20241022";
    public int max_tokens = 1024;
    public ClaudeMessage[] messages;
}

[Serializable]
public class ClaudeMessage {
    public string role;
    public string content;
}

[Serializable]
public class ClaudeResponse {
    public string id;
    public string type;
    public string role;
    public ClaudeContent[] content;
}

[Serializable]
public class ClaudeContent {
    public string type;
    public string text;
}

public class ClaudeClient : MonoBehaviour {
    [Header("API Settings")]
    [Tooltip("Get your API key from https://console.anthropic.com/")]
    public string apiKey = "<YOUR_ANTHROPIC_API_KEY>";
    public string model = "claude-3-5-sonnet-20241022";

    [Header("Test Prompt")]
    [TextArea(3, 5)]
    public string testPrompt = "Write a funny Homer Simpson line about being lost in a maze.";

    private const string API_URL = "https://api.anthropic.com/v1/messages";
    private const string API_VERSION = "2023-06-01";

    [ContextMenu("Send Test Prompt")]
    public void SendTest() {
        if (string.IsNullOrEmpty(apiKey) || apiKey == "<YOUR_ANTHROPIC_API_KEY>") {
            Debug.LogError("Please set your Anthropic API key in the ClaudeClient component!");
            return;
        }
        StartCoroutine(SendMessage(testPrompt, (response) => {
            Debug.Log($"Claude Response: {response}");
        }));
    }

    public IEnumerator SendMessage(string userMessage, System.Action<string> onComplete) {
        if (string.IsNullOrEmpty(apiKey) || apiKey == "<YOUR_ANTHROPIC_API_KEY>") {
            Debug.LogError("ClaudeClient: API key not set!");
            onComplete?.Invoke("ERROR: API key not configured");
            yield break;
        }

        // Build request
        ClaudeRequest request = new ClaudeRequest {
            model = model,
            max_tokens = 1024,
            messages = new ClaudeMessage[] {
                new ClaudeMessage {
                    role = "user",
                    content = userMessage
                }
            }
        };

        string jsonBody = JsonUtility.ToJson(request);

        using (UnityWebRequest webRequest = new UnityWebRequest(API_URL, "POST")) {
            byte[] bodyRaw = System.Text.Encoding.UTF8.GetBytes(jsonBody);
            webRequest.uploadHandler = new UploadHandlerRaw(bodyRaw);
            webRequest.downloadHandler = new DownloadHandlerBuffer();

            // Set headers
            webRequest.SetRequestHeader("Content-Type", "application/json");
            webRequest.SetRequestHeader("x-api-key", apiKey);
            webRequest.SetRequestHeader("anthropic-version", API_VERSION);

            yield return webRequest.SendWebRequest();

            if (webRequest.result == UnityWebRequest.Result.Success) {
                try {
                    ClaudeResponse response = JsonUtility.FromJson<ClaudeResponse>(webRequest.downloadHandler.text);
                    if (response.content != null && response.content.Length > 0) {
                        string responseText = response.content[0].text;
                        onComplete?.Invoke(responseText);
                    } else {
                        Debug.LogWarning("ClaudeClient: Empty response content");
                        onComplete?.Invoke("");
                    }
                } catch (Exception e) {
                    Debug.LogError($"ClaudeClient: Failed to parse response: {e.Message}");
                    Debug.Log($"Raw response: {webRequest.downloadHandler.text}");
                    onComplete?.Invoke("ERROR: Failed to parse response");
                }
            } else {
                Debug.LogError($"ClaudeClient Error: {webRequest.error}");
                Debug.LogError($"Response Code: {webRequest.responseCode}");
                Debug.LogError($"Response: {webRequest.downloadHandler.text}");
                onComplete?.Invoke($"ERROR: {webRequest.error}");
            }
        }
    }

    public IEnumerator GetHomerQuote(System.Action<string> onComplete) {
        string prompt = "Write a short, funny Homer Simpson quote about being chased through a maze. Just the quote, nothing else. Maximum 20 words.";
        yield return SendMessage(prompt, onComplete);
    }

    public IEnumerator GetBartTaunt(System.Action<string> onComplete) {
        string prompt = "Write a short, mischievous Bart Simpson quote about chasing someone. Just the quote, nothing else. Maximum 15 words.";
        yield return SendMessage(prompt, onComplete);
    }

    public IEnumerator GetLevelTheme(int level, System.Action<string> onComplete) {
        string prompt = $"Describe a spooky maze theme for level {level} in 10 words or less. Theme ideas: sewers, catacombs, haunted house, etc.";
        yield return SendMessage(prompt, onComplete);
    }
}

