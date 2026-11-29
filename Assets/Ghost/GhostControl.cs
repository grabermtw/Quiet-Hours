using UnityEngine;
using UnityEngine.AI;
using System.Collections;
using System.Collections.Generic;

public class GhostControl : MonoBehaviour
{
    public enum GhostState { Wander, Chase, Flee, Stalking, Waiting, Erratic }
    public enum ErraticPhase { Stalking, Chasing, Fleeing }
    
    [Header("State & Target")]
    public GhostState currentState = GhostState.Wander;
    public Transform player; 
    public Camera playerCamera; 

    [Header("Speeds")]
    public float wanderSpeed = 3.5f;
    public float runSpeed = 6.0f;
    public float fleeSpeed = 8.0f;

    [Header("Wander Settings")]
    public float roamingRadius = 10;
    public float roamingTimerMax = 10f;
    public float roamingTimerMin = 3f;

    [Header("Flee Settings")]
    public float fleeDistance = 25f; 
    public float fleeUpdateInterval = 0.5f; 
    private float fleeTimer = 0f;

    [Header("Chase Settings")]
    public float catchRadius = 2.0f;
    public float catchTime = 1.5f; // How long the ghost must stay within the radius
    private float catchTimer = 0f;
    private bool triggerCutSceneOnCatch = false;

    [Header("Stalking Settings")]
    public float stalkRadius = 20f;
    public float teleportCooldown = 2f;
    public float teleportTimeLimit = 15f; // if the ghost ends up somewhere that the player never looks, don't want it to be stuck there
    private bool wasSeen = false;
    private float teleportTimer = 0f;

    [Header("Erratic Settings")]
    public float erraticStalkMinTime = 10f;
    public float erraticStalkMaxTime = 30f;
    public float erraticCatchRadius = 3f;
    public float erraticCatchTime = 1.5f; // Must stay near player this long to trigger flee
    public float erraticFleeTime = 5f; // How long it runs away before stalking again
    

    private Animator anim;
    private NavMeshAgent nav;
    private float timer;
    private float currentRoamTime;

    // DEBUG and Temp
    private Transform destination; 
    public bool startInRandomPosition = true;
    public float randomPositionStartingRadius = 120;
    [Header("Sound Settings")]
    public AudioClip[] scareSounds;
    public float randomSoundMinInterval = 15f;
    public float randomSoundMaxInterval = 40f;
    public AudioSource audioSource; // For playing scare sounds and stuff
    public AudioClip endChaseMusic;

    private Coroutine pendingStateChangeCoroutine;
    private ErraticPhase currentErraticPhase = ErraticPhase.Stalking;
    private float erraticPhaseTimer = 0f;
    private float erraticCatchTimer = 0f;
    private float nextErraticPhaseTime = 0f;
    private float randomSoundTimer = 0f;
    private float nextRandomSoundTime = 0f;
    private AudioSource musicSource;
    
    private void OnEnable()
    {
        anim = GetComponent<Animator>();
        nav = GetComponent<NavMeshAgent>();
        musicSource = FindObjectOfType<Manager>().musicSource;

        if (playerCamera == null) playerCamera = Camera.main;

        timer = roamingTimerMax;
        currentRoamTime = roamingTimerMin;
        transform.Find("Body").localEulerAngles = Vector3.zero;
        
        StartCoroutine(Roaming());

        CapsuleCollider capsule = GetComponent<CapsuleCollider>();
        if (capsule != null)
            nav.baseOffset = -(capsule.center.y - capsule.height / 2) - 0.05f;

        if (startInRandomPosition)
        {
            Vector3 initPos = GetNewDestination(transform.position, randomPositionStartingRadius, -1);
            transform.position = initPos;
        }
    }

    // requiredTime defaults to 0 (instant). requireVisible defaults to true (must be looked at).
    public void ChangeGhostState(GhostState newState, float requiredTime = 0f, bool playSound = false, bool requireVisible = true, GameObject gameObjectToDeactivate = null)
    {
        // Cancel any pending state changes if a new one is requested
        if (pendingStateChangeCoroutine != null)
        {
            StopCoroutine(pendingStateChangeCoroutine);
            pendingStateChangeCoroutine = null;
        }
        if (requiredTime > 0f)
        {
            pendingStateChangeCoroutine = StartCoroutine(WaitUntilObservationCondition(newState, requiredTime, playSound, requireVisible, gameObjectToDeactivate));
        }
        else
        {
            if (gameObjectToDeactivate != null)
            {
                gameObjectToDeactivate.SetActive(false);
                // this is messy and unintuitive to put this here, but this is a game jam about speed so maybe clean this later
                musicSource.Stop();
                musicSource.clip = endChaseMusic;
                musicSource.loop = true;
                musicSource.Play();
            }
            SetNewState(newState);
        }
    }

