using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Playables; 
using Unity.Cinemachine;

public class CutsceneTrigger : MonoBehaviour
{
    [Header("Cutscene References")]
    public Transform cutsceneRig;
    public PlayableDirector cutsceneDirector;
    public CinemachineCamera cutsceneCam;
    public GameObject realWorld;
    
    [Header("Player References")]
    public Transform playerCamera; 
    public FirstPersonControl playerMovementScript; 

    [Header("Ghost Swapping")]
    public GameObject gameGhost; 
    public GameObject cutsceneGhost; 
    
    [Header("Environment & Spacing")]
    public float backwardFallClearance = 1.5f; 
    public float fixedGhostDistance = 1.2f; // The exact distance required for the lean-over animation
    public LayerMask obstacleMask = Physics.DefaultRaycastLayers;


    void Start()
    {
        cutsceneGhost.SetActive(false);
        realWorld.SetActive(false);
    }

    public void ExecuteTimelineCutscene()
    {
        Debug.Log("Cutscene Triggered!");
        // 1. Lock the player
        playerMovementScript.enabled = false;
        
        // 2. Calculate the direction from the player to the game ghost
        Vector3 playerPos = playerCamera.position;
        Vector3 gameGhostPos = gameGhost.transform.position;
        
        Vector3 lookDirection = gameGhostPos - playerPos;
        lookDirection.y = 0; 
        Vector3 forwardDir = lookDirection.normalized;

        // 3. Wall Check (Raycast backwards)
        float forwardShift = 0f;
        if (Physics.Raycast(playerPos, -forwardDir, out RaycastHit hit, backwardFallClearance, obstacleMask))
        {
            forwardShift = backwardFallClearance - hit.distance;
        }

        // 4. Snap and Rotate the cutscene rig
        Vector3 finalRigPos = playerPos + (forwardDir * forwardShift);
        
        // Use playerPos.y so the rig doesn't snap to an arbitrary height
        cutsceneRig.position = new Vector3(finalRigPos.x, cutsceneRig.position.y, finalRigPos.z);
        cutsceneRig.rotation = Quaternion.LookRotation(forwardDir);
        
        // 5. Swap the ghosts and enforce strict relative positioning
        gameGhost.SetActive(false); 
        cutsceneGhost.SetActive(true);
        
        // Place the ghost exactly 'fixedGhostDistance' directly in front of the rig
        Vector3 strictGhostPos = cutsceneRig.position + (cutsceneRig.forward * fixedGhostDistance);
        cutsceneGhost.transform.position = new Vector3(strictGhostPos.x, gameGhostPos.y, strictGhostPos.z);
        realWorld.transform.position = cutsceneGhost.transform.position; // Align the real world with the cutscene ghost
        
        // Force the ghost to look perfectly back at the rig (180 degrees opposed)
        cutsceneGhost.transform.rotation = Quaternion.LookRotation(-cutsceneRig.forward);
        realWorld.transform.rotation = cutsceneGhost.transform.rotation * Quaternion.Euler(0, -90, 0); // Align the real world with the cutscene ghost

        // 7. Boost camera priority and play the Timeline
        cutsceneCam.Priority = 99;
        cutsceneDirector.Play();
    }
}