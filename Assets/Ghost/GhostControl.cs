using UnityEngine;
using UnityEngine.AI;
using System.Collections;
using System.Collections.Generic;

public class GhostControl : MonoBehaviour
{
    public enum GhostState { Wander, Chase, Flee, Stalking }
    
    [Header("State & Target")]
    public GhostState currentState = GhostState.Wander;
    public Transform player; 
    public Camera playerCamera; // Assign the player's camera in the Inspector

    [Header("Speeds")]
    public float wanderSpeed = 3.5f;
    public float runSpeed = 6.0f;

    [Header("Wander Settings")]
    public float roamingRadius = 10;
    public float roamingTimerMax = 10f;
    public float roamingTimerMin = 3f;

    [Header("Flee Settings")]
    public float fleeDistance = 15f; 
    public float fleeUpdateInterval = 0.5f; 
    private float fleeTimer = 0f;

    [Header("Stalking Settings")]
    public float stalkRadius = 20f;
    public float teleportCooldown = 2f;
    private bool wasSeen = false;
    private float teleportTimer = 0f;

    private Animator anim;
    private NavMeshAgent nav;
    private float timer;
    private float currentRoamTime;

    // DEBUG and Temp
    public Transform destination; 
    public bool startInRandomPosition = true;
    public float randomPositionStartingRadius = 120;
    
    private void OnEnable()
    {
        anim = GetComponent<Animator>();
        nav = GetComponent<NavMeshAgent>();
        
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
                }
                break;

            case GhostState.Flee:
                nav.isStopped = false;
                nav.speed = runSpeed;
                if (player != null)
                {
                    HandleFlee();
                }
                break;

            case GhostState.Stalking:
                HandleStalking();
                break;
        }
    }

    private void HandleStalking()
    {
        // Stop moving but keep facing the player
        nav.isStopped = true;
        Vector3 lookPos = player.position;
        lookPos.y = transform.position.y; // Keep rotation level
        transform.LookAt(lookPos);

        teleportTimer += Time.deltaTime;
        bool isVisible = IsVisibleToCamera();

        if (isVisible)
        {
            wasSeen = true; // The player has spotted the ghost
        }
        else if (wasSeen && teleportTimer >= teleportCooldown)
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

        Vector3 checkPoint = transform.position + Vector3.up * 1f;
        Vector3 viewPos = playerCamera.WorldToViewportPoint(checkPoint);

        if (viewPos.z > 0 && viewPos.x > -0.1f && viewPos.x < 1.1f && viewPos.y > -0.1f && viewPos.y < 1.1f)
        {
            float distance = Vector3.Distance(playerCamera.transform.position, checkPoint);
            Vector3 dirToGhost = checkPoint - playerCamera.transform.position;
            RaycastHit[] hits = Physics.RaycastAll(playerCamera.transform.position, dirToGhost.normalized, distance);
            
            foreach (RaycastHit hit in hits)
            {
                // Ignore player, ghost, camera, and anything tagged "Glass"
                if (hit.transform != player && hit.transform != transform && !hit.transform.IsChildOf(transform) && hit.transform != playerCamera.transform && !hit.collider.CompareTag("Glass"))
                {
                    return false; // A solid wall is blocking the view
                }
            }
            return true; // The player can see the ghost (even through glass)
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
                        // Ignore player, ghost, camera, and anything tagged "Glass"
                        if (rHit.transform != player && rHit.transform != transform && !rHit.transform.IsChildOf(transform) && rHit.transform != playerCamera.transform && !rHit.collider.CompareTag("Glass"))
                        {
                            hitWall = true; // The new spot is behind a solid wall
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
}