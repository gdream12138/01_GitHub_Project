using UnityEngine;

// CS423 融合工程 —— 传送门状态中转（跨场景）
// 场景切换会把当前场景里的对象全部销毁，但静态字段不会丢，
// 用它把"下一个场景该把玩家放在哪"带过去。
public static class PortalBridge
{
    public static bool HasPending;
    public static string PendingScene;
    public static Vector3 SpawnPos;
    public static Quaternion SpawnRot;

    public static void Set(string scene, Vector3 pos, Quaternion rot)
    {
        PendingScene = scene;
        SpawnPos = pos;
        SpawnRot = rot;
        HasPending = true;
    }

    public static void Clear()
    {
        HasPending = false;
        PendingScene = null;
    }
}
