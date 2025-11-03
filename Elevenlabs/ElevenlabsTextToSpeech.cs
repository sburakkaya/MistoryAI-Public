using System.Linq;
using UnityEngine;

public class ElevenlabsTextToSpeech : Singleton<ElevenlabsTextToSpeech>
{
    [SerializeField] private AudioSource audioSource;

    public string response, theme, category;
    public int sprite;
    public AudioClip responseClip;
    
    public void SpeakFromServer(string text, string them, string cate, int spr, AudioClip clip)
    {
        response = text;
        theme = them;
        category = cate;
        sprite = spr;
        PlayAudio(clip);
    }

    
    private void PlayAudio(AudioClip clip)
    {
        if (clip != null)
        {
            responseClip = clip;
            if (audioSource != null)
            {
                audioSource.clip = clip;
                
            }

            StoryManager.Instance.SaveStory(theme, response, responseClip, category, sprite);

            Story stry = StoryManager.Instance.LoadAllStories().Last();
            StoryButtonManager.Instance.OnStoryButtonClick(stry);
            MiFoxStoryController.Instance.CreateStory5();
        }
        else
        {
            Debug.LogWarning("[TTS] Null AudioClip alındı.");
        }
    }

    public void StopAudio()
    {
        if (audioSource != null) audioSource.Pause();
    }
}