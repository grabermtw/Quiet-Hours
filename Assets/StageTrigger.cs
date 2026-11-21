using UnityEngine;
using System.Collections;

public class StageTrigger : MonoBehaviour
{


    public bool triggerGhostStateChange = false;

    public GhostControl.GhostState ghostStateToTrigger = GhostControl.GhostState.Chase;
    public float ghostStareDelay = 2f;
    public bool playSoundOnGhostStateChange = true;

    private GhostControl ghostControl;
    private Manager manager;
    
    public AudioClip ghostSound; // used by the manager
    public float ghostSoundDelay = 2f; // used by the manager
    public AudioClip soundEffect;
    public Transform soundEffectSpawnPoint;
    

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
        if (other.gameObject.CompareTag("Player"))
        {
            if (triggerGhostStateChange)
            {
                ghostControl.ChangeGhostState(ghostStateToTrigger, ghostStareDelay, playSoundOnGhostStateChange);
            }
            if (soundEffect != null && soundEffectSpawnPoint != null)
            {
                AudioSource.PlayClipAtPoint(soundEffect, soundEffectSpawnPoint.position);
            }
            manager.AdvanceStage(this);
        }
    }
}
