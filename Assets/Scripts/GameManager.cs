using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    private static GameManager instance;
    public static GameManager Instance
    {
        get
        {
#if UNITY_EDITOR
            if (!Application.isPlaying)
            {
                return null;
            }

            if (instance == null )
            {
                Instantiate(Resources.Load<GameManager>("GameManager"));
            }

#endif
            return instance;

        }
    }

    public FirstPersonController FirstPersonController { get; set; }
    public InventoryManager InventoryManager { get; set; }
    public EnemyManager EnemyManager { get; set; }
    public SpawnManager SpawnManager { get; set; }
    public CutsceneManager CutsceneManager { get; set; }

    public void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);
    }
    
    public void SaveGame() //BUTTON EVENT
    {
        SaveManager.Save();
    }   
    
    public void LoadGame() //BUTTON EVENT
    {
        SaveManager.Load();
    }

    public void ReturnToTitle()
    {
        SceneManager.LoadSceneAsync(0);
    }

    private void OnDestroy()
    {
        if (instance == this)
            instance = null;
    }
}
