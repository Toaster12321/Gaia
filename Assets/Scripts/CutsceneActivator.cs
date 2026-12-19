using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UIElements;
using static UnityEditor.Experimental.GraphView.GraphView;

public class CutsceneActivator : MonoBehaviour
{
    [SerializeField] private string cutsceneID;
    [SerializeField] private List<DialogueLines> dialogueLines;
    [SerializeField] private Transform playerCutscenePosition = null;
    [SerializeField] private bool playOnlyOnce = true;
    [SerializeField] private bool destroyAfterSeen = false;
    [SerializeField] private float timeDelay = 0f;

    [Header("Requirement Settings")]
    [SerializeField] private bool destroySceneOnEnter = true;
    [SerializeField] private bool itemNeeded = false;
    [SerializeField] private ItemData requiredItem;
    [SerializeField] private bool cutsceneRequired = false;
    [SerializeField] private string requiredCutsceneID;
    [SerializeField] private Pushback pushbackScript;

    [Header ("Camera Settings")]
    [SerializeField] private bool cameraSwitchOnStart = false;
    [SerializeField] private Camera secondCamera;
    [SerializeField] private bool secondCameraSwitch = false;
    [SerializeField] private Camera thirdCamera;

    [Header("Object Hide Settings")]
    [SerializeField] private bool hideObjectAfter = false;
    [SerializeField] private GameObject objectToHide;
    [Header("Object Activate Settings")]
    [SerializeField] private bool activateObjectAfter = false;
    [SerializeField] private EnemyStateMachine enemyToActivate;
    [SerializeField] private GameObject gameObjectToActivate;

    [Header("Player Show Settings")]
    [SerializeField] private bool hidePlayerOnStart = false;
    [SerializeField] private bool showPlayerAfter = false;
    [SerializeField] private bool flashlightOn = false;
    private Camera mainCamera;
    private int switchesRequest;
    private void Awake()
    {
        mainCamera = GameObject.FindWithTag("MainCamera").GetComponent<Camera>();
    }

    private void Start()
    {
        switchesRequest = 0;
        if (secondCamera != null)
            secondCamera.enabled = false;
        if (thirdCamera != null)
            thirdCamera.enabled = false;
        if (CutsceneManager.instance.finishedCutsceneList.Contains(cutsceneID) && destroyAfterSeen)
        {
            Destroy(gameObject);
            return;
        }

        if (gameObjectToActivate != null)
            gameObjectToActivate.SetActive(false);
    }

    private bool hasPlayedOnce = false;

    private void OnTriggerEnter(Collider other)
    {
        Player _player = other.GetComponent<Player>();
        if (_player == null)
            return;

        if (itemNeeded) //destroy blocking cutscene if item is already in inventory
        {
            if (InventoryManager.instance.CheckIfItemInInventory(requiredItem) && destroySceneOnEnter)
            {
                Destroy(gameObject);
                return;
            }
            else if (!InventoryManager.instance.CheckIfItemInInventory(requiredItem) && !destroySceneOnEnter)
                return;
        }
        if(cutsceneRequired)
        {
            if (CutsceneManager.instance.finishedCutsceneList.Contains(requiredCutsceneID) && destroySceneOnEnter)
            {
                Destroy(gameObject);
                return;
            }
        }

        if (playOnlyOnce && hasPlayedOnce)
            return;


        if (cameraSwitchOnStart)
            SwitchCameras(true);

        if (flashlightOn)
        {
            var playerFlashlight = FirstPersonController.instance.GetComponentInChildren<Flashlight>();
            playerFlashlight.GetComponentInChildren<Light>().enabled = true;
        }
            
        if (playerCutscenePosition != null)
        {
            FirstPersonController.instance.Teleport(playerCutscenePosition.position);
            FirstPersonController.instance.transform.rotation = playerCutscenePosition.rotation;
        }

        if (CutsceneManager.instance != null)
        {
            hasPlayedOnce = true;
            CutsceneManager.instance.StartCutscene(this, dialogueLines, timeDelay);
        }

    }

