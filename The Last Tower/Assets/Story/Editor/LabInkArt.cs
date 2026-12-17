using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static InkCanvas;
using Art = WorldMapInkArt;

/// <summary>
/// マイタウン「ラボ」画面の絵（白黒のペン画風）をコードで描く
/// 1ユニット = Canvas座標の100（1920x1080 の背景は 19.2 x 10.8 ユニット）
/// パネルや矢印は白で塗るので、あとで Image の色を変えれば色付けできる
/// </summary>
public static class LabInkArt
{
    static Color InkC => Art.InkC;
    static Color Paper => Art.Paper;
    static Color Light => Art.Light;
    static Color Shade => Art.Shade;
    static Color Dark => Art.Dark;
    static readonly Color White = Color.white;
    static readonly Color Clear = new Color(1f, 1f, 1f, 0f);

    // 部屋の灰色
    static readonly Color Wall = new Color(0.47f, 0.46f, 0.45f);
    static readonly Color WallDeep = new Color(0.38f, 0.37f, 0.36f);
    static readonly Color Floor = new Color(0.56f, 0.55f, 0.53f);
    static readonly Color FloorLight = new Color(0.63f, 0.62f, 0.60f);

    const float LW = 0.05f;
    const float Thin = 0.028f;
    const int Ppu = 100;

    // ─── 部屋（背景） ─────────────────────────────────────────────
    public static Sprite MakeRoom(string dir)
    {
        var rnd = new System.Random(7);
        var c = new InkCanvas(19.2f, 10.8f, Ppu, Wall);

        // 奥のアーチ（ブロックの後ろの暗いくぼみ）
        var arch = new List<Vector2> { new Vector2(13.2f, 4.2f) };
        arch.AddRange(Ellipse(new Vector2(10f, 7.4f), 3.2f, 3.2f, 48, 0f, 180f));
        arch.Add(new Vector2(6.8f, 4.2f));
        c.Shape(arch, WallDeep, LW, InkC);
        var archInner = new List<Vector2> { new Vector2(13.2f, 4.2f) };
        archInner.AddRange(Ellipse(new Vector2(10f, 7.4f), 3.2f, 3.2f, 24, 0f, 70f));
        archInner.Add(new Vector2(12.2f, 7.4f));
        archInner.Add(new Vector2(12.2f, 4.2f));
        c.Hatch(archInner, 75f, 0.14f, Thin, new Color(InkC.r, InkC.g, InkC.b, 0.35f), rnd);

        // 床
        c.Fill(Rect(0f, 0f, 19.2f, 4.4f), Floor);
        c.Fill(Ellipse(new Vector2(9.6f, -0.6f), 11.5f, 2.9f, 80), FloorLight);
        c.Stroke(Ellipse(new Vector2(9.6f, -0.6f), 11.5f, 2.9f, 80, 10f, 170f), Thin, new Color(InkC.r, InkC.g, InkC.b, 0.5f));
        c.Line(new Vector2(0f, 4.4f), new Vector2(19.2f, 4.4f), LW, InkC);
        // ベルトの影
        c.Fill(Rect(0f, 3.7f, 19.2f, 4.4f), new Color(0f, 0f, 0f, 0.18f));

        // 壁の汚れ（短い斜め線）
        Scratch(c, new Vector2(2.9f, 10.3f));
        Scratch(c, new Vector2(0.4f, 5.6f));
        Scratch(c, new Vector2(15.9f, 4.95f));
        Scratch(c, new Vector2(6.0f, 9.6f));

        DrawWindow(c, 0.5f, 7.65f, 2.5f, 9.6f);
        DrawShelf(c, rnd);
        DrawDesk(c, rnd);
        DrawLamp(c);

        return c.Save(dir + "/Lab_Room.png", new Vector2(0.5f, 0.5f));
    }

    static void Scratch(InkCanvas c, Vector2 p)
    {
        c.Line(p, p + new Vector2(0.14f, 0.22f), Thin, InkC);
        c.Line(p + new Vector2(0.16f, 0f), p + new Vector2(0.3f, 0.22f), Thin, InkC);
    }

