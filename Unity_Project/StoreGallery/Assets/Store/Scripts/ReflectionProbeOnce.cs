using UnityEngine;

// 场景加载后给反射探针渲染一次，之后冻结（避免每帧渲染 6 个面拖慢 VR 帧率）
// 对应场景对象：REFL_Probe_Store
public class ReflectionProbeOnce : MonoBehaviour
{
    public ReflectionProbe probe;

    void Start()
    {
        if (probe == null) probe = GetComponent<ReflectionProbe>();
        if (probe != null) probe.RenderProbe();
    }
}
