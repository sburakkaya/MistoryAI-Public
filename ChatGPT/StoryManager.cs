using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;

public class StoryManager : Singleton<StoryManager>
{
    private string saveFolder;

    private void Start()
    {
        saveFolder = Application.persistentDataPath + "/Stories/";
        if (!Directory.Exists(saveFolder))
            Directory.CreateDirectory(saveFolder);
    }

    // Saves a story as JSON along with its audio data
    public void SaveStory(string theme, string response, AudioClip responseClip, string category, int sprite)
    {
        string storyId = GetUniqueStoryId();
        byte[] responseClipData = AudioClipToByteArray(responseClip);

        Story newStory = new Story(storyId, theme, response, responseClipData, responseClip.channels, responseClip.frequency, category, sprite);
        string json = JsonUtility.ToJson(newStory);
        string filePath = saveFolder + storyId + ".json";
        File.WriteAllText(filePath, json);

        Debug.Log("Story saved: " + filePath);
    }

    // Converts AudioClip to byte array
    public byte[] AudioClipToByteArray(AudioClip clip)
    {
        float[] audioData = new float[clip.samples * clip.channels];
        clip.GetData(audioData, 0);

        byte[] byteArray = new byte[audioData.Length * sizeof(float)];
        Buffer.BlockCopy(audioData, 0, byteArray, 0, byteArray.Length);

        return byteArray;
    }

    // Converts byte array back to AudioClip
    public AudioClip ByteArrayToAudioClip(byte[] byteArray, int channels, int samples, int frequency)
    {
        float[] floatArray = new float[byteArray.Length / sizeof(float)];
        Buffer.BlockCopy(byteArray, 0, floatArray, 0, byteArray.Length);

        AudioClip clip = AudioClip.Create("LoadedClip", samples, channels, frequency, false);
        clip.SetData(floatArray, 0);
        return clip;
    }

    // Loads a single story by ID
    public Story LoadStory(string storyId)
    {
        string filePath = saveFolder + storyId + ".json";
        if (File.Exists(filePath))
        {
            string json = File.ReadAllText(filePath);
            return JsonUtility.FromJson<Story>(json);
        }

        Debug.LogWarning("Story not found: " + filePath);
        return null;
    }

    // Loads all saved stories
    public List<Story> LoadAllStories()
    {
        List<Story> allStories = new List<Story>();
        string[] files = Directory.GetFiles(saveFolder, "*.json");

        foreach (string file in files)
        {
            string json = File.ReadAllText(file);
            Story loadedStory = JsonUtility.FromJson<Story>(json);
            allStories.Add(loadedStory);
        }

        return allStories;
    }

    // Generates a unique story ID using date and time
    private string GetUniqueStoryId()
    {
        return DateTime.Now.ToString("yyyyMMdd_HHmmssfff");
    }
}

[Serializable]
public class Story
{
    public string id;
    public string theme;
    public string chatGPTResponse;
    public byte[] audioData;
    public int channels;
    public int frequency;
    public string category;
    public int sprite;

    public Story(string id, string theme, string chatGPTResponse, byte[] audioData, int channels, int frequency, string category, int sprite)
    {
        this.id = id;
        this.theme = theme;
        this.chatGPTResponse = chatGPTResponse;
        this.audioData = audioData;
        this.channels = channels;
        this.frequency = frequency;
        this.category = category;
        this.sprite = sprite;
    }
}