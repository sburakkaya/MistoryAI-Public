using System;
using UnityEngine;

public class AudioManager : Singleton<AudioManager>
{
    public AudioSource audioSource;
    
   
    public byte[] AudioClipToByteArray(AudioClip clip)
    {
        float[] audioData = new float[clip.samples * clip.channels];
        clip.GetData(audioData, 0);

        byte[] byteArray = new byte[audioData.Length * sizeof(float)];
        Buffer.BlockCopy(audioData, 0, byteArray, 0, byteArray.Length);

        return byteArray;
    }

    
    public AudioClip ByteArrayToAudioClip(byte[] byteArray, int channels, int frequency)
    {
        int samples = (byteArray.Length / sizeof(float)) / channels; 

        float[] floatArray = new float[byteArray.Length / sizeof(float)];
        Buffer.BlockCopy(byteArray, 0, floatArray, 0, byteArray.Length);

        AudioClip clip = AudioClip.Create("LoadedClip", samples, channels, frequency, false);
        clip.SetData(floatArray, 0);
        return clip;
    }


    public void PlaySavedAudio(byte[] audioData)
    {
        if (audioData == null || audioData.Length == 0)
        {
            Debug.LogError("Audio data is empty or null!");
            return;
        }
        
        AudioClip clip = ByteArrayToAudioClip(audioData, 1, 44100); 

        if (clip != null)
        {
            audioSource.clip = clip;
            audioSource.Play();
        }
        else
        {
            Debug.LogError("Failed to convert byte[] to AudioClip");
        }
    }
}