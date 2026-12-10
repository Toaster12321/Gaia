using Mono.Cecil;
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public class InteractObject : MonoBehaviour
{
    public enum InteractObjectType
    {
        Door,
        Switch,
        PickableItem,
        AmmoRefill,
        Dialogue,
        Computer,
        Note
    }

    [SerializeField] public InteractObjectType objectType;
    [SerializeField] private string screenText;

    [Header("Door")]
    [SerializeField] private Animator objectAnimator;
    [SerializeField] private bool flippedDoor;
    [SerializeField] private bool lockedDoor;
    [SerializeField] private bool XComparison; //choose x or z based on arrows in editor on open/close object to compare player position to 
    [SerializeField] private bool ZComparison;
    [SerializeField] private AudioSource lockedSFX;
    [SerializeField] private AudioSource unlockedSFX;
    [SerializeField] private ItemData keyItem;

    [Header("Light Switch")]
    [SerializeField] private GameObject lightObject;
    [SerializeField] private Material emissiveMaterial;

    [Header("Pickable Item")]
    public ItemData itemResource;

    [Header("Ammo Refill")]
    [SerializeField] private Revolver gun;
    [SerializeField] private GameObject ammoPlant;
    [SerializeField] private int ammoGiven;
    [SerializeField] private GameObject plantedSeed;
    [SerializeField] private ItemData seedItem;
    [SerializeField] private ItemData waterItem;

    [Header("Dialogue/Note Object")]
    [SerializeField] private List<DialogueLines> dialogueLines;

    [Header("Note Object")]
    [SerializeField] private string noteText;
    [SerializeField] private TMP_Text noteTextbox;


    private ComputerScreen computerScreen;
    private bool ammoTaken = false;
    private bool seedPlanted = false;

    private bool isOpen = false;
    private bool isOn = false;

    private bool interactedOnce = false;
    private String returnText = "";
    private CutsceneManager cutsceneManager;
    private void Awake()
    {
        cutsceneManager = FindAnyObjectByType<CutsceneManager>();
    }

    public void Start()
    {
        if (objectType == InteractObjectType.Computer)
            computerScreen = GetComponent<ComputerScreen>();

        if (objectType == InteractObjectType.Switch)
            emissiveMaterial.DisableKeyword("_EMISSION");

        if (flippedDoor)
            objectAnimator.SetBool("flipped", true);
    }
    public string GetInteractText()
    {
        if (objectType == InteractObjectType.AmmoRefill) //change on screen prompts depending on ammo plant state
        {
            if (!ammoTaken)
                return "Refill? (E)";

            if (InventoryManager.instance.CheckIfItemInInventory(seedItem) && seedPlanted == false)
                return "Plant? (E)";

            if (InventoryManager.instance.CheckIfItemInInventory(waterItem) && seedPlanted == true)
                return "Water? (E)";

            return "";

        }

        if (objectType == InteractObjectType.Door && lockedDoor)
            if (interactedOnce)
                return returnText;


        return screenText;
    }

    public void OpenClose()
    {
        if (lockedDoor)
        {
            if (InventoryManager.instance.CheckIfItemInInventory(keyItem) && lockedDoor)
            {
                lockedDoor = false;
                returnText = "Interact (E)";
                unlockedSFX.Play();
                InventoryManager.instance.RemoveItemInInventory(keyItem);
                return;
            }
            lockedSFX.Play();
            interactedOnce = true;
            returnText = "Interact(Locked) (E)";
            return;
        }    
        isOpen = !isOpen; //set is open to the opposite of what it previously was (always started closed -> false)

        Vector3 localPlayerPos = transform.InverseTransformPoint(FirstPersonController.instance.transform.position); //gets the players transform in local space
        if (!flippedDoor)
        {
            if (XComparison) //compare x axis
            {
                if ((localPlayerPos.x > 0 || objectAnimator.GetBool("openObject")) && objectAnimator.GetBool("openObjectInside") != true) //if the player is above 0 we are outside, if we triggered a bool play "close" in the animation state tree regardless of comparison
                {
                    objectAnimator.SetBool("openObject", isOpen);
                }
                else //else we are inside so play inside open/close animations
                {
                    objectAnimator.SetBool("openObjectInside", isOpen); //play close or open animation based on the bool
                }
            }
            else if (ZComparison) //compare z axis
            {
                if ((localPlayerPos.z > 0 || objectAnimator.GetBool("openObject")) && objectAnimator.GetBool("openObjectInside") != true)
                {
                    objectAnimator.SetBool("openObject", isOpen);
                }
                else
                {
                    objectAnimator.SetBool("openObjectInside", isOpen);

                }
            }
            else
            {
                objectAnimator.SetBool("openObject", isOpen);
            }
        }
        else if (flippedDoor)
        {
            print(localPlayerPos);
            if ((localPlayerPos.x > 0 || objectAnimator.GetBool("openObject")) && objectAnimator.GetBool("openObjectInside") != true) //if the player is above 0 we are outside, if we triggered a bool play "close" in the animation state tree regardless of comparison
            {
                objectAnimator.SetBool("openObject", isOpen);
            }
            else //else we are inside so play inside open/close animations
            {
                objectAnimator.SetBool("openObjectInside", isOpen); //play close or open animation based on the bool
            }
        }
        
    }

    public void TurnOnOff()
    {
        isOn = !isOn; //set is on to the opposite of what it previously was (always started off -> on(true))
        var light = lightObject.GetComponent<Light>();
        light.enabled = isOn;

        if (light.enabled)
            emissiveMaterial.EnableKeyword("_EMISSION");
        else
            emissiveMaterial.DisableKeyword("_EMISSION");
    }    

    public void AddItemToInventory()
    {
        InventoryManager.instance.AddItem(itemResource);
        Destroy(gameObject);
    }

    public void AmmoRefill()
    {
        if (!ammoTaken) //destroy ammo plant and give ammo when pressed
        {
            gun.reserveAmmoCount += ammoGiven;
            ammoTaken = true;
            ammoPlant.SetActive(false);
            return;
        }

        if (ammoTaken)
        {
            if (InventoryManager.instance.CheckIfItemInInventory(seedItem) && !seedPlanted) //if we have the item (seed) in inventory show the seed in game
            {
                plantedSeed.SetActive(true);
                seedPlanted = true;
                InventoryManager.instance.RemoveItemInInventory(seedItem);
            }
            else if(InventoryManager.instance.CheckIfItemInInventory(waterItem) && seedPlanted)
            {
                ammoPlant.SetActive(true);
                plantedSeed.SetActive(false);
                ammoTaken = false;
                seedPlanted = false;
                InventoryManager.instance.RemoveItemInInventory(waterItem);
            }
            return;
        }
    }

    public void StartDialogue()
    {
        cutsceneManager.StartCutscene(null, dialogueLines, 0);
    }

    public void ShowComputerScreen()
    {
        computerScreen.InteractScreen();
    }

    public void ShowNote()
    {
        noteTextbox.text = noteText;
        cutsceneManager.ShowNoteUI();
    }
}