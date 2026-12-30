using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerController : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float maxMoveSpeed = 3.0f;
    [SerializeField] private float acceleration = 0.2f;
    [SerializeField] private float braking = 0.2f;

    [Header("Jumping")]
    [SerializeField] private float jumpForce = 5.0f;
    [SerializeField] private float gravity = 15.0f;

    [Header("Camera Look")]
    [SerializeField] private float lookSensitivity = 0.1f;

    // Inputs
    private Vector2 moveInput;
    private bool jumpInput;

    // State
    private Vector3 moveVelocity;
    private bool isGrounded;

    // Camera
    private float camCurXRot;
    private Vector3 camHeadPos;

    // Components
    private Rigidbody rig;
    private Transform cam;

    void Awake ()
    {
        rig = GetComponent<Rigidbody>();

        cam = Camera.main.transform;
        camHeadPos = cam.localPosition;
        cam.transform.parent = null;

        Cursor.lockState = CursorLockMode.Locked;
    }

    void LateUpdate ()
    {
        CameraLook();
    }

    void FixedUpdate ()
    {
        Vector3 curVel = rig.linearVelocity;
        Vector3 targetVel = new Vector3(moveInput.x, 0, moveInput.y) * maxMoveSpeed;
        float velChangeRate = moveInput.sqrMagnitude > 0.0f ? acceleration : braking;

        moveVelocity = Vector3.Lerp(moveVelocity, targetVel, velChangeRate);

        Vector3 camForward = cam.forward;
        camForward.y = 0;
        camForward.Normalize();

        Vector3 currentVel = moveVelocity.x * cam.right + moveVelocity.z * camForward;
        currentVel.y = curVel.y;

        rig.linearVelocity = currentVel;

        // Gravity
        rig.AddForce(Vector3.down * gravity, ForceMode.Acceleration);

        // Jumping
        if(jumpInput && isGrounded)
        {
            isGrounded = false;
            rig.AddForce(Vector3.up * jumpForce, ForceMode.VelocityChange);
        }
    }

    void CameraLook ()
    {
        // Get the velocity of the mouse this frame.
        Vector2 lookInput = Mouse.current.delta.value;

        // Move the camera to the head position.
        cam.position = transform.TransformPoint(camHeadPos);

        // Pitch/yaw rotation.
        cam.eulerAngles += Vector3.up * lookInput.x * lookSensitivity;
        camCurXRot -= lookInput.y * lookSensitivity;
        camCurXRot = Mathf.Clamp(camCurXRot, -85, 85);
        cam.eulerAngles = new Vector3(camCurXRot, cam.eulerAngles.y, 0);
    }

    void OnCollisionEnter (Collision collision)
    {
        for(int i = 0; i < collision.contactCount; i++)
        {
            Vector3 normal = collision.GetContact(i).normal;

            if(Vector3.Dot(Vector3.up, normal) > 0.8f)
            {
                isGrounded = true;
                return;
            }
        }
    }

    #region Input Event Listeners

    public void OnMoveInput (InputAction.CallbackContext ctx)
    {
        moveInput = ctx.ReadValue<Vector2>();
    }

    public void OnJumpInput (InputAction.CallbackContext ctx)
    {
        jumpInput = ctx.ReadValueAsButton();
    }

    #endregion
}
