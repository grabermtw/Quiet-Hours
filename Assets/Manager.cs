using UnityEngine;

public class Manager : MonoBehaviour
{

    int currentStage = 0;
    private GhostControl ghostControl;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        ghostControl = FindObjectOfType<GhostControl>();

    }

    // Update is called once per frame
    void Update()
    {
        
    }

    public void AdvanceStage(StageTrigger stageTrigger)
    {
        currentStage++;
        stageTrigger.gameObject.SetActive(false); // Disable the trigger after advancing the stage
        switch (currentStage)
        {
            // right after the player passes 2235
            case 1:
                ChangeGhostStateAfterDelay(GhostControl.GhostState.Erratic, 15f);
                break;
            case 2:
                // Do something for stage 2
                break;
            default:
                // Handle other stages or do nothing
                break;
        }
    }

    private void ChangeGhostStateAfterDelay(GhostControl.GhostState newState, float delay)
    {
        StartCoroutine(ChangeGhostStateCoroutine(newState, delay));
    }

    private System.Collections.IEnumerator ChangeGhostStateCoroutine(GhostControl.GhostState newState, float delay, bool waitForPendingGhostStateChange = true)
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
            ghostControl.ChangeGhostState(newState, 1f);
        }
    }
}