    private IEnumerator WaitUntilObservationCondition(GhostState newState, float requiredTime, bool playSound, bool requireVisible, GameObject gameObjectToDeactivate = null)
    {
        float timeConditionMet = 0f;

        while (timeConditionMet < requiredTime)
        {
            // If visibility matches the required state (either seen or unseen), accumulate time
            if (IsVisibleToCamera() == requireVisible)
            {
                timeConditionMet += Time.deltaTime;
            }
            else
            {
                // Reset timer if the condition is broken (strict uninterrupted requirement)
                timeConditionMet = 0f; 
            }
            
            yield return null;
        }

        string visibilityText = requireVisible ? "observation" : "NOT being observed";
        
        SetNewState(newState); // Replace currentState = newState with this helper
        if (playSound) PlayScareSound();
        if (gameObjectToDeactivate != null)
        {
            gameObjectToDeactivate.SetActive(false);
            // this is messy and unintuitive to put this here, but this is a game jam about speed so maybe clean this later
            musicSource.Stop();
            musicSource.clip = endChaseMusic;
            musicSource.loop = true;
            musicSource.Play();
        }
        pendingStateChangeCoroutine = null;
    }

    // Helper method to safely assign states and initialize the Erratic mode
    private void SetNewState(GhostState newState)
    {
        currentState = newState;
        if (currentState == GhostState.Erratic)
        {
            PlayScareSound();
            SwitchErraticPhase(ErraticPhase.Fleeing);
            randomSoundTimer = 0f;
            nextRandomSoundTime = Random.Range(randomSoundMinInterval, randomSoundMaxInterval);
        }
    }
 
    void Update ()
    {
        Vector3 s = transform.InverseTransformDirection(nav.velocity).normalized;
        float turn = s.x;
        anim.SetFloat("Speed", nav.velocity.magnitude);
        anim.SetFloat("Turn", turn * 2);

        switch (currentState)
        {
            case GhostState.Wander:
                nav.isStopped = false;
                nav.speed = wanderSpeed;
                HandleWander();
                break;

            case GhostState.Chase:
                nav.isStopped = false;
                nav.speed = runSpeed;
                if (player != null)
                {
                    nav.SetDestination(player.position);

                    // Check if the ghost is supposed to trigger the cutscene
                    if (triggerCutSceneOnCatch)
                    {
                        // Check if within catch radius
                        if (Vector3.Distance(transform.position, player.position) <= catchRadius)
                        {
                            catchTimer += Time.deltaTime;
                            
                            // Trigger only after staying in the radius for the required time
                            if (catchTimer >= catchTime)
                            {
                                triggerCutSceneOnCatch = false; 
                                catchTimer = 0f;

                                // endgame
                                CutsceneTrigger cutscene = FindFirstObjectByType<CutsceneTrigger>();
                                if (cutscene != null)
                                {
                                    musicSource.Stop();
                                    cutscene.ExecuteTimelineCutscene();
                                }
                                else
                                {
                                    Debug.LogError("Caught the player, but no CutsceneTrigger was found in the scene!");
                                }
                            }
                        }
                        else
                        {
                            // Reset the timer if the player manages to slip out of the radius
                            catchTimer = 0f; 
                        }
                    }
                }
                break;

            case GhostState.Flee:
                nav.isStopped = false;
                nav.speed = fleeSpeed;
                if (player != null)
                {
                    HandleFlee();
                }
                break;

            case GhostState.Stalking:
                HandleStalking();
                break;
                
            case GhostState.Waiting:
                nav.isStopped = true; // Stop movement
                if (player != null)
                {
                    Vector3 lookPos = player.position;
                    lookPos.y = transform.position.y; // Keep rotation level with the floor
                    transform.LookAt(lookPos);
                }
                break;
            case GhostState.Erratic:
                HandleErratic();
                break;
        }
    }

    private void HandleStalking()
    {
        nav.isStopped = true;
        Vector3 lookPos = player.position;
        lookPos.y = transform.position.y; 
        transform.LookAt(lookPos);

        /* Commenting this out for now, I think it's more menacing when it isn't constantly on the run
        // If the player walks right up to the ghost while it's stalking, scream and flee
        if (player != null && Vector3.Distance(transform.position, player.position) <= erraticCatchRadius)
        {
            PlayScareSound();
            if (currentState == GhostState.Erratic)
            {
                SwitchErraticPhase(ErraticPhase.Fleeing);
            }
            else
            {
                SetNewState(GhostState.Flee);
            }
            return;
        }
        */

        teleportTimer += Time.deltaTime;
        bool isVisible = IsVisibleToCamera();

        if (isVisible)
        {
            wasSeen = true; 
        }
        else if ((wasSeen && teleportTimer >= teleportCooldown) || teleportTimer > teleportTimeLimit)
        {
            // The player looked away. Teleport!
            TeleportToNewStalkingPosition();
            wasSeen = false;
            teleportTimer = 0f;
        }
    }

