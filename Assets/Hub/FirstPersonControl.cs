using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using UnityEngine.InputSystem;

public class FirstPersonControl : MonoBehaviour
{
    public float moveSpeed = 5f;
    public float lookSensitivity = 0.5f; 
    public TextMeshProUGUI interactMessage;

    private Vector2 moveInput;
    private Vector2 lookInput;
    
    private float xRotation = 0f;
    private float yRotation = 0f; // Track horizontal camera rotation

    private Rigidbody rb;
    private Transform fpCam;
    private HubInteractor currentInteract;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        fpCam = transform.GetChild(0);

        // FREEZE Rigidbody rotation so physics doesn't fight our camera code
        rb.constraints = RigidbodyConstraints.FreezeRotation;

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void OnMove(InputValue value)
    {
        // Only STORE the input here. We calculate the direction dynamically in FixedUpdate.
        moveInput = value.Get<Vector2>();
    }

    void OnLook(InputValue value)
    {
        lookInput = value.Get<Vector2>();
    }

    void Update()
    {
        float lookHorizontal = lookInput.x * lookSensitivity;
        float lookVertical = lookInput.y * lookSensitivity;

        // Apply BOTH horizontal and vertical rotation to the CAMERA, not the Rigidbody
        yRotation += lookHorizontal;
        xRotation -= lookVertical;
        xRotation = Mathf.Clamp(xRotation, -90f, 90f);

        fpCam.localRotation = Quaternion.Euler(xRotation, yRotation, 0f);
    }

    void FixedUpdate()
    {
        // Calculate movement relative to where the CAMERA is currently looking
        Vector3 forward = fpCam.forward;
        Vector3 right = fpCam.right;
        
        // Flatten the vectors so you don't fly into the sky when looking up
        forward.y = 0f;
        right.y = 0f;
        forward.Normalize();
        right.Normalize();

        Vector3 movement = (forward * moveInput.y + right * moveInput.x) * moveSpeed;

        // Move the Rigidbody
        rb.MovePosition(rb.position + movement * Time.fixedDeltaTime);
        
        // Note: Your original code set linearVelocity to zero every frame, which 
        // cancels gravity. If your player isn't falling, remove this next line:
        rb.linearVelocity = Vector3.zero; 
    }

    void OnAction()
    {
        if (currentInteract != null)
        {
            currentInteract.Interact();
        }
    }

    public void SetInteract(HubInteractor interactable, string message)
    {
        currentInteract = interactable;
        //interactMessage.enabled = true;
        //interactMessage.text = message;
    }

    public void UnsetInteract()
    {
        currentInteract = null;
        //interactMessage.enabled = false;
    }
}