// CS423 咖啡店 —— 点单/排队状态机
// 状态：空闲 → 已下单 → 已付款 → 已取杯 → 已品尝
// 钱包：初始 100，结账真扣钱。所有提示沿用便利店那条 toast。
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public enum CafeState { Idle, Ordered, Paid, PickedUp, Tasted }

public class CafeOrderSystem : MonoBehaviour
{
    public static CafeOrderSystem Instance;

    [Header("点单屏文字")]
    public Text header;
    public Text[] rows = new Text[3];
    public Text footer;

    [Header("取杯")]
    public GameObject cup;                 // 托盘上的咖啡杯（默认隐藏）
    public Transform cupHome;

    [Header("座位视点")]
    public Transform[] seatEyes = new Transform[4];

    static readonly string[] ItemNames = { "美式", "拿铁", "卡布奇诺" };
    static readonly int[] ItemPrices = { 18, 22, 24 };

    public CafeState State { get; private set; } = CafeState.Idle;
    public int Wallet { get; private set; } = 100;
    public int Selected { get; private set; } = -1;

    int orderIndex = -1;
    bool pickupReady;
    bool cupOnCounter;
    float readyTime;
    bool seated;
    bool leftOnce;
    Camera cam;
    Transform rig;
    Vector3 savedRigPos;
    Quaternion savedRigRot;
    Quaternion savedCamLocalRot;
    bool camRotSaved;
    Behaviour walk;
    CharacterController cc;

    void Awake()
    {
        Instance = this;
        cam = Camera.main;
        if (cam == null)
        {
            var cams = Camera.allCameras;
            if (cams.Length > 0) cam = cams[0];
        }
        if (cam != null)
        {
            cc = cam.transform.GetComponentInParent<CharacterController>();
            if (cc != null) rig = cc.transform;
            if (rig != null) walk = rig.GetComponent("KeyboardWalk") as Behaviour;
        }
    }

    void Start()
    {
        Refresh();
    }

    // ---------- 热区分发 ----------
    public void OnHotspot(CafeHotspotKind kind, int index)
    {
        switch (kind)
        {
            case CafeHotspotKind.MenuItem: Pick(index); break;
            case CafeHotspotKind.Confirm: ConfirmOrder(); break;
            case CafeHotspotKind.Pay: Pay(); break;
            case CafeHotspotKind.Pickup: TakeCup(); break;
            case CafeHotspotKind.Seat: ToggleSeat(index); break;
        }
    }

    void Pick(int i)
    {
        if (State != CafeState.Idle)
        {
            Say("这单已经下了，先把它喝完再点下一杯");
            return;
        }
        if (i < 0 || i >= ItemNames.Length) return;
        Selected = i;
        Refresh();
        Say("已选：" + ItemNames[i] + " ¥" + ItemPrices[i] + "，再点「确认下单」");
    }

    void ConfirmOrder()
    {
        if (State != CafeState.Idle) { Say("已经下过单了"); return; }
        if (Selected < 0) { Say("先在上面的菜单里点一杯"); return; }
        orderIndex = Selected;
        State = CafeState.Ordered;
        Refresh();
        Say("已下单：" + ItemNames[orderIndex] + " ¥" + ItemPrices[orderIndex] + "，请到收银台结账");
    }

    void Pay()
    {
        if (State == CafeState.Idle) { Say("请先在点单屏上下单"); return; }
        if (State != CafeState.Ordered) { Say("这单已经结过账了"); return; }
        int price = ItemPrices[orderIndex];
        if (Wallet < price) { Say("余额不足，卡里只剩 ¥" + Wallet); return; }

        Wallet -= price;
        State = CafeState.Paid;
        pickupReady = false;
        readyTime = Time.time + 2f;
        Refresh();
        Say("付款成功 ¥" + price + "，余额 ¥" + Wallet + " · 稍等，咖啡在做");
    }

    void TakeCup()
    {
        if (State == CafeState.Idle || State == CafeState.Ordered)
        {
            Say("还没结账，先去收银台付款");
            return;
        }
        if (State == CafeState.PickedUp || State == CafeState.Tasted)
        {
            Say("你的咖啡已经取走了");
            return;
        }
        if (!cupOnCounter && cup != null)
        {
            // 兼容：直接点也能出杯（正常情况下 2 秒后会自动出现）
            PlaceCup();
            Say("咖啡好了，就在柜台右端，拿起来吧");
        }
    }

    // 结账满 2 秒：杯子自动摆到柜台托盘上（不需要点击）
    void PlaceCup()
    {
        if (cup == null) return;
        var t = cup.transform;
        if (cupHome != null) { t.position = cupHome.position; t.rotation = cupHome.rotation; }
        cup.SetActive(true);
        cupOnCounter = true;
    }

    // 玩家抓起杯子（由 CafeCup 通知）
    public void OnCupGrabbed()
    {
        if (State != CafeState.Paid) return;
        State = CafeState.PickedUp;
        cupOnCounter = false;
        Refresh();
        Say("拿好你的 " + ItemNames[orderIndex] + " · 拿着它找张椅子坐下吧");
    }

