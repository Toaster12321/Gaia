using GLTFast.Schema;
using NUnit.Framework;
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Image = UnityEngine.UI.Image;
using Random = UnityEngine.Random;
using Scene = UnityEngine.SceneManagement.Scene;

public class InventoryManager : MonoBehaviour
{
    public ItemGrid selectedItemGrid;
    public ItemGrid SelectedItemGrid { get => lastUsedGrid; 
        set 
        {
            lastUsedGrid = value; 
            inventoryHighlight.SetParent(value); //sets parent to selectedItemGrid whenever setting selectedItemGrid

            oldItemPosition = new Vector2Int(-999, -999); //reset oldItemPosition when grid is left and re-entered
        } }

    InventoryItem selectedItem;
    InventoryItem overlappedItem;

    RectTransform rectTransform;

    [SerializeField] List<ItemData> items;
    [SerializeField] GameObject itemPrefab;
    //[SerializeField] Transform canvasTransform;

    [Header("Save/Load Elements")] 
    [SerializeField] ItemGrid inventoryGrid;

    [Header("UI Pause Elements")]
    [SerializeField] UnityEngine.UI.Image itemImage;
    [SerializeField] TMP_Text itemName;
    [SerializeField] TMP_Text itemDesc;
    private UIManager uiManager;
    private InventoryHighlight inventoryHighlight;

    private Vector2Int originalItemPosition = new Vector2Int();
    private ItemGrid lastUsedGrid; //always store the last grid
    public static InventoryManager instance;
    public static event Action flashlightEquipped;


    private void Awake()
    {
        GameManager.Instance.InventoryManager = this;
        itemImage.enabled = false;
        itemName.text = string.Empty;
        itemDesc.text = string.Empty;
        inventoryHighlight = FindAnyObjectByType<InventoryHighlight>(FindObjectsInactive.Include);
        uiManager = FindAnyObjectByType<UIManager>();
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
    }

    private void Update()
    {
        if (uiManager.inventoryOpen)
        {
            ItemIconDrag();

            //if (Keyboard.current.qKey.wasPressedThisFrame)
            //{
            //    if (selectedItem == null)
            //        CreateRandomItem();
            //}

            //if (Keyboard.current.vKey.wasPressedThisFrame)
            //{
            //    InsertRandomItem();
            //}

            if (Keyboard.current.rKey.wasPressedThisFrame)
            {
                RotateItem();
            }

            if (selectedItemGrid == null)
            {
                inventoryHighlight.Show(false);
                return;
            }

            HandleHighlight();

            if (Mouse.current.leftButton.wasPressedThisFrame)
            {
                LeftMouseButtonPress();
            }
        }
    }

    private void RotateItem()
    {
        if (selectedItem == null)
            return;

        selectedItem.Rotate();

        //reset old position so highlight can switch to new grids when rotated
        oldItemPosition = new Vector2Int(-1, -1);

        if (selectedItemGrid != null) //must be hovering grid to highlight
        {
            HandleHighlight();
        }
    }

    //private void InsertRandomItem()
    //{
    //    if (selectedItemGrid == null)
    //        return;

    //    CreateRandomItem();
    //    InventoryItem itemToInsert = selectedItem;
    //    selectedItem = null;
    //    InsertItem(itemToInsert);
    //}

    public void InsertItem(InventoryItem itemToInsert)
    {
        Vector2Int? posOnGrid = selectedItemGrid.FindSpaceForObject(itemToInsert);

        if (posOnGrid == null) //no space on grid
        {
            print("no space");
            // HANDLE NO SPACE CLAUSE
            return;
        }

        selectedItemGrid.PlaceItemOnGrid(itemToInsert, posOnGrid.Value.x, posOnGrid.Value.y);
    }

