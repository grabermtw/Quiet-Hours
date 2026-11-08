using UnityEngine;
using TMPro;

public class TitleScreen : MonoBehaviour
{
    public TextMeshPro startGameText;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    public void OnAction()
    {
        StartGame();
    }

    public void OnExit()
    {
        ExitGame();
    }

    public void StartGame()
    {
        startGameText.text = "Loading...";
        // Load the main game scene
        UnityEngine.SceneManagement.SceneManager.LoadScene("Hub");
    }


    public void ExitGame()
    {
    #if UNITY_EDITOR
        // Stops Play mode in the Unity Editor
        UnityEditor.EditorApplication.isPlaying = false;
    #else
        // Quits the built application
        Application.Quit();
    #endif
    }
}
