using UnityEngine;
using System.Collections;
using TMPro;

public class Manager : MonoBehaviour
{

    int currentStage = 0;
    public GameObject studyRoomStageTrigger;
    public GameObject bathroomStageTrigger;
    public GameObject missingToilet;
    public GameObject hotSauceStageTrigger;
    public GameObject exitBathroomTrigger;
    public TextMeshProUGUI playerText;
    public GameObject endOfHallGhostWaitingLocation;
    public Door studyRoomDoor;
    public AudioSource ghostAudioSource;
    public bool debugMode = false;
    public GameObject finalHallLights;
    public AudioClip ambientMusic;
    public AudioClip endOfHallMusic;
    public AudioSource musicSource;
    private GhostControl ghostControl;
    private Coroutine currentDisplayingTextCoroutine;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        musicSource.clip = ambientMusic;
        musicSource.loop = true;
        musicSource.Play();
        ghostControl = FindObjectOfType<GhostControl>();
        studyRoomStageTrigger.SetActive(false);
        bathroomStageTrigger.SetActive(false);
        missingToilet.SetActive(false);
        hotSauceStageTrigger.SetActive(false);
        endOfHallGhostWaitingLocation.SetActive(false);
        exitBathroomTrigger.SetActive(false);

        // DEBUG
        if (debugMode)
        {
            ghostControl.ChangeGhostState(GhostControl.GhostState.Waiting, requireVisible: false);
            ghostControl.TeleportGhost(endOfHallGhostWaitingLocation.transform.position);
            endOfHallGhostWaitingLocation.SetActive(true);
            ChangeGhostStateAfterDelay(GhostControl.GhostState.Chase, 5f, 5f, true, true);
            ghostControl.TriggerCutsceneOnCatch(true);
        }
    }


    public void AdvanceStage(StageTrigger stageTrigger)
    {
        currentStage++;
        StartCoroutine(PlayGhostSound(stageTrigger.ghostSound, stageTrigger.ghostSoundDelay));
        stageTrigger.gameObject.SetActive(false); // Disable the trigger after advancing the stage
        switch (currentStage)
        {
            // right after the player passes 2235
            case 1:
                Debug.Log($"stageTrigger: {stageTrigger.gameObject.name} - Triggered Stage 1: Ghost state change to Erratic after 15 seconds.");
                ChangeGhostStateAfterDelay(GhostControl.GhostState.Erratic, 15f);
                studyRoomStageTrigger.SetActive(true); // Activate the next stage trigger
                studyRoomDoor.OpenDoor();
                break;
            case 2:
                Debug.Log($"stageTrigger: {stageTrigger.gameObject.name} - Triggered Stage 2: Player acquired the toilet. Displaying message and activating bathroom stage trigger.");
                if (currentDisplayingTextCoroutine != null)
                {
                    StopCoroutine(currentDisplayingTextCoroutine);
                }
                currentDisplayingTextCoroutine = StartCoroutine(DisplayTextForDuration("Toilet acquired! Better put that where it belongs.", 5f));
                bathroomStageTrigger.SetActive(true); // Activate the next stage trigger
                break;
            case 3:
                Debug.Log($"stageTrigger: {stageTrigger.gameObject.name} - Triggered Stage 3: Player installed the toilet. Displaying message and activating hot sauce stage trigger.");
                if (currentDisplayingTextCoroutine != null)
                {
                    StopCoroutine(currentDisplayingTextCoroutine);
                }
                currentDisplayingTextCoroutine = StartCoroutine(DisplayTextForDuration("Toilet installed!", 5f));
                missingToilet.SetActive(true);
                StartCoroutine(ActivateGameObjectAfterDelay(hotSauceStageTrigger, 2f)); // Activate the next stage trigger
                break;
            case 4:
                Debug.Log($"stageTrigger: {stageTrigger.gameObject.name} - Triggered Stage 4: Player acquired the hot sauce. Displaying message and activating exit bathroom stage trigger.");
                if (currentDisplayingTextCoroutine != null)
                {
                    StopCoroutine(currentDisplayingTextCoroutine);
                }
                currentDisplayingTextCoroutine = StartCoroutine(DisplayTextForDuration("Hot sauce?", 5f));
                exitBathroomTrigger.SetActive(true); // Activate the next stage trigger
                break;
            case 5:
                Debug.Log($"stageTrigger: {stageTrigger.gameObject.name} - Triggered Stage 5: Player exited the bathroom. Changing ghost state to Waiting, teleporting ghost, and activating end of hall ghost waiting location.");
                musicSource.Stop();
                musicSource.clip = endOfHallMusic;
                musicSource.loop = true;
                musicSource.Play();
                ghostControl.ChangeGhostState(GhostControl.GhostState.Waiting, requireVisible: false);
                ghostControl.TeleportGhost(endOfHallGhostWaitingLocation.transform.position);
                endOfHallGhostWaitingLocation.SetActive(true);
                ChangeGhostStateAfterDelay(GhostControl.GhostState.Chase, 5f, 5f, true, true, finalHallLights);
                ghostControl.TriggerCutsceneOnCatch(true);
                break;
            default:
                break;
        }
    }

    private IEnumerator PlayGhostSound(AudioClip ghostSound, float ghostSoundDelay)
    {
        yield return new WaitForSeconds(ghostSoundDelay);
        if (ghostAudioSource != null && ghostSound != null)
        {
            ghostAudioSource.PlayOneShot(ghostSound);
        }
        yield return null;
    }

    private void ChangeGhostStateAfterDelay(GhostControl.GhostState newState, float delay, float requiredTime = 0f, bool waitForPendingGhostStateChange = true, bool requireVisible = false, GameObject gameObjectToDeactivate = null)
    {
        StartCoroutine(ChangeGhostStateCoroutine(newState, delay, requiredTime, waitForPendingGhostStateChange, requireVisible, gameObjectToDeactivate));
    }

    private System.Collections.IEnumerator ActivateGameObjectAfterDelay(GameObject obj, float delay)
    {
        yield return new WaitForSeconds(delay);
        obj.SetActive(true);
    }

    private System.Collections.IEnumerator ChangeGhostStateCoroutine(GhostControl.GhostState newState, float delay, float requiredTime,  bool waitForPendingGhostStateChange = true, bool requireVisible = false, GameObject gameObjectToDeactivate = null)
    {
        yield return new WaitForSeconds(delay);
        if (waitForPendingGhostStateChange)
        {
            // Wait until there are no pending ghost state changes
            while (ghostControl.IsGhostStateChangePending())
            {
                yield return null; // Wait for the next frame
            }
        }
        if (ghostControl != null)
        {
            ghostControl.ChangeGhostState(newState, requiredTime, true, requireVisible, gameObjectToDeactivate);
        }
    }

    private System.Collections.IEnumerator DisplayTextForDuration(string text, float duration)
    {
        playerText.text = text;
        playerText.gameObject.SetActive(true);
        yield return new WaitForSeconds(duration);
        playerText.gameObject.SetActive(false);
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
