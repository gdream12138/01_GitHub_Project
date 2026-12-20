// CS423 便利店 —— 灯开关
// 挂在墙面按钮上：手柄射线点一下，灯光 + 灯板自发光 + 环境光一起开/关
// 一次点击只算一次（射线和近身可能同时选中，会互相抵消）
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

public class LightSwitch : MonoBehaviour
{
    [Tooltip("要控制的实时灯光")]
    public Light[] lights;

    [Tooltip("灯板 / 灯箱这类自发光网格")]
    public Renderer[] emissive;

    [Tooltip("店招等外部发光（可选）")]
    public Renderer[] signs;

    [Tooltip("开灯时的自发光强度倍数")]
    public float emissionPower = 2.2f;

    [Tooltip("店招这类外部发光用的倍数（灯板仍用上面的 emissionPower）")]
    public float signEmissionPower = 1f;

    [Tooltip("关灯时把环境光压到这个比例（0=全黑），否则只灭点光看不出变化")]
    [Range(0f, 1f)] public float ambientDimFactor = 0.22f;

    [Tooltip("这个开关是否也压低整体环境光（只有主照明该勾，避免多个开关互相打架）")]
    public bool affectAmbient = true;

    [Tooltip("一开始是开着的")]
    public bool startOn = true;

    static float lastSelectTime = -10f;   // 全局节流

    bool on;
    Color[] baseColors;
    Color[] signAlbedo;      // 店招底板基色：关灯时一起压暗，白天也看得出熄灭
    float baseAmbient;
    XRSimpleInteractable simple;

    void Start()
    {
        // 记下原始自发光颜色，关灯时置黑、开灯时恢复
        int n = 0;
        if (emissive != null) n += emissive.Length;
        if (signs != null) n += signs.Length;
        baseColors = new Color[n];
        int i = 0;
        foreach (var r in AllRenderers())
        {
            var c = r != null ? r.material.GetColor("_EmissionColor") : Color.white;
            if (c.maxColorComponent < 0.02f) c = Color.white;   // 原来没设发光就用白色
            baseColors[i++] = c;
        }

        int sn = signs != null ? signs.Length : 0;
        signAlbedo = new Color[sn];
        for (int k = 0; k < sn; k++)
            signAlbedo[k] = signs[k] != null ? signs[k].material.GetColor("_BaseColor") : Color.white;

        baseAmbient = RenderSettings.ambientIntensity;

        on = startOn;
        Apply();

        simple = GetComponent<XRSimpleInteractable>();
        if (simple != null) simple.selectEntered.AddListener(OnSelect);
    }

    void OnDestroy()
    {
        if (simple != null) simple.selectEntered.RemoveListener(OnSelect);
    }

    void OnSelect(SelectEnterEventArgs args)
    {
        if (Time.unscaledTime - lastSelectTime < 0.25f) return;
        lastSelectTime = Time.unscaledTime;
        Toggle();
    }

    public void Toggle()
    {
        on = !on;
        Apply();
    }

    System.Collections.Generic.IEnumerable<Renderer> AllRenderers()
    {
        if (emissive != null) foreach (var r in emissive) yield return r;
        if (signs != null) foreach (var r in signs) yield return r;
    }

    void Apply()
    {
        if (lights != null)
            foreach (var l in lights) if (l != null) l.enabled = on;

        int i = 0;
        int emissiveCount = emissive != null ? emissive.Length : 0;
        int signIndex = 0;
        foreach (var r in AllRenderers())
        {
            if (r == null) { i++; continue; }
            var m = r.material;                    // 运行时实例，不动共享材质
            bool isSign = i >= emissiveCount;
            float power = isSign ? signEmissionPower : emissionPower;
            if (on)
            {
                m.EnableKeyword("_EMISSION");
                var c = baseColors[i];
                m.SetColor("_EmissionColor", new Color(c.r * power, c.g * power, c.b * power, 1f));
            }
            else
            {
                m.SetColor("_EmissionColor", Color.black);
            }
            // 店招底板：关灯时把反照率也压下去，灯箱看起来是熄的
            if (isSign && signAlbedo != null && signIndex < signAlbedo.Length)
            {
                m.SetColor("_BaseColor", on ? signAlbedo[signIndex] : signAlbedo[signIndex] * 0.35f);
                signIndex++;
            }
            i++;
        }

        // 环境光跟着一起压，否则只灭点光，店里还是亮的
        if (affectAmbient && baseAmbient > 0.01f)
        {
            RenderSettings.ambientIntensity = on ? baseAmbient : baseAmbient * ambientDimFactor;
            DynamicGI.UpdateEnvironment();
        }
    }
}
