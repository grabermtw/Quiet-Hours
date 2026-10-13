using UnityEngine;
using UnityEngine.AI;
using System.Collections;
using System.Collections.Generic;

public class GhostControl : MonoBehaviour
{
    public enum GhostState { Wander, Chase, Flee }
    
    [Header("State & Target")]
    public GhostState currentState = GhostState.Wander;
    public Transform player; // Assign your player here in the Inspector

    [Header("Speeds")]
    public float wanderSpeed = 3.5f;
    public float runSpeed = 6.0f;

    [Header("Wander Settings")]
    public float roamingRadius = 10;
    public float roamingTimerMax = 10f;
    public float roamingTimerMin = 3f;

    [Header("Flee Settings")]
    public float fleeDistance = 15f; 
    public float fleeUpdateInterval = 0.5f; // How often to recalculate the escape route
    private float fleeTimer = 0f;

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
        // Handle Animator variables
        Vector3 s = transform.InverseTransformDirection(nav.velocity).normalized;
        float turn = s.x;
        anim.SetFloat("Speed", nav.velocity.magnitude);
        anim.SetFloat("Turn", turn * 2);

        // State Machine
        switch (currentState)
        {
            case GhostState.Wander:
                nav.speed = wanderSpeed;
                HandleWander();
                break;

            case GhostState.Chase:
                nav.speed = runSpeed;
                if (player != null)
                {
                    nav.SetDestination(player.position);
                }
                break;

            case GhostState.Flee:
                nav.speed = runSpeed;
                if (player != null)
                {
                    HandleFlee();
                }
                break;
        }
    }

    private void HandleWander()
    {
        timer += Time.deltaTime;
        if (timer >= currentRoamTime) 
        {
            Vector3 newPos;
            if (destination == null)
            {
                newPos = GetNewDestination(transform.position, roamingRadius, -1);
            }
            else
            {
                newPos = destination.position;
            }
            nav.SetDestination(newPos);
            currentRoamTime = Random.Range(roamingTimerMin, roamingTimerMax);
            timer = 0;
        }
    }

    private void HandleFlee()
    {
        fleeTimer += Time.deltaTime;
        
        // Only calculate a new path every 0.5 seconds so the agent has time to move
        if (fleeTimer >= fleeUpdateInterval)
        {
            fleeTimer = 0f;
            
            // Get direction away from player and flatten the Y axis 
            Vector3 dirToPlayer = transform.position - player.position;
            dirToPlayer.y = 0; 

            Vector3 newPos = transform.position + dirToPlayer.normalized * fleeDistance;

            NavMeshHit hit;
            // Increased the sample radius to the fleeDistance. If the exact point is off the map, 
            // this ensures it will find the closest valid edge rather than failing entirely.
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