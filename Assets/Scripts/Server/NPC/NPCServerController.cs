using UnityEngine;

#if UNITY_SERVER || UNITY_EDITOR
public class NPCServerController : MonoBehaviour
{
    private void Start()
    {
        if (NetManager.Instance != null && NetManager.Instance.IsServer)
        {
            Destroy(this);
        }
    }
}
#endif