    static void DrawWindow(InkCanvas c, float x0, float y0, float x1, float y1)
    {
        float cx = (x0 + x1) * 0.5f, r = (x1 - x0) * 0.5f;
        List<Vector2> ArchShape(float inset)
        {
            var p = new List<Vector2> { new Vector2(x1 - inset, y0 + inset) };
            p.AddRange(Ellipse(new Vector2(cx, y1 - r), r - inset, r - inset, 30, 0f, 180f));
            p.Add(new Vector2(x0 + inset, y0 + inset));
            return p;
        }
        c.Shape(ArchShape(0f), Dark, LW * 1.4f, InkC);
        c.Shape(ArchShape(0.14f), Light, LW, InkC);
        // 桟
        c.Line(new Vector2(cx, y0 + 0.14f), new Vector2(cx, y1 - 0.14f), LW * 1.2f, InkC);
        c.Line(new Vector2(x0 + 0.14f, (y0 + y1) * 0.48f), new Vector2(x1 - 0.14f, (y0 + y1) * 0.48f), LW * 1.2f, InkC);
        // 光の反射
        c.Line(new Vector2(x0 + 0.35f, y0 + 0.5f), new Vector2(x0 + 0.65f, y0 + 0.9f), Thin, InkC);
        c.Line(new Vector2(x0 + 0.45f, y0 + 0.35f), new Vector2(x0 + 0.85f, y0 + 0.85f), Thin, InkC);
        c.Line(new Vector2(cx + 0.3f, y1 - 1.1f), new Vector2(cx + 0.6f, y1 - 0.7f), Thin, InkC);
        // 窓枠の下の台
        c.Shape(Rect(x0 - 0.15f, y0 - 0.16f, x1 + 0.15f, y0 + 0.02f), Paper, LW, InkC);
    }

    static void DrawShelf(InkCanvas c, System.Random rnd)
    {
        float y = 8.3f;
        // 棚板と支え
        c.Shape(RoundRect(2.9f, y - 0.16f, 6.3f, y + 0.04f, 0.06f), Paper, LW, InkC);
        c.Shape(Rect(3.2f, y - 0.5f, 3.38f, y - 0.16f), Light, Thin, InkC);
        c.Shape(Rect(5.82f, y - 0.5f, 6.0f, y - 0.16f), Light, Thin, InkC);

        // 丸いフラスコ
        Flask(c, new Vector2(3.6f, y + 0.04f), 0.4f, 0.55f, rnd);
        // 背の高いびん
        Bottle(c, 4.45f, y + 0.04f, 0.62f, 1.15f, 0.55f);
        // 小さいびん
        Bottle(c, 5.3f, y + 0.04f, 0.46f, 0.75f, 0.35f);
    }

    // 丸底フラスコ。bottom は底の位置
    static void Flask(InkCanvas c, Vector2 bottom, float r, float neck, System.Random rnd)
    {
        var center = bottom + new Vector2(0f, r);
        var body = new List<Vector2>(Ellipse(center, r, r, 36, 70f, -250f));
        body.Add(center + new Vector2(-r * 0.3f, r + neck));
        body.Insert(0, center + new Vector2(r * 0.3f, r + neck));
        c.Shape(body, Paper, LW, InkC);
        // 中の液体
        var liquid = new List<Vector2>(Ellipse(center, r - 0.05f, r - 0.05f, 30, 190f, 350f));
        c.Fill(liquid, Shade);
        c.Hatch(liquid, 60f, 0.07f, Thin * 0.8f, InkC, rnd);
        c.Line(center + new Vector2(-r * 0.93f, -r * 0.18f), center + new Vector2(r * 0.93f, -r * 0.18f), Thin, InkC);
        // 泡
        c.Stroke(Ellipse(center + new Vector2(-0.1f, -0.05f), 0.05f, 0.05f, 12), Thin, InkC, true);
        c.Stroke(Ellipse(center + new Vector2(0.08f, 0.12f), 0.035f, 0.035f, 12), Thin, InkC, true);
        // 口の縁
        c.Shape(Rect(center.x - r * 0.38f, center.y + r + neck - 0.02f, center.x + r * 0.38f, center.y + r + neck + 0.08f), Paper, Thin, InkC);
    }

