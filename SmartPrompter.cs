using UnityEngine;
using TMPro;
using System.Collections.Generic;
using System.Text;

public class SmartPrompter : MonoBehaviour
{
    [Header("Connections")]
    public TextMeshProUGUI paperText;

    [Header("The Script")]
    [TextArea(5, 10)]
    public string fullScript = "Hey diddle diddle, the cat and the fiddle";

    private List<string> targetWords = new List<string>();
    private int currentIndex = 0;
    private StringBuilder processedText = new StringBuilder();
    private string lastProcessedWord = ""; 

    void Start()
    {
        string[] rawWords = fullScript.Split(' ');
        foreach (string word in rawWords) targetWords.Add(word.Trim());
        UpdatePaper();
    }

    // REMOVED THE DEMO BYPASS LOGIC
    public void ProcessWord(string spokenWord)
    {
        if (currentIndex >= targetWords.Count) return;
        
        // Duplicate Check
        if (spokenWord == lastProcessedWord) return;
        lastProcessedWord = spokenWord;

        string expectedWord = targetWords[currentIndex];
        string cleanSpoken = CleanString(spokenWord);
        string cleanExpected = CleanString(expectedWord);

        if (cleanSpoken == cleanExpected)
        {
            processedText.Append($"<color=green>{expectedWord}</color> ");
            currentIndex++;
        }
        else
        {
            processedText.Append($"<color=red>{spokenWord}</color> ");
        }

        UpdatePaper();
    }

    void UpdatePaper()
    {
        string remainingText = "";
        for (int i = currentIndex; i < targetWords.Count; i++) remainingText += targetWords[i] + " ";
        paperText.text = processedText.ToString() + "<color=#808080>" + remainingText + "</color>";
    }

    string CleanString(string input)
    {
        return System.Text.RegularExpressions.Regex.Replace(input, "[^a-zA-Z0-9]", "").ToLower();
    }
}