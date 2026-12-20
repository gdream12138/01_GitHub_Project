using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

// CS423 融合工程 —— 传送门淡入淡出遮罩
// 用 DontDestroyOnLoad 常驻：切场景时它会活下来，所以黑屏能盖住切换过程，
// 新场景加载完成后自动淡出（不依赖新场景里是否记得挂脚本）。
public class PortalFader : MonoBehaviour
{
    static PortalFader inst;

    Image img;
    Coroutine routine;

    public static PortalFader Ensure()
    {
        if (inst != null) return inst;
        var go = new GameObject("PortalFader");
        DontDestroyOnLoad(go);
        inst = go.AddComponent<PortalFader>();
        inst.Build();
        return inst;
    }

    void Build()
    {
        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 9999;

        var cg = gameObject.AddComponent<CanvasGroup>();
        cg.blocksRaycasts = false;
        cg.interactable = false;

        var imgGo = new GameObject("Black");
        imgGo.transform.SetParent(transform, false);
        img = imgGo.AddComponent<Image>();
        img.color = new Color(0f, 0f, 0f, 0f);
        img.raycastTarget = false;

        var rt = img.rectTransform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        SceneManager.sceneLoaded += OnLoaded;
    }

    void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnLoaded;
        if (inst == this) inst = null;
    }

    void OnLoaded(Scene s, LoadSceneMode mode)
    {
        if (img != null && img.color.a > 0.01f) FadeIn(0.45f);
    }

    public IEnumerator FadeOut(float dur)
    {
        yield return Fade(img.color.a, 1f, dur);
    }

    public void FadeIn(float dur)
    {
        if (!gameObject.activeInHierarchy) return;
        if (routine != null) StopCoroutine(routine);
        routine = StartCoroutine(Fade(img.color.a, 0f, dur));
    }

    IEnumerator Fade(float from, float to, float dur)
    {
        if (img == null) yield break;
        float t = 0f;
        if (dur <= 0f) { SetAlpha(to); yield break; }
        while (t < dur)
        {
            t += Time.unscaledDeltaTime;
            SetAlpha(Mathf.Lerp(from, to, Mathf.Clamp01(t / dur)));
            yield return null;
        }
        SetAlpha(to);
    }

    void SetAlpha(float a)
    {
        if (img == null) return;
        var c = img.color;
        c.a = a;
        img.color = c;
    }
}