    // 四角いびん（肩と口つき）
    static void Bottle(InkCanvas c, float cx, float y0, float w, float h, float fill)
    {
        float hw = w * 0.5f;
        var p = new List<Vector2>
        {
            new Vector2(cx - hw, y0), new Vector2(cx + hw, y0), new Vector2(cx + hw, y0 + h * 0.72f),
            new Vector2(cx + hw * 0.4f, y0 + h * 0.85f), new Vector2(cx + hw * 0.4f, y0 + h),
            new Vector2(cx - hw * 0.4f, y0 + h), new Vector2(cx - hw * 0.4f, y0 + h * 0.85f), new Vector2(cx - hw, y0 + h * 0.72f),
        };
        c.Shape(p, Paper, LW, InkC);
        c.Fill(Rect(cx - hw + 0.04f, y0 + 0.04f, cx + hw - 0.04f, y0 + h * fill), Light);
        c.Line(new Vector2(cx - hw + 0.03f, y0 + h * fill), new Vector2(cx + hw - 0.03f, y0 + h * fill), Thin, InkC);
        c.Line(new Vector2(cx - hw * 0.55f, y0 + h * 0.6f), new Vector2(cx - hw * 0.55f, y0 + h * 0.3f), Thin, InkC);
        c.Shape(Rect(cx - hw * 0.5f, y0 + h, cx + hw * 0.5f, y0 + h + 0.1f), Paper, Thin, InkC);
    }

    static void DrawDesk(InkCanvas c, System.Random rnd)
    {
        float top = 6.25f;
        // 脚と天板
        c.Shape(Rect(0.8f, 4.4f, 1.05f, top - 0.2f), Light, LW, InkC);
        c.Shape(Rect(4.75f, 4.4f, 5.0f, top - 0.2f), Light, LW, InkC);
        c.Shape(RoundRect(0.45f, top - 0.24f, 5.35f, top, 0.06f), Paper, LW, InkC);
        c.Line(new Vector2(4.6f, top - 0.12f), new Vector2(4.85f, top - 0.12f), Thin, InkC);
        c.Line(new Vector2(4.95f, top - 0.12f), new Vector2(5.1f, top - 0.12f), Thin, InkC);

        // 顕微鏡（棚の下に収まる大きさ）
        float ox = 4.35f, k = 0.78f;
        Vector2 P(float x, float y) => new Vector2(ox + x * k, top + y * k);
        List<Vector2> Local(IList<Vector2> pts)
        {
            var r = new List<Vector2>(pts.Count);
            foreach (var q in pts) r.Add(P(q.x, q.y));
            return r;
        }
        c.Shape(Local(RoundRect(-0.65f, 0f, 0.65f, 0.18f, 0.06f)), Paper, LW, InkC);
        c.Shape(Local(new List<Vector2>
        {
            new Vector2(0.2f, 0.18f), new Vector2(0.45f, 0.18f), new Vector2(0.52f, 0.9f),
            new Vector2(0.3f, 1.15f), new Vector2(0.15f, 1.0f), new Vector2(0.28f, 0.82f),
        }), Paper, LW, InkC);
        c.Shape(Local(Rect(-0.45f, 0.55f, 0.3f, 0.65f)), Paper, Thin * 1.3f, InkC);
        c.Shape(Local(Offset(Rotate(Rect(-0.13f, -0.55f, 0.13f, 0.5f), Vector2.zero, 28f), new Vector2(0.05f, 1.15f))), Paper, LW, InkC);
        c.Shape(Local(Offset(Rotate(Rect(-0.1f, 0.5f, 0.1f, 0.75f), Vector2.zero, 28f), new Vector2(0.05f, 1.15f))), Dark, Thin, InkC);
        c.Shape(Local(Offset(Rotate(Rect(-0.08f, -0.75f, 0.08f, -0.55f), Vector2.zero, 28f), new Vector2(0.05f, 1.15f))), Paper, Thin, InkC);

        // 机の上のフラスコ
        Flask(c, new Vector2(1.55f, top), 0.38f, 0.3f, rnd);
    }

    static void DrawLamp(InkCanvas c)
    {
        float cx = 10f, y = 9.45f;
        c.Line(new Vector2(cx, 10.8f), new Vector2(cx, y + 0.55f), LW, InkC);
        c.Shape(RoundRect(cx - 0.1f, y + 0.45f, cx + 0.1f, y + 0.62f, 0.04f), Paper, Thin, InkC);
        var shade = new List<Vector2> { new Vector2(cx + 0.8f, y) };
        shade.AddRange(Ellipse(new Vector2(cx, y), 0.8f, 0.5f, 28, 0f, 180f));
        c.Shape(shade, Paper, LW * 1.2f, InkC);
        c.Line(new Vector2(cx - 0.55f, y + 0.25f), new Vector2(cx - 0.3f, y + 0.4f), Thin, InkC);
        // 電球の光
        c.Shape(Ellipse(new Vector2(cx, y), 0.25f, 0.12f, 20, 180f, 360f), White, Thin, InkC);
        c.Line(new Vector2(cx, y - 0.32f), new Vector2(cx, y - 0.6f), LW, InkC);
        c.Line(new Vector2(cx - 0.42f, y - 0.25f), new Vector2(cx - 0.62f, y - 0.48f), LW, InkC);
        c.Line(new Vector2(cx + 0.42f, y - 0.25f), new Vector2(cx + 0.62f, y - 0.48f), LW, InkC);
    }

