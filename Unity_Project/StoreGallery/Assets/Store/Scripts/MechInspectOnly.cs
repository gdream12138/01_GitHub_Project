// CS423 便利店 —— 展示件标记
// 挂在“只能拿起查看、不能放入背包”的物件上（目前是收银台上的机甲摆件）。
// GrabInteractionHandler 会读这个组件：信息卡换成展品文案，F 键放入背包被拒绝。
using UnityEngine;

public class MechInspectOnly : MonoBehaviour
{
    [Tooltip("信息卡第一行标题")]
    public string title = "机甲模型";

    [Tooltip("信息卡第二行说明")]
    public string subtitle = "1:24 桌面摆件 · 仅展示";

    public string CardText =>
        title + " · " + subtitle + "\n扳机 / G 拿起 · 再按一次放回" +
        "\n拿起后 鼠标右键拖动 或 方向键 可自由旋转";

    public string RejectHint => title + " 是展示摆件，不能放进背包";
}
