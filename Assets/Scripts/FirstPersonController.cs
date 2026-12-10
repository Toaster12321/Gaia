using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class FirstPersonController : MonoBehaviour
{
    public static FirstPersonController instance;
    public static PlayerInput playerInput;
    public bool canMove = true; //can the player move
    public bool isDashing = false;
    public bool dashCoolingDown = false;
    public bool MenuOpenInput { get; private set; }
    public bool MenuCloseInput { get; private set; }

    [Header("Movement Parameters")]
    [SerializeField] private float walkSpeed = 3f;
    [SerializeField] private float dashCooldown = 4f;
    [SerializeField] private float dashDuration = 6f;
    [SerializeField] private float gravity = 30.0f;
    [SerializeField] private AudioSource walking;
    [SerializeField] private AudioSource outOfBreath;
    private Animator playerAnimator;

    [Header("Look Parameters")]
    [SerializeField, Range(0.1f, 10)] private float lookSpeedX = 2.0f;//speed at which the camera moves in x and y directions
    [SerializeField, Range(0.1f, 10)] private float lookSpeedY = 2.0f;
    [SerializeField, Range(1, 180)] private float UpperLockLimit = 80.0f;//how many degrees we can look directly up/down before the camera stops moving
    [SerializeField, Range(1, 180)] private float LowerLockLimit = 80.0f;

    private Camera playerCamera;
    private CharacterController characterController;
    private AudioListener audioListener;

    private Vector3 moveDirection;
    private Vector2 currentInput;
    private Vector2 cameraInput;

    private float rotationX = 0;
    private float dashTime = 0f;
    private float lastDashTime = -Mathf.Infinity;

    private InputAction moveInput; //references for input system controls
    private InputAction lookInput;
    private InputAction weaponSwitchInput;
    [SerializeField] private SkinnedMeshRenderer[] renderers;
    private InputAction sprintAction;



    void Awake()
    {
        Debug.Log($"Player created in scene: {gameObject.scene.name}", gameObject);

        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        GameManager.Instance.FirstPersonController = this;
        playerAnimator = GetComponentInChildren<Animator>();
        playerInput = GetComponent<PlayerInput>(); 
        playerCamera = GetComponentInChildren<Camera>(); //assign references
        characterController = GetComponent<CharacterController>();
        sprintAction = playerInput.actions["Sprint"];
        audioListener = GetComponentInChildren<AudioListener>();

        moveInput = playerInput.actions["Move"];
        lookInput = playerInput.actions["Look"];
        weaponSwitchInput = playerInput.actions["WeaponSwitch"];

        Cursor.lockState = CursorLockMode.Locked;//lock and hide cursor
        Cursor.visible = false;

        DontDestroyOnLoad(gameObject);
    }

    
    void Update()
    {
        if (canMove) //if we can move run each function per frame
        {   
            HandleMovementInput();
            HandleMouseLook();
            ApplyFinalMovement();
            footstepsWalking();
        }
        
        if(isDashing) //start dash timer
            dashTime += Time.deltaTime;

        if (Time.time >= lastDashTime + dashCooldown)//reset cooldown for dash
            dashCoolingDown = false;
    }

    private void HandleMovementInput()
    {
        currentInput = (moveInput.ReadValue<Vector2>()).normalized * walkSpeed; //reads up,down,left,right movement for walk speed (normalize so diag movement isnt faster)
        if (sprintAction.IsPressed() && isDashing == false && !dashCoolingDown && currentInput != Vector2.zero)//while shift is held, dash cooldown is over and we are moving a direction
        {
            walking.pitch = 1.6f; //speed up playback if running
            walkSpeed *= 2; //press shift to double move speed
            isDashing = true;
            playerAnimator.speed = 1.5f;
        }

        if ((!sprintAction.IsPressed() || currentInput == Vector2.zero) && isDashing) 
        {
            walking.pitch = 0.8f; //reset pitch to normal walking playback
            dashTime = 0f; //reset dash time and move speed
            walkSpeed /= 2;
            isDashing = false;
            playerAnimator.speed = 1f;
        }
        else if (dashTime >= dashDuration)
        {
            outOfBreath.Play(); //play SFX
            walking.pitch = 0.8f;
            dashCoolingDown = true;
            dashTime = 0f; //reset dash time and move speed
            walkSpeed /= 2;
            lastDashTime = Time.time; //store last dashed for 4s cooldown
            isDashing = false;
            playerAnimator.speed = 1f;
        }

        float moveDirectionY = moveDirection.y;
        moveDirection = (transform.forward * currentInput.y) + (transform.right * currentInput.x); //sets movedirection.y to our forward direction based on left/right movement and the right direction based on the up/down movement
        moveDirection.y = moveDirectionY;//assign new value of move direction
    }

    private void HandleMouseLook()
    {
        cameraInput = lookInput.ReadValue<Vector2>();//reads mouse movement as vector2 for camera speed

        rotationX -= cameraInput.y * lookSpeedY; //rotates in the x direction along the y axis
        rotationX = Mathf.Clamp(rotationX, -UpperLockLimit, LowerLockLimit); //locks rotation x to -80 and 80 degrees

        playerCamera.transform.localRotation = Quaternion.Euler(rotationX, 0, 0); //transform player camera for up and down direction
        transform.rotation *= Quaternion.Euler(0, cameraInput.x * lookSpeedX, 0); //transforms game object for left and right direction

    }

    private void ApplyFinalMovement()
    {
        if(!characterController.isGrounded) 
            moveDirection.y -= gravity * Time.deltaTime; //if we are in the sky appply gravity each frame

        characterController.Move(moveDirection * Time.deltaTime);//move the character controller in a direction each frame
    }

    private void footstepsWalking()
    {

        bool isMoving = currentInput != Vector2.zero; //bool for movement 
        bool isGrounded = characterController.isGrounded;

        if (isMoving && isGrounded && !walking.isPlaying) //play footsteps when walking and not dashing
        {
            walking.Play();
            playerAnimator.SetBool("walking", true);
        }
        else if ( (!isMoving || !isGrounded) && walking.isPlaying)
        { 
            walking.Stop();
            playerAnimator.SetBool("walking", false);
        }
    }

    public void StopWalkingSFX() //resets all walking + SFX to an idle state
    {
        if (walking != null)
        {
            walking.Stop();
            walking.pitch = 1f;
        }

        if (isDashing)
            walkSpeed /= 2f;

        playerAnimator.SetBool("walking", false);
        isDashing = false;
        dashCoolingDown = false;
        dashTime = 0f;

        currentInput = Vector2.zero;
        moveDirection.x = 0f;
        moveDirection.y = 0f;
    }

    public void HidePlayer(bool hidden)
    {
        if (CutsceneManager.instance.finishedCutsceneList.Contains("SC_01"))
            return;
        foreach (SkinnedMeshRenderer r in renderers)
        {
            r.enabled = !hidden;
        }
    }

    public void Teleport(Vector3 position)
    {
        transform.position = position;

        moveDirection = Vector3.zero;
        currentInput = Vector2.zero;
        dashTime = 0f;
        isDashing = false;
        dashCoolingDown = false;

        Physics.SyncTransforms();
    }

    private void OnEnable() //enable controls
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable() //disable controls
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name == "MainMenu")
            audioListener.enabled = false;
        else
            audioListener.enabled = true;

    }

    public void Save(ref PlayerSaveData data) //passes in reference, not copy, to read and write data
    {
        data.position = transform.position; //save player's current position
    }

    public void Load(PlayerSaveData data)
    {
        characterController.enabled = false; //loads player position and resets all movement variables
        Teleport(data.position);

        characterController.enabled = true;
    }

}

[System.Serializable]
public struct PlayerSaveData //struct makes a default value for position to obtain
{
    public Vector3 position;
}