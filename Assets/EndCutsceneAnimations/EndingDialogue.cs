using UnityEngine;
using TMPro;

public class EndingDialogue : MonoBehaviour
{
    public string[] dialogueLines; // Array to hold the dialogue lines
    public TextMeshProUGUI dialogueText; // Reference to the TextMeshProUGUI component
    private int dialogueIndex = 0; // Index to track the current dialogue line

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    public void DisplayNextDialogue()
    {
        if (dialogueIndex >= 0 && dialogueIndex < dialogueLines.Length)
        {
            dialogueText.gameObject.SetActive(true); // Ensure the dialogue text is active
            dialogueText.text = dialogueLines[dialogueIndex];
            dialogueIndex++;
        }
        else
        {
            dialogueText.text = ""; // Clear the text when all lines have been displayed
        }
    }
}