    // ---------- 坐下 / 起身 ----------
    void ToggleSeat(int i)
    {
        if (seated) { Stand(); return; }
        Sit(i);
    }

    void Sit(int i)
    {
        if (i < 0 || i >= seatEyes.Length || seatEyes[i] == null) return;
        // 用户确认：坐下不强制手上有杯（提着杯坐下也行，没杯也能坐下休息）

        savedRigPos = rig != null ? rig.position : Vector3.zero;
        savedRigRot = rig != null ? rig.rotation : Quaternion.identity;
        seated = true;

        if (walk != null) walk.enabled = false;
        if (cc != null) cc.enabled = false;

        var ta = GameObject.Find("Cafe_TeleportArea");
        if (ta != null)
        {
            var area = ta.GetComponent("TeleportationArea") as Behaviour;
            if (area != null) area.enabled = false;
        }

        if (rig != null && cam != null)
        {
            var eye = seatEyes[i];
            // 让眼睛正好落在座位视点上
            rig.position += eye.position - cam.transform.position;
            // 朝向桌子
            Vector3 flat = Vector3.ProjectOnPlane(eye.forward, Vector3.up).normalized;
            Vector3 now = Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up).normalized;
            if (flat.sqrMagnitude > 0.0001f && now.sqrMagnitude > 0.0001f)
            {
                float yaw = Vector3.SignedAngle(now, flat, Vector3.up);
                rig.rotation = Quaternion.AngleAxis(yaw, Vector3.up) * rig.rotation;
            }

            // 低头看向桌面（座位视点本身带了俯角）
            if (!camRotSaved) { savedCamLocalRot = cam.transform.localRotation; camRotSaved = true; }
            cam.transform.rotation = eye.rotation;
        }

        Refresh();
        Say("已坐下 · 按空格喝一口，再点椅子起身");
    }

    void Stand()
    {
        if (!seated) return;
        seated = false;

        if (rig != null)
        {
            rig.position = savedRigPos;
            rig.rotation = savedRigRot;
        }
        if (cam != null && camRotSaved) { cam.transform.localRotation = savedCamLocalRot; camRotSaved = false; }
        if (walk != null) walk.enabled = true;
        if (cc != null) cc.enabled = true;

        var ta = GameObject.Find("Cafe_TeleportArea");
        if (ta != null)
        {
            var area = ta.GetComponent("TeleportationArea") as Behaviour;
            if (area != null) area.enabled = true;
        }
        Say("起身");
    }

    // ---------- 喝一口 ----------
    void Sip()
    {
        if (cup == null || !cup.activeInHierarchy) { Say("手上没有咖啡"); return; }
        var c = cup.GetComponent<CafeCup>();
        if (c != null && c.IsEmpty) { Say("杯子已经空了"); return; }

        if (c != null) c.Drink();
        State = CafeState.Tasted;
        Refresh();
        Say("一口喝完，味道不错 · 点椅子起身，往门口走就能出去");
    }

    // ---------- 每帧 ----------
    void Update()
    {
        if (State == CafeState.Paid && !pickupReady && Time.time >= readyTime)
        {
            pickupReady = true;
            PlaceCup();
            Refresh();
            Say("咖啡做好了，就摆在柜台右端，直接拿起来");
        }

        if (seated && Keyboard.current != null && Keyboard.current[Key.Space].wasPressedThisFrame)
            Sip();

        if (State == CafeState.Tasted && !leftOnce && cam != null && cam.transform.position.z < -3.30f)
        {
            leftOnce = true;
            Say("感谢光临，欢迎再来！");
        }
    }

    // ---------- 点单屏刷新 ----------
    public void Refresh()
    {
        if (header != null) header.text = "点单  余额 ¥" + Wallet + (seated ? "   [就座]" : "");

        for (int i = 0; i < rows.Length && i < ItemNames.Length; i++)
        {
            if (rows[i] == null) continue;
            bool sel = (i == Selected && State == CafeState.Idle) || (i == orderIndex && State != CafeState.Idle);
            rows[i].text = (sel ? "> " : "  ") + ItemNames[i] + "   ¥" + ItemPrices[i];
            rows[i].color = sel ? new Color(1f, 0.86f, 0.42f) : new Color(0.86f, 0.90f, 0.92f);
        }

        if (footer != null)
        {
            switch (State)
            {
                case CafeState.Idle: footer.text = Selected < 0 ? "点一杯，再按下方确认" : "确认下单 →"; break;
                case CafeState.Ordered: footer.text = "已下单 ¥" + ItemPrices[orderIndex] + " · 到收银台"; break;
                case CafeState.Paid: footer.text = pickupReady ? "咖啡已就位 · 拿起来" : "已付款 · 制作中…"; break;
                case CafeState.PickedUp: footer.text = "已取杯 · 坐下慢用"; break;
                case CafeState.Tasted: footer.text = "已品尝 · 出门吧"; break;
            }
        }
    }

    void Say(string msg)
    {
        if (InventorySystem.Instance != null) InventorySystem.Instance.Toast(msg);
        Debug.Log("[CAFE] " + msg);
    }
}
