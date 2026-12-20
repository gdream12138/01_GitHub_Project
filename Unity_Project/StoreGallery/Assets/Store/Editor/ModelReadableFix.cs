// CS423 便利店 —— 打开模型的 Read/Write
// 检视系统需要读网格 UV 才能认出商品是哪个 SKU，FBX 默认关闭 Read/Write
// 打开工程后自动执行一次；需要重跑用菜单 Tools/CS423/开启模型读权限
using System.IO;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class ModelReadableFix
{
    const string FbxPath = "Assets/Store/Models/SM_Store_WithProducts.fbx";
    const string Marker = "Assets/Store/.vr_readable";

    static int attempts;

    static ModelReadableFix()
    {
        EditorApplication.delayCall += TryRun;
    }

    [MenuItem("Tools/CS423/开启模型读权限（Read/Write）")]
    public static void RunFromMenu()
    {
        if (File.Exists(Marker)) File.Delete(Marker);
        Apply(true);
    }

    static void TryRun()
    {
        if (File.Exists(Marker)) return;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) { Retry(); return; }
        if (AssetImporter.GetAtPath(FbxPath) == null) { Retry(); return; }
        Apply(false);
    }

    static void Retry()
    {
        if (++attempts > 240) return;
        EditorApplication.delayCall += TryRun;
    }

    static void Apply(bool force)
    {
        var importer = AssetImporter.GetAtPath(FbxPath) as ModelImporter;
        if (importer == null)
        {
            Debug.LogError("[CS423] 找不到模型 " + FbxPath);
            return;
        }

        if (importer.isReadable && !force)
        {
            File.WriteAllText(Marker, "v1");
            return;
        }

        importer.isReadable = true;
        importer.SaveAndReimport();
        File.WriteAllText(Marker, "v1");
        Debug.Log("[CS423] 已开启 " + FbxPath + " 的 Read/Write，纹理与 UV 现在可读");
    }
}
