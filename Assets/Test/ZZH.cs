using UnityEngine;
using ObjectPool;
using Core.ZLog;
public class ZZH : MonoBehaviour, IPoolable
{
    public void OnPoolCreate()
    {
        ZLog.Log("OnPoolCreate Called");
    }

    public void OnPoolDestroy()
    {
        ZLog.Log("OnPoolDestroy Called");
    }

    public void OnPoolRent()
    {
        ZLog.Log("OnPoolRent Called");
    }

    public void OnPoolReturn()
    {
        ZLog.Log("OnPoolReturn Called");
    }
}
