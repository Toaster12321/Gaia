using UnityEngine;
using UnityEngine.InputSystem;

public class UIManager : MonoBehaviour
{
    public static string interactText;
    public static bool uiActive;

    [SerializeField] GameObject interactTextBox;
    [SerializeField] GameObject interactionCrosshair;
    [SerializeField] GameObject pauseMenu;
    private CutsceneManager cutsceneManager;


    public bool inventoryOpen = false;
    private InputAction _menuOpenAction;
    private InputAction _menuCloseAction;
    public static UIManager instance;

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        _menuOpenAction = FirstPersonController.playerInput.actions["OpenMenu"];
        _menuCloseAction = FirstPersonController.playerInput.actions["CloseMenu"];
        cutsceneManager = FindAnyObjectByType<CutsceneManager>();
    }
    private void Start()
    {
        HidePauseMenu();
    }

    void Update()
    {
        //INTERACTIONS
        if (uiActive == true) //set in different scripts (camera raycast)
        {
            interactTextBox.SetActive(true); //show UI text
            interactionCrosshair.SetActive(true);
            interactTextBox.GetComponent<TMPro.TMP_Text>().text = interactText;
        }
        else
        {
            interactTextBox.SetActive(false);
            interactionCrosshair.SetActive(false);
        }

    }

    public void PauseGame()
    {
        inventoryOpen = true;
        PauseManager.instance.PauseGame();
        pauseMenu.SetActive(true);
        Cursor.lockState = CursorLockMode.None;//unlock and show cursor
        Cursor.visible = true;
    }

    public void UnpauseGame()
    {
        inventoryOpen = false;
        PauseManager.instance.UnpauseGame();
        InventoryManager.instance.OnInventoryClosed();
        pauseMenu.SetActive(false);
        Cursor.lockState = CursorLockMode.Locked;//lock and hide cursor
        Cursor.visible = false;
    }

    public void HidePauseMenu()
    {
        interactTextBox.SetActive(false);
        interactionCrosshair.SetActive(false);
        pauseMenu.SetActive(false);
        print("hiding Pause menu");
    }

    private void OnMenuOpen(InputAction.CallbackContext ctx)
    {
        Debug.Log("menu open performed");
        if (!PauseManager.instance.isPaused && (cutsceneManager.cutsceneActive != true))
            PauseGame();
    }

    private void OnMenuClose(InputAction.CallbackContext ctx)
    {
        Debug.Log("menu closed performed");
        if (PauseManager.instance.isPaused)
            UnpauseGame();
    }


    private void OnEnable()
    {
        _menuOpenAction.performed += OnMenuOpen;
        _menuCloseAction.performed += OnMenuClose;
    }

    private void OnDisable()
    {
        _menuOpenAction.performed -= OnMenuOpen;
        _menuCloseAction.performed -= OnMenuClose;
    }
}
