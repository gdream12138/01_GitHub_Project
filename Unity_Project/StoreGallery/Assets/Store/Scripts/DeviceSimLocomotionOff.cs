using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;

// CS423 融合工程 —— 关闭 XR Device Simulator 的键盘位移
// 原因：模拟器自带的 W/A/S/D 会平移头显姿态，而 KeyboardWalk 又用同一组键驱动 CharacterController，
// 两者叠加会变成双倍速度、且模拟器的位移上不了台阶。
//
// 【重要】只关位移，不要动 Grip / Trigger / 其它动作。
// 曾经尝试连 Grip（G 键）一起禁用，结果射线交互器的选中链路被切断，
// 整个抓取交互全部失效。模拟器的手柄动作必须原样保留。
public class DeviceSimLocomotionOff : MonoBehaviour
{
    void Start()
    {
        var sims = FindObjectsByType<XRDeviceSimulator>(FindObjectsSortMode.None);
        int n = 0;
        foreach (var s in sims)
        {
            if (Off(s.keyboardXTranslateAction)) n++;
            Off(s.keyboardYTranslateAction);
            Off(s.keyboardZTranslateAction);
        }
        Debug.Log("[CS423] 已关闭模拟器键盘位移（" + sims.Length + " 个模拟器），行走交给 KeyboardWalk；手柄抓取动作保持原样");
    }

    static bool Off(UnityEngine.InputSystem.InputActionReference r)
    {
        if (r == null || r.action == null) return false;
        r.action.Disable();
        return true;
    }
}