    private bool IsVisibleToCamera()
    {
        if (playerCamera == null) return false;

        // If the player is literally bumping into the ghost, consider it visible
        if (Vector3.Distance(playerCamera.transform.position, transform.position) < 2.0f)
        {
            return true;
        }

        // Check both chest (1.0m) and head/eyes (1.6m) so close-up angles still register
        Vector3[] checkPoints = new Vector3[]
        {
            transform.position + Vector3.up * 1.0f,
            transform.position + Vector3.up * 1.6f
        };

        foreach (Vector3 checkPoint in checkPoints)
        {
            Vector3 viewPos = playerCamera.WorldToViewportPoint(checkPoint);
            if (viewPos.z > 0 && viewPos.x > -0.1f && viewPos.x < 1.1f && viewPos.y > -0.1f && viewPos.y < 1.1f)
            {
                float distance = Vector3.Distance(playerCamera.transform.position, checkPoint);
                Vector3 dirToGhost = checkPoint - playerCamera.transform.position;

                RaycastHit[] hits = Physics.RaycastAll(playerCamera.transform.position, dirToGhost.normalized, distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                bool blocked = false;

                foreach (RaycastHit hit in hits)
                {
                    bool isPlayer = hit.transform == player || hit.transform.IsChildOf(player);
                    bool isGhost = hit.transform == transform || hit.transform.IsChildOf(transform);
                    bool isCamera = hit.transform == playerCamera.transform || hit.transform.IsChildOf(playerCamera.transform);
                    bool isGlass = hit.collider.CompareTag("Glass");

                    if (!isPlayer && !isGhost && !isCamera && !isGlass)
                    {
                        blocked = true;
                        break;
                    }
                }

                if (!blocked) return true;
            }
        }

        return false;
    }

    private void TeleportToNewStalkingPosition()
    {
        int maxAttempts = 30; 

        for (int i = 0; i < maxAttempts; i++)
        {
            Vector2 randomCircle = Random.insideUnitCircle.normalized * stalkRadius;
            Vector3 targetPos = player.position + new Vector3(randomCircle.x, 0, randomCircle.y);

            NavMeshHit navHit;
            if (NavMesh.SamplePosition(targetPos, out navHit, 4f, -1))
            {
                Vector3 checkPoint = navHit.position + Vector3.up * 1f; 
                float distance = Vector3.Distance(playerCamera.transform.position, checkPoint);
                Vector3 dirToPlayer = playerCamera.transform.position - checkPoint;

                Vector3 viewPos = playerCamera.WorldToViewportPoint(checkPoint);
                bool inCameraView = (viewPos.z > 0 && viewPos.x > -0.1f && viewPos.x < 1.1f && viewPos.y > -0.1f && viewPos.y < 1.1f);

                if (!inCameraView)
                {
                    RaycastHit[] hits = Physics.RaycastAll(checkPoint, dirToPlayer.normalized, distance);
                    bool hitWall = false;
                    
                    foreach (RaycastHit rHit in hits)
                    {
                        if (rHit.transform != player && rHit.transform != transform && !rHit.transform.IsChildOf(transform) && rHit.transform != playerCamera.transform && !rHit.collider.CompareTag("Glass"))
                        {
                            hitWall = true; 
                            break;
                        }
                    }

                    if (!hitWall)
                    {
                        nav.Warp(navHit.position);
                        return; 
                    }
                }
            }
        }
    }

    private void HandleWander()
    {
        timer += Time.deltaTime;
        if (timer >= currentRoamTime) 
        {
            Vector3 newPos = (destination == null) ? GetNewDestination(transform.position, roamingRadius, -1) : destination.position;
            nav.SetDestination(newPos);
            currentRoamTime = Random.Range(roamingTimerMin, roamingTimerMax);
            timer = 0;
        }
    }

    private void HandleFlee()
    {
        fleeTimer += Time.deltaTime;
        if (fleeTimer >= fleeUpdateInterval)
        {
            fleeTimer = 0f;
            Vector3 dirToPlayer = transform.position - player.position;
            dirToPlayer.y = 0; 

            Vector3 newPos = transform.position + dirToPlayer.normalized * fleeDistance;
            NavMeshHit hit;
            if (NavMesh.SamplePosition(newPos, out hit, fleeDistance, -1))
            {
                nav.SetDestination(hit.position);
            }
        }
    }

    IEnumerator Roaming()
    {
        while (true)
        {
            yield return new WaitUntil(() => nav.isOnOffMeshLink);
            OffMeshLinkData data = nav.currentOffMeshLinkData;

            if (data.offMeshLink != null)
            {
                Door door = data.offMeshLink.GetComponent<Door>();
                door.OpenDoor();
                transform.LookAt(data.endPos);
                
                yield return new WaitUntil(() => door.currentState == Door.State.Open);
                yield return StartCoroutine(Walk(data));
                
                nav.CompleteOffMeshLink();
                door.CloseDoor();
            }
            else 
            {
                nav.CompleteOffMeshLink();
            }
        }
    }

    IEnumerator Walk(OffMeshLinkData data)
    {
        float timeLeft = Vector3.Distance(data.offMeshLink.startTransform.position, data.offMeshLink.endTransform.position) * (1 / nav.speed) + 1;
        float passTime = timeLeft;
        Vector3 startPos = transform.position;
        Vector3 endPos = data.endPos + nav.baseOffset * Vector3.up;
        Vector3 lookPos = endPos - startPos;
        lookPos.y = 0;

        while (timeLeft > 0)
        {
            transform.position = Vector3.Lerp(endPos, startPos, timeLeft / passTime);
            anim.SetFloat("Speed", nav.speed - 0.2f);
            timeLeft -= Time.deltaTime;
            yield return null;
        }
    }

    public static Vector3 GetNewDestination(Vector3 origin, float radius, int layermask) 
    {
        Vector3 newDirection = Random.insideUnitSphere * radius;
        newDirection += origin;
        NavMeshHit navHit;
        NavMesh.SamplePosition(newDirection, out navHit, radius, layermask);
        return navHit.position;
    }

    private void HandleErratic()
    {
        // 1. Handle background random sounds
        randomSoundTimer += Time.deltaTime;
        if (randomSoundTimer >= nextRandomSoundTime)
        {
            PlayScareSound();
            randomSoundTimer = 0f;
            nextRandomSoundTime = Random.Range(randomSoundMinInterval, randomSoundMaxInterval);
        }

        // 2. Handle sub-phases
        switch (currentErraticPhase)
        {
            case ErraticPhase.Stalking:
                HandleStalking(); 
                
                erraticPhaseTimer += Time.deltaTime;
                if (erraticPhaseTimer >= nextErraticPhaseTime)
                {
                    SwitchErraticPhase(ErraticPhase.Chasing);
                }
                break;

            case ErraticPhase.Chasing:
                nav.isStopped = false;
                nav.speed = runSpeed;
                if (player != null) nav.SetDestination(player.position);
                
                // Check if caught up to player
                if (Vector3.Distance(transform.position, player.position) <= erraticCatchRadius)
                {
                    erraticCatchTimer += Time.deltaTime;
                    if (erraticCatchTimer >= erraticCatchTime)
                    {
                        PlayScareSound();
                        SwitchErraticPhase(ErraticPhase.Fleeing);
                    }
                }
                else
                {
                    // Reset if the player manages to slip away before the catch time finishes
                    erraticCatchTimer = 0f; 
                }
                break;

            case ErraticPhase.Fleeing:
                nav.isStopped = false;
                nav.speed = fleeSpeed;
                HandleFlee(); 
                
                erraticPhaseTimer += Time.deltaTime;
                if (erraticPhaseTimer >= erraticFleeTime) 
                {
                    SwitchErraticPhase(ErraticPhase.Stalking);
                }
                break;
        }
    }

    private void SwitchErraticPhase(ErraticPhase newPhase)
    {
        currentErraticPhase = newPhase;
        erraticPhaseTimer = 0f;
        erraticCatchTimer = 0f;
        
        if (newPhase == ErraticPhase.Stalking)
        {
            nextErraticPhaseTime = Random.Range(erraticStalkMinTime, erraticStalkMaxTime);
            // Reset stalker variables so it immediately evaluates a good teleport position
            wasSeen = false; 
            teleportTimer = 0f;
        }
    }

    private void PlayScareSound()
    {
        if (scareSounds != null && scareSounds.Length > 0)
        {
            audioSource.PlayOneShot(scareSounds[Random.Range(0, scareSounds.Length)]);
        }
    }

    public bool IsGhostStateChangePending()
    {
        return pendingStateChangeCoroutine != null;
    }


    // Teleport using a Vector3 coordinate
    public void TeleportGhost(Vector3 targetPosition)
    {
        NavMeshHit hit;
        // Sample the NavMesh to ensure the destination is valid and the ghost doesn't get stuck
        if (NavMesh.SamplePosition(targetPosition, out hit, 5f, NavMesh.AllAreas))
        {
            nav.Warp(hit.position);
        }
        else
        {
            Debug.LogWarning("Teleport destination is too far from a NavMesh! Warping anyway...");
            nav.Warp(targetPosition);
        }
    }

    public void TriggerCutsceneOnCatch(bool trigger)
    {
        triggerCutSceneOnCatch = trigger;
    }

}