using UnityEngine;

public class StageTrigger : MonoBehaviour
{


    public bool triggerGhostStateChange = false;

    public GhostControl.GhostState ghostStateToTrigger = GhostControl.GhostState.Chase;

    private GhostControl ghostControl;
    private Manager manager;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    protected virtual void Start()
    {
        ghostControl = FindObjectOfType<GhostControl>();
        manager = FindObjectOfType<Manager>();
    }

    // Update is called once per frame
    protected virtual void Update()
    {
        
    }

    protected virtual void OnTriggerEnter(Collider other)
    {
        if (triggerGhostStateChange)
        {
            ghostControl.ChangeGhostState(ghostStateToTrigger, 1f);
            manager.AdvanceStage(this);
        }
    }
}
