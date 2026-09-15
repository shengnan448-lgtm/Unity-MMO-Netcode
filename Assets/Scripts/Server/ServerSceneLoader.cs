using JKFrame;
using UnityEngine;
using UnityEngine.SceneManagement;

#if UNITY_SERVER || UNITY_EDITOR
public class ServerSceneLoader : MonoBehaviour
{
    public void LoadGameScene()
    {
        Debug.Log("ServerSceneLoader: Loading GameScene additively...");
        
        DontDestroyOnLoad(NetManager.Instance.gameObject);
        DontDestroyOnLoad(gameObject);
        
        SceneManager.sceneLoaded += OnSceneLoaded;
        SceneManager.LoadScene("GameScene", LoadSceneMode.Additive);
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        
        Debug.Log("ServerSceneLoader: GameScene loaded, removing client-only components...");
        
        RemoveClientOnlyComponents();
        
        Debug.Log("ServerSceneLoader: Activating GameScene...");
        SceneManager.SetActiveScene(scene);
        
        EventSystem.TypeEventTrigger(new GameSceneLanunchEvent());
        
        Debug.Log("ServerSceneLoader: GameScene setup complete!");
    }

    private void RemoveClientOnlyComponents()
    {
        GameObject[] allObjects = FindObjectsOfType<GameObject>(true);
        
        foreach (GameObject obj in allObjects)
        {
            RemoveHotUpdateComponents(obj);
        }
    }

    private void RemoveHotUpdateComponents(GameObject obj)
    {
        MonoBehaviour[] monoBehaviours = obj.GetComponents<MonoBehaviour>();
        
        foreach (MonoBehaviour mb in monoBehaviours)
        {
            if (mb != null)
            {
                string assemblyName = mb.GetType().Assembly.GetName().Name;
                
                if (assemblyName == "HotUpdate" || 
                    assemblyName.StartsWith("HotUpdate."))
                {
                    Destroy(mb);
                    Debug.Log($"Removed client-only component {mb.GetType().Name} from {obj.name}");
                }
            }
        }
        
        Transform[] children = obj.GetComponentsInChildren<Transform>(true);
        foreach (Transform child in children)
        {
            if (child != obj.transform)
            {
                RemoveHotUpdateComponents(child.gameObject);
            }
        }
    }
}
#endif