    private void SwitchCameras(bool useNewCamera)
    {
        mainCamera.enabled = !useNewCamera;
        secondCamera.enabled = useNewCamera;
    }

    public void SwitchCameraOnLine(CutsceneActivator targetActivator, bool useNewCamera)
    {
        if (targetActivator != this)
            return;
        if (switchesRequest % 2 == 1) //switches back to cam 2 if requested a second time in a cutscene, otherwise switches from cam 2 to 3
            useNewCamera = false;

        secondCamera.enabled = !useNewCamera;
        thirdCamera.enabled = useNewCamera;
        switchesRequest++;
    }

    private void OnCutsceneFinished(CutsceneActivator targetActivator)
    {
        if (targetActivator != this)
            return;

        if (!CutsceneManager.instance.finishedCutsceneList.Contains(cutsceneID) && destroyAfterSeen) //marks cutscene as seen for save if it needs to be destroyed
            CutsceneManager.instance.finishedCutsceneList.Add(cutsceneID);

        if (secondCamera != null && secondCamera.enabled)
        {
            mainCamera.enabled = true;
            secondCamera.enabled = false;
        }
        if (thirdCamera != null && thirdCamera.enabled)
        {
            mainCamera.enabled = true;
            thirdCamera.enabled = false;
        }
            
        if (itemNeeded)
        {
            if (InventoryManager.instance.CheckIfItemInInventory(requiredItem))
            {
                Destroy(gameObject);
                return;
            }

            if (pushbackScript != null)
                FirstPersonController.instance.Teleport(pushbackScript.playerPosition);
        }
        if (cutsceneRequired)
        {
            if (CutsceneManager.instance.finishedCutsceneList.Contains(requiredCutsceneID))
            {
                Destroy(gameObject);
                return;
            }

            if (pushbackScript != null)
                FirstPersonController.instance.Teleport(pushbackScript.playerPosition);
        }
    }

    private void HideObject(CutsceneActivator targetActivator)
    {
        if (targetActivator != this)
            return;

        objectToHide.SetActive(false);
    }

    private void ActivateObject(CutsceneActivator targetActivator)
    {
        if (targetActivator != this)
            return;

        if (enemyToActivate != null)
        {
            enemyToActivate.startInSleep = false;
            enemyToActivate.TransitionToState(EnemyStateMachine.EEnemyState.Idle);
        }

        if(gameObjectToActivate != null)
            gameObjectToActivate.SetActive(true);
            
    }
    private void HidePlayer(CutsceneActivator targetActivator)
    {
        if (targetActivator != this)
            return;

        FirstPersonController.instance.HidePlayer(true);
    }
    private void ShowPlayerAfter(CutsceneActivator targetActivator)
    {
        if (targetActivator != this)
            return;

        FirstPersonController.instance.HidePlayer(false);
    }

    private void OnEnable()
    {
        CutsceneManager.cutsceneFinished += OnCutsceneFinished;
        if (hideObjectAfter)
        {
            CutsceneManager.cutsceneFinished += HideObject;
        }
        if (hidePlayerOnStart)
        {
            CutsceneManager.cutsceneFinished += HidePlayer;
        }
        if (showPlayerAfter)
        {
            CutsceneManager.cutsceneFinished += ShowPlayerAfter;
        }
        if (activateObjectAfter)
        {
            CutsceneManager.cutsceneFinished += ActivateObject;
        }
        if (secondCameraSwitch)
        {
            CutsceneManager.cameraSwitchRequested += SwitchCameraOnLine;
        }
    }

    private void OnDisable()
    {
        CutsceneManager.cutsceneFinished -= OnCutsceneFinished;
        if (hideObjectAfter)
        {
            CutsceneManager.cutsceneFinished -= HideObject;
        }
        if (showPlayerAfter)
        {
            CutsceneManager.cutsceneFinished -= ShowPlayerAfter;
        }
        if (secondCameraSwitch)
        {
            CutsceneManager.cameraSwitchRequested -= SwitchCameraOnLine;
        }
    }
}
