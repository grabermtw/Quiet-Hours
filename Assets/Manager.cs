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
    private GhostControl ghostControl;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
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
                ChangeGhostStateAfterDelay(GhostControl.GhostState.Erratic, 15f);
                studyRoomStageTrigger.SetActive(true); // Activate the next stage trigger
                studyRoomDoor.OpenDoor();
                break;
            case 2:
                StartCoroutine(DisplayTextForDuration("Toilet acquired! Better put that where it belongs.", 5f));
                bathroomStageTrigger.SetActive(true); // Activate the next stage trigger
                break;
            case 3:
                StartCoroutine(DisplayTextForDuration("Toilet installed!", 5f));
                missingToilet.SetActive(true);
                StartCoroutine(ActivateGameObjectAfterDelay(hotSauceStageTrigger, 2f)); // Activate the next stage trigger
                break;
            case 4:
                StartCoroutine(DisplayTextForDuration("Hot sauce?", 5f));
                exitBathroomTrigger.SetActive(true); // Activate the next stage trigger
                break;
            case 5:
                ghostControl.ChangeGhostState(GhostControl.GhostState.Waiting, requireVisible: false);
                ghostControl.TeleportGhost(endOfHallGhostWaitingLocation.transform.position);
                endOfHallGhostWaitingLocation.SetActive(true);
                ChangeGhostStateAfterDelay(GhostControl.GhostState.Chase, 5f, 5f, true, true);
                ghostControl.TriggerCutsceneOnCatch(true);
                break;
            default:
                break;
        }
    }

    private IEnumerator PlayGhostSound(AudioClip ghostSound, float ghostSoundDelay)
    {
        yield return new WaitForSeconds(ghostSoundDelay);
        Debug.Log("Playing ghost sound: " + ghostSound.name);
        if (ghostAudioSource != null && ghostSound != null)
        {
            Debug.Log("Really playing ghost sound: " + ghostSound.name);
            ghostAudioSource.PlayOneShot(ghostSound);
        }
        yield return null;
    }

    private void ChangeGhostStateAfterDelay(GhostControl.GhostState newState, float delay, float requiredTime = 0f, bool waitForPendingGhostStateChange = true, bool requireVisible = false)
    {
        StartCoroutine(ChangeGhostStateCoroutine(newState, delay, requiredTime, waitForPendingGhostStateChange, requireVisible));
    }

    private System.Collections.IEnumerator ActivateGameObjectAfterDelay(GameObject obj, float delay)
    {
        yield return new WaitForSeconds(delay);
        obj.SetActive(true);
    }

    private System.Collections.IEnumerator ChangeGhostStateCoroutine(GhostControl.GhostState newState, float delay, float requiredTime,  bool waitForPendingGhostStateChange = true, bool requireVisible = false)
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
            ghostControl.ChangeGhostState(newState, requiredTime, requireVisible);
        }
    }

    private System.Collections.IEnumerator DisplayTextForDuration(string text, float duration)
    {
        playerText.text = text;
        playerText.gameObject.SetActive(true);
        yield return new WaitForSeconds(duration);
        playerText.gameObject.SetActive(false);
    }
}
