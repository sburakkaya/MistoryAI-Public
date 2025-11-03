using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;

[Serializable]
class Payload
{
    public string prompt;
    public string text;
    public string voiceId;
}

public class ChatGPTManager : Singleton<ChatGPTManager>
{
    private string mainCharacterName = "";
    private string mainCharacterAge = "";
    private List<SideCharacter> sideCharacters = new List<SideCharacter>();
    private string selectedTheme = "";
    private string selectedCategory = "";
    public int sprite;

    public TMP_Text chatHistory;

    [Header("Firebase")]
    [Tooltip("Firebase Functions Gen-2 URL (e.g. https://...a.run.app)")]
    public string functionUrl;

    [Serializable]
    public class ChatMessage
    {
        public string role;
        public string content;
        public ChatMessage(string role, string content)
        {
            this.role = role;
            this.content = content;
        }
    }

    [Serializable]
    public class ChatRequest
    {
        public string model = "gpt-3.5-turbo";
        public List<ChatMessage> messages = new List<ChatMessage>();
    }

    [Serializable] public class ChatGPTResponse { public Choice[] choices; }
    [Serializable] public class Choice { public ChatMessage message; }
    [Serializable] public struct SideCharacter { public string name; public string role; }

    [Serializable]
    private class ServerRes
    {
        public bool ok;
        public string text;
        public string audioBase64;
        public string error;
        public int status;
    }

    // Value setters
    public void SetMainCharacterName(string name) => mainCharacterName = name;
    public void SetMainCharacterAge(string age) => mainCharacterAge = age;
    public void AddSideCharacter(string name, string role) => sideCharacters.Add(new SideCharacter { name = name, role = role });
    public void SetSelectedTheme(string theme) => selectedTheme = theme;
    public void SetSelectedCategory(string category) => selectedCategory = category;
    public void SetSelectedSprite(int cate) => sprite = cate;

    // Send message to ChatGPT
    public void SendMessageToChat()
    {
        string prompt = GeneratePrompt();
        StartCoroutine(SendRequest(prompt));
    }

    // Generate text prompt for ChatGPT
    private string GeneratePrompt()
    {
        string prompt =
            "Write a fun fairy tale for children based on the main character, side characters and theme information you have been given.\n\n" +
            "Create a 3-word story title suitable for the theme, and put it on the FIRST line WITHOUT any labels (do NOT write 'Title:' or similar). Just the title text.\n\n" +
            "Then go to the bottom line and write the story.\n\n" +
            "Write a short bedtime story with a minimum length of 100 words and a maximum length of 150 words.\n\n" +
            "After the first sentence of each paragraph in the story, go to the bottom line, put an ellipsis (...) and continue on the next line.\n\n" +
            "Follow this rule for all paragraphs.\n\n";

        prompt += $"Main Character: {mainCharacterName}, Age: {mainCharacterAge}\n";
        if (sideCharacters.Count > 0)
        {
            prompt += "Side Characters:\n";
            foreach (var character in sideCharacters)
                prompt += $"- {character.name} ({character.role})\n";
        }
        prompt += $"Theme: {selectedTheme}\n";
        return prompt;
    }

    // Clean up "Title:" or "Baslikk:" labels from response
    private string SanitizeTitleLabel(string raw, out string extractedTitle)
    {
        extractedTitle = "";
        if (string.IsNullOrEmpty(raw)) return raw ?? "";

        string txt = raw.Replace("\r\n", "\n");
        var lines = txt.Split('\n');

        int firstIdx = -1;
        for (int i = 0; i < lines.Length; i++)
        {
            if (!string.IsNullOrWhiteSpace(lines[i]))
            {
                firstIdx = i;
                break;
            }
        }
        if (firstIdx == -1) return txt.Trim();

        string first = lines[firstIdx].Trim();

        var boldMatch = Regex.Match(first, @"^\*\*(.+?)\*\*$");
        if (boldMatch.Success) first = boldMatch.Groups[1].Value.Trim();

        var m = Regex.Match(first, @"^(?:Title|Başlık)\s*[:\-]\s*(.+)$", RegexOptions.IgnoreCase);
        if (m.Success)
        {
            extractedTitle = m.Groups[1].Value.Trim().Trim('*');
            string body = string.Join("\n", lines, firstIdx + 1, lines.Length - (firstIdx + 1)).Trim();
            return string.IsNullOrEmpty(extractedTitle)
                ? body
                : extractedTitle + (string.IsNullOrEmpty(body) ? "" : "\n\n" + body);
        }

        return txt.Trim();
    }

