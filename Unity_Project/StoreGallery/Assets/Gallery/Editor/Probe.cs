using UnityEditor;
using UnityEngine;

public static class Probe
{
    public static void Run()
    {
        Debug.Log("PROBE unity=" + Application.unityVersion);
        Debug.Log("PROBE project=" + Application.dataPath);
        Debug.Log("PROBE scene=" + UnityEngine.SceneManagement.SceneManager.GetActiveScene().path);
        Debug.Log("PROBE done");
        EditorApplication.Exit(0);
    }
}
