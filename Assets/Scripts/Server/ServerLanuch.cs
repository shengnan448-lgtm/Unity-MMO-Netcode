using UnityEngine;
using UnityEngine.SceneManagement;
using Unity.Netcode.Transports.UTP;

public class ServerLanuch : MonoBehaviour
{
    void Start()
    {
        Application.targetFrameRate = 30;
        Debug.Log("=== ServerLanuch Start ===");
        
        try
        {
            InitServers();
            
#if UNITY_SERVER || UNITY_EDITOR
            ServerSceneLoader sceneLoader = FindObjectOfType<ServerSceneLoader>();
            if (sceneLoader != null)
            {
                Debug.Log("Found ServerSceneLoader, loading GameScene...");
                sceneLoader.LoadGameScene();
            }
            else
            {
                Debug.LogError("ServerSceneLoader not found! Loading GameScene directly.");
                SceneManager.LoadScene("GameScene");
            }
#else
            Debug.Log("Client mode: skipping ServerSceneLoader");
#endif
        }
        catch (System.Exception ex)
        {
            Debug.LogError($"ServerLanuch failed: {ex.Message}\n{ex.StackTrace}");
        }
    }

    private void InitServers()
    {
        Debug.Log("Step 1: Instantiating NetworkManager...");
        NetManager netManager = ServerResSystem.InstantiateNetworkManager();
        
        Debug.Log("Step 2: FirstInit...");
        netManager.FirstInit();
        
        Debug.Log("Step 3: Checking UnityTransport...");
        UnityTransport transport = netManager.GetComponent<UnityTransport>();
        if (transport != null)
        {
            Debug.Log($"Transport config - Address: {transport.ConnectionData.Address}, Port: {transport.ConnectionData.Port}");
        }
        else
        {
            Debug.LogError("UnityTransport component not found!");
        }
        
        Debug.Log("Step 4: Starting server...");
        netManager.InitServer();
        
        Debug.Log("=== InitServers Succeed ===");
    }
}
