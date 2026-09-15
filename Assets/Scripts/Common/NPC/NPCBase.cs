using UnityEngine;

public class NPCBase : MonoBehaviour
{
    [SerializeField] protected string configName;
    [SerializeField] protected string defaultDialogConfigName;
    [SerializeField] protected string taskID;

    private void Start()
    {
#if UNITY_SERVER
        Destroy(this);
#endif
    }

    public string ConfigName => configName;
    public string TaskID => taskID;
}