    Vector2Int oldItemPosition;
    InventoryItem itemToHighlight;
    private void HandleHighlight()
    {
        Vector2Int positionOnGrid = GetTileGridPosition();

        if (oldItemPosition == positionOnGrid)
            return;

        oldItemPosition = positionOnGrid;
        if (selectedItem == null) //nothing is picked up
        {
            itemToHighlight = selectedItemGrid.GetItem(positionOnGrid.x, positionOnGrid.y); //get hovered item's location
            if (itemToHighlight != null) //if there is an item to highlight, show with same size as the item's width and height
            {
                inventoryHighlight.Show(true);
                inventoryHighlight.SetSize(itemToHighlight);
                inventoryHighlight.SetPosition(selectedItemGrid, itemToHighlight);

                ShowItemDetails(itemToHighlight, true);
            }
            else
            {
                inventoryHighlight.Show(false);
                ShowItemDetails(itemToHighlight, false);
            }
                
                
        }
        else //item is picked up
        {
            inventoryHighlight.Show(selectedItemGrid.BoundraryCheck( //boundrary check bool to make sure grids dont show outside of grid space
                positionOnGrid.x, 
                positionOnGrid.y, 
                selectedItem.WIDTH, 
                selectedItem.HEIGHT
                )); //show highlight on empty grids to show space taken up

            inventoryHighlight.SetSize(selectedItem);
            inventoryHighlight.SetPosition(selectedItemGrid, selectedItem, positionOnGrid.x, positionOnGrid.y);

            ShowItemDetails(selectedItem, true);
        }
    }

    private void ShowItemDetails(InventoryItem hoveredItem, bool status)
    {
        itemImage.enabled = status;
        itemName.enabled = status;
        itemDesc.enabled = status;

        if (status == true)
        {
            itemImage.sprite = hoveredItem.itemData.pauseDisplayIcon;
            itemName.text = hoveredItem.itemData.itemName;
            itemDesc.text = hoveredItem.itemData.itemDesc;
        }
        
    }

    //private void CreateRandomItem()
    //{
    //    InventoryItem inventoryItem = Instantiate(itemPrefab).GetComponent<InventoryItem>();
    //    selectedItem = inventoryItem;

    //    rectTransform = inventoryItem.GetComponent<RectTransform>();//sets the current item to always show above the canvas and any items on it
    //    rectTransform.SetParent(canvasTransform);
    //    rectTransform.SetAsLastSibling();

    //    int selectedItemID = Random.Range(0, items.Count);
    //    inventoryItem.Set(items[selectedItemID]);
    //}    

    public void AddItem(ItemData itemData) //add's picked up item to inventory
    {
        if (selectedItemGrid  == null)
            return; 

        InventoryItem inventoryItem = Instantiate(itemPrefab).GetComponent<InventoryItem>();
        inventoryItem.Set(itemData);
        InsertItem(inventoryItem);

        if (itemData.itemID.Equals("flashlight"))
            flashlightEquipped?.Invoke();
    }

    public bool CheckIfItemInInventory(ItemData item) //checks if an item is in inventory, reference from itemGrid
    {
        if (item == null)
            return false;

        if (selectedItemGrid.CheckIfItemInInventory(item))
            return true;

        return false;
    }

    public void GetItemTypeInInventory(ItemData.ItemType itemType) //checks if an item type is in inventory, reference from itemGrid
    {
        var passedItemType = itemType;
        selectedItemGrid.GetItemTypeInInventory(passedItemType);  
    }

    public void RemoveItemInInventory(ItemData item)
    {
        selectedItemGrid.DestroyItemInInventory(item);
        return;
    }

    private void LeftMouseButtonPress()
    {
        Vector2Int tileGridPosition = GetTileGridPosition();

        if (selectedItem == null) //if we dont have an item picked up, pick one up
        {
            PickUpItem(tileGridPosition);
        }
        else //otherwise an item is already picked up so place it at a location
        {
            PlaceItem(tileGridPosition);
        }
    }

    private Vector2Int GetTileGridPosition()
    {
        Vector2 cursorPosition = Mouse.current.position.ReadValue();

        if (selectedItem != null) //offsets cursor position based on item size when placing items
        {
            return selectedItemGrid.GetTileGridPosition(cursorPosition, selectedItem.WIDTH, selectedItem.HEIGHT);
        }

        return selectedItemGrid.GetTileGridPosition(cursorPosition);
    }

