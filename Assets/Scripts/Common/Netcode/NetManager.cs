using JKFrame;
using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;

public enum NetworkConnectionState
{
    Disconnected,
    Connecting,
    Connected,
    Reconnecting,
    Error
}

public class NetManager : NetworkManager
{
    public static NetManager Instance { get; private set; }
    public UnityTransport unityTransport { get; private set; }
    public NetMessageManager netMessageManager { get; private set; }
    private Dictionary<GameObject, NetworkPrefabInstanceHandler> prefabHandlerDic;
    
    public NetworkConnectionState connectionState { get; private set; }
    public int reconnectionAttempts { get; private set; }
    private const int MaxReconnectionAttempts = 5;
    private const float ReconnectionDelay = 3f;

    public void FirstInit()
    {
        Instance = this;
        unityTransport = GetComponent<UnityTransport>();
        netMessageManager = GetComponent<NetMessageManager>();
        prefabHandlerDic = new Dictionary<GameObject, NetworkPrefabInstanceHandler>(NetworkConfig.Prefabs.Prefabs.Count);
        foreach (NetworkPrefab item in NetworkConfig.Prefabs.Prefabs)
        {
            NetworkPrefabInstanceHandler handler = new NetworkPrefabInstanceHandler(item.Prefab);
            prefabHandlerDic.Add(item.Prefab, handler);
            PrefabHandler.AddHandler(item.Prefab, handler);
        }
        
        InitializeNetworkCallbacks();
    }

    private void InitializeNetworkCallbacks()
    {
        OnClientConnectedCallback += OnClientConnectedInternal;
        OnClientDisconnectCallback += OnClientDisconnectInternal;
        OnServerStarted += OnServerStartedInternal;
        OnServerStopped += OnServerStoppedInternal;
    }

    private void OnClientConnectedInternal(ulong clientId)
    {
        if (clientId == NetworkManager.ServerClientId)
        {
            connectionState = NetworkConnectionState.Connected;
            reconnectionAttempts = 0;
            Debug.Log("Client connected to server successfully");
        }
    }

    private void OnClientDisconnectInternal(ulong clientId)
    {
        if (clientId == NetworkManager.ServerClientId)
        {
            connectionState = NetworkConnectionState.Disconnected;
            Debug.LogWarning("Client disconnected from server, attempting reconnection...");
            AttemptReconnection();
        }
    }

    private void OnServerStartedInternal()
    {
        connectionState = NetworkConnectionState.Connected;
        Debug.Log("Server started successfully");
    }

    private void OnServerStoppedInternal(bool isHost)
    {
        connectionState = NetworkConnectionState.Disconnected;
        Debug.Log("Server stopped");
    }

    private async void AttemptReconnection()
    {
        if (reconnectionAttempts >= MaxReconnectionAttempts)
        {
            connectionState = NetworkConnectionState.Error;
            Debug.LogError("Max reconnection attempts reached. Connection failed.");
            return;
        }

        reconnectionAttempts++;
        connectionState = NetworkConnectionState.Reconnecting;
        Debug.Log($"Attempting reconnection {reconnectionAttempts}/{MaxReconnectionAttempts}...");

        await Task.Delay((int)(ReconnectionDelay * 1000));
        
        if (IsServer)
        {
            RestartServer();
        }
        else
        {
            ReconnectClient();
        }
    }

    private void ReconnectClient()
    {
        try
        {
            Shutdown();
            StartClient();
        }
        catch (System.Exception ex)
        {
            Debug.LogError($"Reconnection failed: {ex.Message}");
            AttemptReconnection();
        }
    }

    private void RestartServer()
    {
        try
        {
            Shutdown();
            StartServer();
        }
        catch (System.Exception ex)
        {
            Debug.LogError($"Server restart failed: {ex.Message}");
            AttemptReconnection();
        }
    }

    public bool InitClient()
    {
        if (IsClient && IsConnectedClient)
        {
            Debug.Log("Client is already connected");
            return true;
        }
        
        if (IsClient && !IsConnectedClient)
        {
            Debug.LogWarning("Client is already running but not connected, shutting down first...");
            Shutdown();
        }
        
        connectionState = NetworkConnectionState.Connecting;
        try
        {
            bool result = StartClient();
            if (result)
            {
                netMessageManager.Init();
            }
            else
            {
                connectionState = NetworkConnectionState.Error;
            }
            return result;
        }
        catch (System.Exception ex)
        {
            Debug.LogError($"Failed to initialize client: {ex.Message}");
            connectionState = NetworkConnectionState.Error;
            return false;
        }
    }
    
    public void StopClient()
    {
        reconnectionAttempts = MaxReconnectionAttempts;
        Shutdown();
        connectionState = NetworkConnectionState.Disconnected;
    }
    
    public void InitServer()
    {
        connectionState = NetworkConnectionState.Connecting;
        try
        {
            StartServer();
            netMessageManager.Init();
        }
        catch (System.Exception ex)
        {
            Debug.LogError($"Failed to initialize server: {ex.Message}");
            connectionState = NetworkConnectionState.Error;
        }
    }

    public T SpawnObject<T>(ulong clientID, GameObject prefab, Vector3 position, Quaternion rotation) where T : INetworkController
    {
        NetworkObject networkObject = prefabHandlerDic[prefab].Instantiate(clientID, position, rotation);
        T controller = networkObject.GetComponent<T>();
        //networkObject.SpawnWithOwnership(clientID);
        //networkObject.NetworkShow(clientID);
        return controller;
    }

    //public NetworkObject SpawnObject(ulong clientID, GameObject prefab, Vector3 position, Quaternion rotation)
    //{
    //    NetworkObject networkObject = prefabHandlerDic[prefab].Instantiate(clientID, position, rotation);
    //    networkObject.SpawnWithOwnership(clientID);
    //    networkObject.NetworkShow(clientID);
    //    return networkObject;
    //}

    public void DestroyObject(NetworkObject networkObject)
    {
        if (networkObject.IsSpawned)
        {
            networkObject.Despawn();
        }
        else
        {
            networkObject.GameObjectPushPool();
        }
    }
}
