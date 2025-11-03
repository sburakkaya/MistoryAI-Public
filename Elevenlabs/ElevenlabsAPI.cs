using System;
using System.Text;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Networking;

public class ElevenlabsAPI : Singleton<ElevenlabsAPI>
{
    public string _voiceId;
    public string[] _voiceIdList;
    [Range(0, 4)] public int LatencyOptimization;
    
    [Header("Voice Settings")]
    [Range(0f, 1f)] [SerializeField] private float stability = 0.5f;
    [Range(0f, 1f)] [SerializeField] private float similarityBoost = 0.75f;
    [Range(0f, 1f)] [SerializeField] private float style = 0.5f;
    [SerializeField] private bool useSpeakerBoost = true;

    public ElevenlabsAPI() { }
    public ElevenlabsAPI(string apiKey, string voiceId) { _apiKey = apiKey; _voiceId = voiceId; }

    public void SetVoiceByIndex(int idx)
    {
        if (_voiceIdList == null || _voiceIdList.Length == 0) { Debug.LogWarning("[TTS] Voice list boş."); return; }
        if (idx < 0 || idx >= _voiceIdList.Length) { Debug.LogWarning("[TTS] Voice index geçersiz."); return; }
        _voiceId = _voiceIdList[idx];
        Debug.Log("[TTS] Voice set: " + _voiceId);
    }
    public bool HasVoice() => !string.IsNullOrWhiteSpace(_voiceId);
    public string GetCurrentVoiceId() => _voiceId;
}