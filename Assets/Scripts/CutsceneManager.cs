using NUnit.Framework;
using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEditor.Timeline.Actions;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class CutsceneManager : MonoBehaviour
{
    [Header("UI Elements")]
    [SerializeField] private GameObject dialoguePrefab;
    private GameObject dialogueUI;
    private GameObject noteUI;
    private TMP_Text characterNamePlate;
    private TMP_Text dialogueText;
    private TMP_Text noteTextLabel;
    public static event Action<CutsceneActivator> cutsceneFinished;
    public static event Action<CutsceneActivator, bool> cameraSwitchRequested;
    public static CutsceneManager instance;
    public List<string> finishedCutsceneList = new List<string>(); //stores which cutscenes have been seen in game

    public bool cutsceneActive = false;


    [Header("Note UI Elements")]
    [SerializeField] private GameObject noteUIPrefab;


    private List<DialogueLines> currentLines;
    private int currentLineIndex;
    private Coroutine typingRoutine;
    private InputAction continueAction;
    private InputAction clickAction;
    private bool textActive = false;
    private bool showingNote = false;
    private string fullLineText;
    private CutsceneActivator currentActivator;
    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);
        GameManager.Instance.CutsceneManager = this;
    }


    private void Start()
    {
        RefreshDialogueUI();  
    }

    private void Update()
    {
        if (!cutsceneActive)
        {
            continueAction.performed -= ContinueDialogue;
            clickAction.performed -= ContinueDialogue;
        }
        else
        {
            if (showingNote)
                return;

            continueAction.performed += ContinueDialogue;
            clickAction.performed += ContinueDialogue;
        }

        if (showingNote)
        {
            continueAction.performed += HideNoteUI;
            clickAction.performed += HideNoteUI;
        }
        else if(!showingNote)
        {
            continueAction.performed -= HideNoteUI;
            clickAction.performed -= HideNoteUI;
        }
    }

    public void StartCutscene(CutsceneActivator activator, List<DialogueLines> dialogueLines, float _timeDelay)
    {
        if (dialogueLines == null || dialogueLines.Count == 0)
            return;

        currentActivator = activator;
        currentLines = dialogueLines;
        currentLineIndex = 0;
        dialogueUI.SetActive(false);
        FirstPersonController.instance.canMove = false;
        FirstPersonController.instance.StopWalkingSFX();
        EnemyManager.instance.PauseEnemies(true);

        StartCoroutine(BeginCutscene(_timeDelay));
    }

    private IEnumerator BeginCutscene(float delay)
    {
        yield return new WaitForSeconds(delay);

        PauseManager.instance.PauseDuringText();
        cutsceneActive = true;
        dialogueUI.SetActive(true);
        print(dialogueUI.activeSelf);
        ShowCurrentLine();
    }

    private void ShowCurrentLine()
    {
        DialogueLines currentDialogue = currentLines[currentLineIndex];
        DialogueLines.CharacterName charName = currentDialogue.characterName;
        float textSpeed = currentDialogue.textSpeed;
        characterNamePlate.text = charName.NameString();
        fullLineText = currentDialogue.lineText;
        bool cameraSwitch = currentDialogue.cameraSwitchOnLine;

        if (typingRoutine != null)
            StopCoroutine(typingRoutine);

        if (cameraSwitch)
            cameraSwitchRequested?.Invoke(currentActivator, true);

        typingRoutine = StartCoroutine(TypeLine(textSpeed));
    }

    private IEnumerator TypeLine(float textSpeed)
    {
        textActive = true;
        dialogueText.text = "";

        foreach (char character in fullLineText)
        {
            dialogueText.text += character;
            yield return new WaitForSeconds(1f / textSpeed);
        }

        textActive = false;
        typingRoutine = null;
    }

    private void ContinueDialogue(InputAction.CallbackContext ctx)
    {
        if(textActive)
        {
            FinishDialogueLine();
            return;
        }

        currentLineIndex++;

        if (currentLineIndex >= currentLines.Count)
            EndCutscene();
        else
            ShowCurrentLine();

    }

    private void FinishDialogueLine()
    {
        if (typingRoutine != null)
            StopCoroutine(typingRoutine);

        dialogueText.text = fullLineText;
        textActive = false;
        typingRoutine = null;
    }


    private void EndCutscene()
    {
        PauseManager.instance.UnpauseDuringText();
        EnemyManager.instance.PauseEnemies(false);
        cutsceneActive = false;
        currentLines = null;
        dialogueUI.SetActive(false);
        cutsceneFinished?.Invoke(currentActivator);
        currentActivator = null;
        StopAllCoroutines();
    }

    public void ShowNoteUI(string text)
    {
        Debug.Log($"ShowNoteUI: manager {GetEntityId()}, label is valid: {noteTextLabel != null}");
        noteTextLabel.text = text;
        noteUI.SetActive(true);
        showingNote = true;
        PauseManager.instance.PauseDuringText();
    }

    public void HideNoteUI(InputAction.CallbackContext ctx)
    {
        noteUI.SetActive(false);
        showingNote = false;
        PauseManager.instance.UnpauseDuringText();
    }

    public void Save(ref CutsceneSaveData data)
    {
        data.destroyedCutscenes.Clear(); //clear previous list then append to save data

        foreach (string cutsceneID in finishedCutsceneList)
        {
            data.destroyedCutscenes.Add(cutsceneID);
        }
    }

    public void Load(CutsceneSaveData data)
    {
        foreach (string cutsceneID in data.destroyedCutscenes) //store data from saved list to in-game cutscene list
        {
            if (!finishedCutsceneList.Contains(cutsceneID))
                finishedCutsceneList.Add(cutsceneID);
        }
    }

    private void RefreshDialogueUI()
    {

        continueAction = FirstPersonController.playerInput.actions["Continue"];
        clickAction = FirstPersonController.playerInput.actions["Click"];

        GameObject canvas = GameObject.FindGameObjectWithTag("MainCanvas");
        dialogueUI = Instantiate(dialoguePrefab, canvas.transform);
        noteUI = Instantiate(noteUIPrefab, canvas.transform);

        var texts = dialogueUI.GetComponentsInChildren<TMP_Text>(true);
        characterNamePlate = texts[1];
        dialogueText = texts[0];
        noteTextLabel = noteUI.GetComponentInChildren<TMP_Text>(true);
        if (noteTextLabel == null)
        {
            Debug.LogError($"PrepareNoteUI: no TMP_Text under {noteUI.name}.");
        }

        dialogueUI.SetActive(false); //hide UI
        noteUI.SetActive(false);
        showingNote = false;
        PauseManager.instance.UnpauseDuringText();

    }
    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        RefreshDialogueUI();
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }
}

[System.Serializable] //class that stores destroyedCutscenes list to be translated to JSON
public class CutsceneSaveData
{
    public List<string> destroyedCutscenes = new List<string>();
}