    // ─── ベルトコンベア ───────────────────────────────────────────
    /// <summary>ベルトの前面と枠（板はRawImageで流すので上面は空ける）。19.2 x 1.4</summary>
    public static Sprite MakeBelt(string dir)
    {
        var c = new InkCanvas(19.2f, 1.4f, Ppu, Clear);
        var outline = RoundRect(0.1f, 0.05f, 19.1f, 1.35f, 0.64f);
        c.Shape(outline, Paper, LW * 1.4f, InkC);
        // 上面と前面の境目
        c.Line(new Vector2(0.55f, 0.66f), new Vector2(18.65f, 0.66f), LW * 1.4f, InkC);
        c.Fill(Rect(0.6f, 0.08f, 18.6f, 0.2f), new Color(0f, 0f, 0f, 0.12f));
        // 前面の鋲
        for (float x = 2.0f; x < 17.4f; x += 1.35f)
            c.Shape(Ellipse(new Vector2(x, 0.36f), 0.07f, 0.07f, 14), Paper, Thin * 1.2f, InkC);
        c.Stroke(outline, LW * 1.4f, InkC, true);
        return c.Save(dir + "/Lab_Belt.png", new Vector2(0.5f, 0f));
    }

    /// <summary>ベルトの板1枚分（横に繰り返して流す）。0.32 x 0.64</summary>
    public static Sprite MakeBeltSlat(string dir)
    {
        var c = new InkCanvas(0.32f, 0.64f, Ppu, Paper);
        c.Fill(Rect(0.2f, 0f, 0.32f, 0.64f), Light);
        c.Line(new Vector2(0.18f, -0.1f), new Vector2(0.18f, 0.74f), 0.05f, InkC);
        var sprite = c.Save(dir + "/Lab_BeltSlat.png", new Vector2(0.5f, 0.5f));
        var path = dir + "/Lab_BeltSlat.png";
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.wrapMode = TextureWrapMode.Repeat;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    /// <summary>ベルトの端のローラー（回すので模様つき）。1.2 x 1.2</summary>
    public static Sprite MakeRoller(string dir)
    {
        var c = new InkCanvas(1.2f, 1.2f, Ppu, Clear);
        var ctr = new Vector2(0.6f, 0.6f);
        c.Shape(Ellipse(ctr, 0.56f, 0.56f, 48), Paper, LW * 1.4f, InkC);
        c.Stroke(Ellipse(ctr, 0.4f, 0.4f, 40), LW, InkC, true);
        c.Shape(Ellipse(ctr, 0.16f, 0.16f, 24), Dark, LW, InkC);
        c.Fill(Ellipse(ctr, 0.06f, 0.06f, 12), InkC);
        for (int i = 0; i < 3; i++)
        {
            float a = i * 120f * Mathf.Deg2Rad;
            var p = ctr + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 0.28f;
            c.Shape(Ellipse(p, 0.05f, 0.05f, 12), Paper, Thin, InkC);
        }
        return c.Save(dir + "/Lab_Roller.png", new Vector2(0.5f, 0.5f));
    }

    // ─── UI の部品 ────────────────────────────────────────────────
    /// <summary>ねじ止めのパネル（9スライス。四隅60px）。白で塗るのであとで色を付けられる</summary>
    public static Sprite MakePanel(string dir)
    {
        var c = new InkCanvas(2.4f, 2.4f, Ppu, Clear);
        c.Shape(RoundRect(0.05f, 0.05f, 2.35f, 2.35f, 0.2f), White, 0.075f, InkC);
        foreach (var p in new[] { new Vector2(0.27f, 0.27f), new Vector2(2.13f, 0.27f), new Vector2(0.27f, 2.13f), new Vector2(2.13f, 2.13f) })
            c.Shape(Ellipse(p, 0.085f, 0.085f, 16), White, 0.035f, InkC);
        return SaveSliced(c, dir + "/Lab_Panel.png", 60);
    }

    /// <summary>ねじの無い細い枠（9スライス。四隅30px）</summary>
    public static Sprite MakeFrame(string dir)
    {
        var c = new InkCanvas(1.2f, 1.2f, Ppu, Clear);
        c.Shape(RoundRect(0.04f, 0.04f, 1.16f, 1.16f, 0.12f), White, 0.06f, InkC);
        return SaveSliced(c, dir + "/Lab_Frame.png", 30);
    }

    static Sprite SaveSliced(InkCanvas c, string path, int border)
    {
        c.Save(path, new Vector2(0.5f, 0.5f));
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.spriteBorder = new Vector4(border, border, border, border);
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    /// <summary>右向きの太い矢印（左は反転して使う）。1.5 x 1.3</summary>
    public static Sprite MakeArrow(string dir)
    {
        var c = new InkCanvas(1.5f, 1.3f, Ppu, Clear);
        List<Vector2> ArrowShape(float s)
        {
            var pts = new List<Vector2>
            {
                new Vector2(-0.65f, -0.22f), new Vector2(0.05f, -0.22f), new Vector2(0.05f, -0.58f), new Vector2(0.68f, 0f),
                new Vector2(0.05f, 0.58f), new Vector2(0.05f, 0.22f), new Vector2(-0.65f, 0.22f),
            };
            for (int i = 0; i < pts.Count; i++) pts[i] = new Vector2(0.75f, 0.65f) + pts[i] * s;
            return pts;
        }
        c.Shape(ArrowShape(1f), InkC, 0.08f, InkC);
        c.Shape(ArrowShape(0.72f), White, 0.035f, InkC);
        return c.Save(dir + "/Lab_Arrow.png", new Vector2(0.5f, 0.5f));
    }

    /// <summary>素材アイコン：歯車。0.9 x 0.9</summary>
    public static Sprite MakeGearIcon(string dir)
    {
        var c = new InkCanvas(0.9f, 0.9f, Ppu, Clear);
        var ctr = new Vector2(0.45f, 0.45f);
        c.Shape(Gear(ctr, 0.41f, 0.31f, 8), White, 0.05f, InkC);
        c.Shape(Ellipse(ctr, 0.14f, 0.14f, 24), White, 0.05f, InkC);
        return c.Save(dir + "/Lab_IconGear.png", new Vector2(0.5f, 0.5f));
    }

    /// <summary>素材アイコン：鉄インゴット。1.1 x 0.8</summary>
    public static Sprite MakeIngotIcon(string dir)
    {
        var c = new InkCanvas(1.1f, 0.8f, Ppu, Clear);
        var top = new List<Vector2> { new Vector2(0.22f, 0.45f), new Vector2(0.62f, 0.72f), new Vector2(1.04f, 0.6f), new Vector2(0.64f, 0.33f) };
        var front = new List<Vector2> { new Vector2(0.06f, 0.18f), new Vector2(0.22f, 0.45f), new Vector2(0.64f, 0.33f), new Vector2(0.6f, 0.06f) };
        var side = new List<Vector2> { new Vector2(0.6f, 0.06f), new Vector2(0.64f, 0.33f), new Vector2(1.04f, 0.6f), new Vector2(1.04f, 0.3f) };
        c.Shape(front, White, 0.045f, InkC);
        c.Shape(side, Light, 0.045f, InkC);
        c.Shape(top, White, 0.045f, InkC);
        c.Line(new Vector2(0.48f, 0.5f), new Vector2(0.7f, 0.6f), Thin, InkC);
        return c.Save(dir + "/Lab_IconIngot.png", new Vector2(0.5f, 0.5f));
    }

    // ─── 形の道具 ─────────────────────────────────────────────────
    static List<Vector2> Rotate(IList<Vector2> pts, Vector2 pivot, float deg)
    {
        var r = new List<Vector2>(pts.Count);
        foreach (var p in pts) r.Add(pivot + RotateVec(p - pivot, deg));
        return r;
    }

    static Vector2 RotateVec(Vector2 v, float deg)
    {
        float a = deg * Mathf.Deg2Rad, cs = Mathf.Cos(a), sn = Mathf.Sin(a);
        return new Vector2(v.x * cs - v.y * sn, v.x * sn + v.y * cs);
    }
}
