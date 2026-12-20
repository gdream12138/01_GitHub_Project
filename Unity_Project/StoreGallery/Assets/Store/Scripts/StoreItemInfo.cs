// CS423 便利店 —— 商品信息查询
// 商品的 SKU 名字直接从网格 UV 反推图集单元（24 格 = 24 个 SKU），与包装上印的字一致
using UnityEngine;

public static class StoreItemInfo
{
    static readonly string[] Sku =
    {
        "苏打", "红茶", "咖啡", "牛奶", "气泡", "果汁",
        "矿泉", "乌龙", "可乐", "酸奶", "柠檬", "麦茶",
        "乳酸", "蜜桃", "抹茶", "可可", "青柠", "桂花",
        "生椰", "白桃", "陈皮", "蜂蜜", "黑加", "轻乳"
    };

    static readonly string[] GumFlavor = { "薄荷", "蓝莓", "柠檬", "西瓜", "芒果", "葡萄" };

    public static bool IsGum(string objName)
    {
        return objName != null && objName.ToUpperInvariant().StartsWith("PROP_GUM");
    }

    // 口香糖没有商品图集，口味按序号轮换
    public static string GumFlavorName(string objName)
    {
        int serial = Serial(objName);
        int f = serial <= 0 ? 0 : (serial - 1) % GumFlavor.Length;
        return GumFlavor[f];
    }

    // 背包 / 信息卡统一取名字：口香糖走口味，其余走图集 SKU
    public static string DisplayName(GameObject go)
    {
        if (go == null) return "商品";
        if (IsGum(go.name)) return GumFlavorName(go.name);
        return SkuName(SkuIndex(go));
    }

    public static string FormName(string objName)
    {
        string n = objName.ToUpperInvariant();
        if (n.StartsWith("PROP_CAN")) return "易拉罐饮料";
        if (n.StartsWith("PROP_BOTTLE")) return "瓶装饮料";
        if (n.StartsWith("PROP_BAG")) return "袋装零食";
        if (n.StartsWith("PROP_CARTON")) return "盒装食品";
        if (n.StartsWith("PROP_CUP")) return "杯装饮品";
        if (n.StartsWith("PROP_ONIGIRI")) return "饭团";
        if (n.StartsWith("PROP_BENTO")) return "便当";
        if (n.StartsWith("PROP_GUM")) return "口香糖";
        return "商品";
    }

    // 图集 6 列 x 4 行，顶点 UV 落在哪一格就是哪个 SKU
    // 注意：FBX 模型必须勾上 Read/Write 才能读 uv，读不到时返回 -1
    // 口香糖是纯色材质、没有贴图 UV，直接跳过，别去碰 mesh.uv（未开 Read/Write 会报错）
    public static int SkuIndex(GameObject go)
    {
        if (go == null || IsGum(go.name)) return -1;
        try
        {
            var mf = go.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null) return -1;
            var uv = mf.sharedMesh.uv;
            if (uv == null || uv.Length == 0) return -1;
            int col = Mathf.Clamp((int)(uv[0].x * 6f), 0, 5);
            int row = Mathf.Clamp((int)(uv[0].y * 4f), 0, 3);
            return row * 6 + col;
        }
        catch (System.Exception)
        {
            return -1;
        }
    }

    public static string SkuName(int idx)
    {
        return (idx >= 0 && idx < Sku.Length) ? Sku[idx] : "商品";
    }

    public static int Serial(string objName)
    {
        int i = objName.LastIndexOf('_');
        if (i < 0 || i >= objName.Length - 1) return 0;
        int v;
        return int.TryParse(objName.Substring(i + 1), out v) ? v : 0;
    }

    public static float Price(string objName, int sku)
    {
        float basePrice;
        string n = objName.ToUpperInvariant();
        if (n.StartsWith("PROP_GUM"))
        {
            // 口香糖：¥6.0 起，三种价位轮换
            return 6.0f + ((Serial(objName) - 1) % 3) * 0.5f;
        }
        if (n.StartsWith("PROP_BENTO")) basePrice = 15f;
        else if (n.StartsWith("PROP_CARTON")) basePrice = 6.5f;
        else if (n.StartsWith("PROP_CUP")) basePrice = 8f;
        else if (n.StartsWith("PROP_BAG")) basePrice = 5.5f;
        else if (n.StartsWith("PROP_BOTTLE")) basePrice = 4.5f;
        else if (n.StartsWith("PROP_ONIGIRI")) basePrice = 6.5f;
        else basePrice = 3.5f;

        int k = sku < 0 ? 0 : sku;
        return basePrice + (k % 6) * 0.5f;
    }

    public static string Describe(GameObject go)
    {
        if (go == null) return "";
        string form = FormName(go.name);
        int sku = SkuIndex(go);
        int serial = Serial(go.name);
        float price = Price(go.name, sku);
        return DisplayName(go) + " · " + form + "\nNo." + serial.ToString("000") + "    ¥ " + price.ToString("0.0");
    }
}
