using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class StoryButtonManager : Singleton<StoryButtonManager>
{
    public GameObject buttonPrefab;                  
    public Transform buttonContainer;                
    
    public TextMeshProUGUI chatHistory;              
    public TextMeshProUGUI titleChatHistory, titleChatHistory2;
    public TextMeshProUGUI categoryChatHistory;
    public Image themeImage;                      

    private StoryManager storyManager;

    public List<Sprite> themeSpriteList = new List<Sprite>();

    public TextMeshProUGUI counterInt, counterInt2;

    private IEnumerator Start()
    {
        yield return new WaitForSeconds(0.1f);
        storyManager = GetComponent<StoryManager>();
        ListAllSavedStories();
    }

    // Lists all saved stories and creates buttons for each
    public void ListAllSavedStories()
    {
        List<Story> allStories = storyManager.LoadAllStories();
        counterInt.text = allStories.Count.ToString();
        counterInt2.text = allStories.Count.ToString();
        
        foreach (Transform child in buttonContainer)
            Destroy(child.gameObject);

        foreach (Story story in allStories)
        {
            GameObject newButton = Instantiate(buttonPrefab, buttonContainer);
            Button button = newButton.transform.GetChild(0).GetComponent<Button>();

            button.onClick.AddListener(() => OnStoryButtonClick(story));
            button.onClick.AddListener(() => MiFoxStoryController.Instance.CreateStory5());

            button.transform.GetChild(0).GetComponent<Image>().sprite = themeSpriteList[story.sprite];

            TextMeshProUGUI titleText = newButton.transform.GetChild(1).GetComponent<TextMeshProUGUI>();
            TextMeshProUGUI categoryText = newButton.transform.GetChild(2).GetComponent<TextMeshProUGUI>();
            
            titleText.text = FirstNChars(story.chatGPTResponse, 15, true);
            categoryText.text = story.category;
        }
    }
    
    // Called when a story button is clicked
    public void OnStoryButtonClick(Story story)
    {
        chatHistory.text = story.chatGPTResponse;
        ThemeToImage(story.sprite);
        categoryChatHistory.text = story.category;
        titleChatHistory.text = GetFirstThreeWords(story.chatGPTResponse);
        titleChatHistory2.text = GetFirstThreeWords(story.chatGPTResponse);

        AudioManager.Instance.PlaySavedAudio(story.audioData);
    }

    // Sets theme image according to story sprite index
    private void ThemeToImage(int sprt)
    {
        themeImage.sprite = themeSpriteList[sprt];
    }
    
    // Returns the first three words of a text
    static string GetFirstThreeWords(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return "";
        string[] words = text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return string.Join(" ", words.Length > 3 ? words[..3] : words);
    }
    
    // Returns the first N text elements (with optional "...")
    static string FirstNChars(string input, int n, bool addEllipsis = true)
    {
        if (string.IsNullOrWhiteSpace(input)) return "";
        input = input.Replace("\r", " ").Replace("\n", " ").Trim();

        var si = new StringInfo(input);
        if (si.LengthInTextElements <= n) 
            return input;

        string truncated = si.SubstringByTextElements(0, n);
        return addEllipsis ? truncated + "..." : truncated;
    }
}