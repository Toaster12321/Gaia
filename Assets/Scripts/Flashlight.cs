using System;
using UnityEditor.Timeline.Actions;
using UnityEngine;
using UnityEngine.InputSystem;

public class Flashlight : MonoBehaviour
{
    public ItemData flashlightData;
    public Light lightSource;
    private InputAction toggleAction;

    private void Awake()
    {
        toggleAction = FirstPersonController.playerInput.actions["Flashlight"];
    }
    private void Start()
    {
        if (InventoryManager.instance.CheckIfItemInInventory(flashlightData) && lightSource.enabled)
        {
            lightSource.enabled = true;
        }
        else
        {
            lightSource.enabled = false;
        }
    }
    private void ToggleFlashlight(InputAction.CallbackContext ctx)
    {
        if (InventoryManager.instance.CheckIfItemInInventory(flashlightData) && !lightSource.enabled)
        {
            print("flashlight in inventory");
            lightSource.enabled = true;
            return;
        }    
        if (InventoryManager.instance.CheckIfItemInInventory(flashlightData) && lightSource.enabled)
        {
            print("flashlight in inventory, light source enabled");
            lightSource.enabled = false;
            return;
        }
    }

    private void OnEnable()
    {
        toggleAction.performed += ToggleFlashlight;
    }

    private void OnDisable()
    {
        toggleAction.performed -= ToggleFlashlight;
    }
}