    private void PlaceItem(Vector2Int tileGridPosition)
    {
        bool placementAllowed = selectedItemGrid.PlaceItem(selectedItem, tileGridPosition.x, tileGridPosition.y, ref overlappedItem);
        if (placementAllowed)
        {
            selectedItem = null; //reset item
            if (overlappedItem != null) //if theres an overlapped item, pick up the item and set it to show on top of the canvas/item
            {
                selectedItem = overlappedItem;
                overlappedItem = null;
                rectTransform = selectedItem.GetComponent<RectTransform>();
                rectTransform.SetAsLastSibling();
            }
        } 

    }

    private void PickUpItem(Vector2Int tileGridPosition)
    {
        selectedItem = selectedItemGrid.PickUpItem(tileGridPosition.x, tileGridPosition.y);
        if (selectedItem != null)
        {
            originalItemPosition = new Vector2Int(selectedItem.onGridPositionX, selectedItem.onGridPositionY); //store the item's slot position where picked up
            rectTransform = selectedItem.GetComponent<RectTransform>(); //get transform of picked up item
        }
    }

    public void OnInventoryClosed() //when inventory is closed and an item is picked up, return it to original spot
    {
        if (selectedItem != null)
        {
            selectedItemGrid.ReturnItemToGrid(selectedItem, originalItemPosition);
            selectedItem = null;
        }

        inventoryHighlight.Show(false);
    }

    private void ItemIconDrag()
    {
        if (selectedItem != null) //if we have a picked up item move it with the cursor
            rectTransform.position = Mouse.current.position.ReadValue();
    }

    public void Save(ref InventorySaveData data) //passes in reference, not copy, to read and write data
    {
        data.itemList.Clear();

        List<InventoryItem> placedItems = inventoryGrid.GetPlacedItems();
        print("data saved");
        print(placedItems);
        foreach (InventoryItem item in placedItems)
        {
            SavedInventoryItem savedItem = new SavedInventoryItem
            {
                itemID = item.itemData.itemID,
                x = item.onGridPositionX,
                y = item.onGridPositionY,
                rotated = item.rotated
            };
            data.itemList.Add(savedItem);
        }
    }

    public void Load(InventorySaveData data)
    {
        inventoryGrid.ClearGrid();
        print("data loaded");
        foreach (SavedInventoryItem savedItem in data.itemList)
        {
            ItemData itemData = FindItemData(savedItem.itemID);

            if (itemData == null)
            {
                Debug.LogWarning($"Could not find item: {savedItem.itemID}");

                continue;
            }

            InventoryItem inventoryItem = Instantiate(itemPrefab).GetComponent<InventoryItem>();

            inventoryItem.Set(itemData);
            inventoryItem.SetRotation(savedItem.rotated);

            inventoryGrid.PlaceItemOnGrid(inventoryItem, savedItem.x, savedItem.y);
        }
    }

    private ItemData FindItemData(string itemID)
    {
        if (items == null)
            return null;

        foreach(ItemData item in items)
        {
            if(item != null && item.itemID == itemID)
            {
                return item;
            }
        }

        return null;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        inventoryHighlight = FindAnyObjectByType<InventoryHighlight>(FindObjectsInactive.Include);
        selectedItemGrid = FindAnyObjectByType<ItemGrid>(FindObjectsInactive.Include);
        inventoryGrid = selectedItemGrid;
        itemImage = GameObject.FindGameObjectWithTag("ItemImage").GetComponent<Image>();
        itemName = GameObject.FindGameObjectWithTag("ItemNameUI").GetComponent<TMPro.TMP_Text>();
        itemDesc = GameObject.FindGameObjectWithTag("ItemDescUI").GetComponent<TMPro.TMP_Text>();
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
[System.Serializable]
public class SavedInventoryItem
{
    public String itemID;
    public int x;
    public int y;
    public bool rotated;
}


[System.Serializable]
public class InventorySaveData
{
    public List<SavedInventoryItem> itemList = new List<SavedInventoryItem>();
}