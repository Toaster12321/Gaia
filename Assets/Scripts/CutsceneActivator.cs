using System.Collections.Generic;
using UnityEngine;
using static UnityEditor.Experimental.GraphView.GraphView;

public class CutsceneActivator : MonoBehaviour
{
    [SerializeField] private List<DialogueLines> dialogueLines;
    [SerializeField] private CutsceneManager cutsceneManager;
    [SerializeField] private bool playOnlyOnce = true;
    [SerializeField] private float timeDelay = 0f;

    [Header ("Camera Settings")]
    [SerializeField] private bool cameraSwitchOnStart = false;
    [SerializeField] private Camera originalCamera;
    [SerializeField] private Camera secondCamera;
    [SerializeField] private bool secondCameraSwitch = false;
    [SerializeField] private Camera thirdCamera;

    [Header("Object Hide Settings")]
    [SerializeField] private bool hideObjectAfter = false;
    [SerializeField] private GameObject objectToHide;

    [Header("Player Show Settings")]
    [SerializeField] private bool showPlayerAfter = false;


    private void Start()
    {
        if (secondCamera != null)
            secondCamera.enabled = false;
        if (thirdCamera != null)
            thirdCamera.enabled = false;
    }

    private bool hasPlayedOnce = false;

    private void OnTriggerEnter(Collider other)
    {
        Player _player = other.GetComponent<Player>();
        if (_player == null)
            return;

        if (playOnlyOnce && hasPlayedOnce)
            return;


        if (cameraSwitchOnStart)
             SwitchCameras(true);

        if (cutsceneManager != null )
        {
            hasPlayedOnce = true;
            cutsceneManager.StartCutscene(this, dialogueLines, timeDelay);
            EnemyManager.instance.PauseEnemies(true);
        }
    }

    private void SwitchCameras(bool useNewCamera)
    {
        originalCamera.enabled = !useNewCamera;
        secondCamera.enabled = useNewCamera;
    }

    public void SwitchCameraOnLine(CutsceneActivator targetActivator, bool useNewCamera)
    {
        if (targetActivator != this)
            return;

        secondCamera.enabled = !useNewCamera;
        thirdCamera.enabled = useNewCamera;
    }

    private void OnCutsceneFinished()
    {
        if (secondCamera != null && secondCamera.enabled)
        {
            originalCamera.enabled = true;
            secondCamera.enabled = false;
        }
        if (thirdCamera != null && thirdCamera.enabled)
        {
            originalCamera.enabled = true;
            thirdCamera.enabled = false;
        }
            

        EnemyManager.instance.PauseEnemies(false);
    }

    private void HideObject()
    {
        objectToHide.SetActive(false);
    }

    private void ShowPlayerAfter()
    {
        FirstPersonController.instance.HidePlayer(false);
    }

    private void OnEnable()
    {
        if (cameraSwitchOnStart)
        {
            CutsceneManager.cutsceneFinished += OnCutsceneFinished;
        }
        if (hideObjectAfter)
        {
            CutsceneManager.cutsceneFinished += HideObject;
        }
        if(showPlayerAfter)
        {
            CutsceneManager.cutsceneFinished += ShowPlayerAfter;
        }
        if(secondCameraSwitch)
        {
            CutsceneManager.cameraSwitchRequested += SwitchCameraOnLine;
        }
    }

    private void OnDisable()
    {
        if (cameraSwitchOnStart)
        {
            CutsceneManager.cutsceneFinished -= OnCutsceneFinished;
        }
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