    // Send request to Firebase Function
    IEnumerator SendRequest(string message)
    {
        if (string.IsNullOrWhiteSpace(functionUrl))
        {
            Debug.LogError("[ChatGPT] Function URL is empty!");
            yield break;
        }

        var payload = new Payload
        {
            prompt = message,
            text = message,
            voiceId = (ElevenlabsAPI.Instance != null) ? ElevenlabsAPI.Instance.GetCurrentVoiceId() : null
        };

        string json = JsonUtility.ToJson(payload);
        Debug.Log("[ChatGPT] Sent JSON: " + json);

        using (var request = new UnityWebRequest(functionUrl, "POST"))
        {
            request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json));
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");

            yield return request.SendWebRequest();

#if UNITY_2020_2_OR_NEWER
            if (request.result != UnityWebRequest.Result.Success)
#else
            if (request.isHttpError || request.isNetworkError)
#endif
            {
                string errBody = request.downloadHandler != null ? request.downloadHandler.text : "";
                Debug.LogError($"[ChatGPT] HTTP error: {request.error} ({request.responseCode})\n{errBody}");
                chatHistory.text += $"\n<color=red>API Error:</color> {request.error}\n{errBody}";
                yield break;
            }

            var respText = request.downloadHandler.text;
            Debug.Log("[ChatGPT] Received JSON: " + respText);

            ServerRes res = null;
            try { res = JsonUtility.FromJson<ServerRes>(respText); }
            catch (Exception ex) { Debug.LogError("[ChatGPT] JSON parse error: " + ex); }

            if (res == null)
            {
                chatHistory.text += "\n<color=red>Error:</color> Invalid JSON.";
                yield break;
            }

            if (!res.ok)
            {
                chatHistory.text += $"\n<color=red>Error:</color> {res.error} (status {res.status})";
                yield break;
            }

            string title;
            string clean = SanitizeTitleLabel(res.text ?? "", out title);

            chatHistory.text += clean;

            if (!string.IsNullOrEmpty(res.audioBase64))
            {
                yield return StartCoroutine(PlayBase64FromServerAndSave(clean, res.audioBase64));
            }
            else if (ElevenlabsTextToSpeech.Instance != null)
            {
                ElevenlabsTextToSpeech.Instance.Speak(clean, selectedTheme, selectedCategory, sprite);
            }
        }
    }

    // Convert Base64 MP3 → AudioClip → play and save from server
    IEnumerator PlayBase64FromServerAndSave(string text, string audioBase64)
    {
        byte[] bytes;
        try { bytes = Convert.FromBase64String(audioBase64); }
        catch (Exception e)
        {
            Debug.LogError("[ChatGPT] Base64 decode error: " + e);
            yield break;
        }

        var path = Path.Combine(Application.persistentDataPath, $"tts_{Guid.NewGuid():N}.mp3");
        try { File.WriteAllBytes(path, bytes); }
        catch (Exception e)
        {
            Debug.LogError("[ChatGPT] MP3 write error: " + e);
            yield break;
        }

        var uri = "file://" + path.Replace("\\", "/");
        using (var req = UnityWebRequestMultimedia.GetAudioClip(uri, AudioType.MPEG))
        {
            yield return req.SendWebRequest();

#if UNITY_2020_2_OR_NEWER
            if (req.result != UnityWebRequest.Result.Success)
#else
            if (req.isHttpError || req.isNetworkError)
#endif
            {
                Debug.LogError("[ChatGPT] Failed to load MP3: " + req.error);
                yield break;
            }

            var clip = DownloadHandlerAudioClip.GetContent(req);
            if (clip == null)
            {
                Debug.LogError("[ChatGPT] Could not create AudioClip from MP3.");
                yield break;
            }

            if (ElevenlabsTextToSpeech.Instance != null)
            {
                ElevenlabsTextToSpeech.Instance.SpeakFromServer(text, selectedTheme, selectedCategory, sprite, clip);
            }
        }
    }
}