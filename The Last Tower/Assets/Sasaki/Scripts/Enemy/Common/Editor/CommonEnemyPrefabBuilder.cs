using System.IO;
using UnityEditor;
using UnityEngine;

// ═══════════════════════════════════════════════════════════════════
//  CommonEnemyPrefabBuilder
//  敵仕様書「共通の敵」タブ（E04〜E11）のプレハブを、仮イラストで自動生成する
//  メニュー： Tools > Last Tower > 共通の敵プレハブを作成
//  ・SE・死亡演出・マテリアルは既存の MeleeEnemy.prefab からコピーする
//  ・HPは仕様書の値 × HpScale（近接 HP100 を基準に仮で20倍）
//  ・作成先： Assets/Sasaki/Prefabs/CommonEnemy/
// ═══════════════════════════════════════════════════════════════════
public static class CommonEnemyPrefabBuilder
{
    const string SpriteDir = "Assets/Sasaki/Image/CommonEnemy";
    const string PrefabDir = "Assets/Sasaki/Prefabs/CommonEnemy";
    const string MeleePath = "Assets/Sasaki/Prefabs/MeleeEnemy.prefab";
    const string FlyingPath = "Assets/Sasaki/Prefabs/FlyingBlockEnemy.prefab";

    // 仕様書のHP（仮）→ ゲーム内HPへの倍率
    const float HpScale = 20f;

    // 初回だけ自動で作る（プレハブフォルダがまだ無いとき）
    [InitializeOnLoadMethod]
    static void AutoBuildOnce()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (AssetDatabase.IsValidFolder(PrefabDir)) return;
            if (!AssetDatabase.IsValidFolder(SpriteDir)) return;
            Build();
        };
    }

    [MenuItem("Tools/Last Tower/共通の敵プレハブを作成")]
    public static void Build()
    {
        ImportSprites();

        if (!AssetDatabase.IsValidFolder(PrefabDir))
            AssetDatabase.CreateFolder("Assets/Sasaki/Prefabs", "CommonEnemy");

        var melee = AssetDatabase.LoadAssetAtPath<GameObject>(MeleePath);
        var meleeComp = melee != null ? melee.GetComponent<MeleeEnemy>() : null;
        var meleeHealth = melee != null ? melee.GetComponent<EnemyHealth>() : null;
        var meleeSr = melee != null ? melee.GetComponent<SpriteRenderer>() : null;
        var meleeStats = melee != null ? melee.GetComponent<EnemyStatsHolder>()?.stats : null;
        var flying = AssetDatabase.LoadAssetAtPath<GameObject>(FlyingPath);
        var flyingStats = flying != null ? flying.GetComponent<EnemyStatsHolder>()?.stats : null;

        var ctx = new Ctx
        {
            melee = meleeComp,
            meleeHealth = meleeHealth,
            material = meleeSr != null ? meleeSr.sharedMaterial : null,
            baseStats = meleeStats ?? new EnemyStats(),
            walkSpeed = meleeStats != null ? meleeStats.moveSpeed : 3f,
            flySpeed = flyingStats != null ? flyingStats.moveSpeed : 1.8f,
            baseDamage = meleeStats != null ? meleeStats.attackDamage : 1f,
        };

        // ── E04 突進 ──
        {
            var go = MakeBase(ctx, "E04_ChargeEnemy", "E04_Charge");
            var s = Stats(go); s.HP = 6 * HpScale; s.moveSpeed = ctx.walkSpeed * 2f; s.attackDamage = ctx.baseDamage;
            var e = go.AddComponent<ChargeEnemy>(); SetCommon(ctx, e);
            Save(go);
        }

        // ── E05 分裂（小 → 大の順に作る）──
        GameObject smallPrefab;
        {
            var go = MakeBase(ctx, "E05_SplitEnemySmall", "E05_SplitSmall");
            var s = Stats(go); s.HP = 4 * HpScale; s.moveSpeed = ctx.walkSpeed * 1.3f; s.attackDamage = ctx.baseDamage * 0.5f;
            var e = go.AddComponent<MeleeEnemy>(); SetCommon(ctx, e);
            smallPrefab = Save(go);
        }
        {
            var go = MakeBase(ctx, "E05_SplitEnemy", "E05_Split");
            var s = Stats(go); s.HP = 10 * HpScale; s.moveSpeed = ctx.walkSpeed; s.attackDamage = ctx.baseDamage;
            var e = go.AddComponent<SplitEnemy>(); SetCommon(ctx, e);
            e.smallEnemyPrefab = smallPrefab;
            Save(go);
        }

        // ── E06 インク飛ばし ──
        {
            var go = MakeBase(ctx, "E06_InkEnemy", "E06_Ink");
            var s = Stats(go); s.HP = 8 * HpScale; s.moveSpeed = ctx.flySpeed; FlyHeight(s);
            var e = go.AddComponent<InkEnemy>(); SetCommon(ctx, e);
            e.inkBallSprite = LoadSprite("Proj_InkBall");
            e.stopDistanceCells = 6f; e.inkRadiusCells = 1f; e.disableDuration = 5f; e.fireInterval = 6f;
            Save(go);
        }

        // ── E07 ジグザグ ──
        {
            var go = MakeBase(ctx, "E07_ZigzagEnemy", "E07_Zigzag");
            var s = Stats(go); s.HP = 6 * HpScale; s.moveSpeed = ctx.flySpeed * 1.2f; s.attackDamage = ctx.baseDamage; FlyHeight(s);
            var e = go.AddComponent<ZigzagEnemy>(); SetCommon(ctx, e);
            e.swingCells = 3f;
            Save(go);
        }

        // ── E08 這い虫 ──
        {
            var go = MakeBase(ctx, "E08_CrawlerEnemy", "E08_Crawler", 0.9f);
            var s = Stats(go); s.HP = 5 * HpScale; s.moveSpeed = ctx.walkSpeed * 1.3f; s.attackDamage = ctx.baseDamage * 0.5f;
            var e = go.AddComponent<CrawlerEnemy>(); SetCommon(ctx, e);
            Save(go);
        }

        // ── E09 高空爆撃 ──
        {
            var go = MakeBase(ctx, "E09_BomberEnemy", "E09_Bomber");
            var s = Stats(go); s.HP = 8 * HpScale; s.moveSpeed = ctx.flySpeed;
            var e = go.AddComponent<BomberEnemy>(); SetCommon(ctx, e);
            e.bombSprite = LoadSprite("Proj_Bomb");
            e.shadowSprite = LoadSprite("Fx_Shadow");
            e.heightAboveTopCells = 4f; e.bombInterval = 8f;
            Save(go);
        }

        // ── E10 弓兵 ──
        {
            var go = MakeBase(ctx, "E10_ArcherEnemy", "E10_Archer");
            var s = Stats(go); s.HP = 8 * HpScale; s.moveSpeed = ctx.walkSpeed; s.attackDamage = ctx.baseDamage;
            var e = go.AddComponent<ArcherEnemy>(); SetCommon(ctx, e);
            e.arrowSprite = LoadSprite("Proj_Arrow");
            e.stopDistanceCells = 8f; e.shootHeightCellsRange = new Vector2(2f, 6f);
            e.attackBlockDisableDuration = 3f; e.fireInterval = 4f;
            Save(go);
        }

        // ── E11 鉤爪 ──
        {
            var go = MakeBase(ctx, "E11_HookEnemy", "E11_Hook");
            var s = Stats(go); s.HP = 10 * HpScale; s.moveSpeed = ctx.walkSpeed;
            var e = go.AddComponent<HookEnemy>(); SetCommon(ctx, e);
            e.hookSprite = LoadSprite("Proj_Hook");
            e.stopDistanceCells = 5f; e.pullDuration = 3f; e.throwInterval = 6f;
            Save(go);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"[CommonEnemyPrefabBuilder] 共通の敵プレハブを {PrefabDir} に作成しました。EnemySpawner の enemyEntries に追加して使ってください。");
    }

    class Ctx
    {
        public MeleeEnemy melee;
        public EnemyHealth meleeHealth;
        public Material material;
        public EnemyStats baseStats;
        public float walkSpeed, flySpeed, baseDamage;
    }

    static GameObject MakeBase(Ctx ctx, string name, string spriteName, float colliderScale = 0.8f)
    {
        var go = new GameObject(name);
        int enemyLayer = LayerMask.NameToLayer("Enemy");
        if (enemyLayer >= 0) go.layer = enemyLayer;
        go.tag = "Enemy";

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = LoadSprite(spriteName);
        sr.sortingOrder = 11;
        if (ctx.material != null) sr.sharedMaterial = ctx.material;

        var col = go.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        if (sr.sprite != null) col.size = (Vector2)sr.sprite.bounds.size * colliderScale;

        var audio = go.AddComponent<AudioSource>();
        audio.playOnAwake = false;
        if (ctx.melee != null && ctx.melee.audioSource != null)
            audio.outputAudioMixerGroup = ctx.melee.audioSource.outputAudioMixerGroup;

        var holder = go.AddComponent<EnemyStatsHolder>();
        holder.stats = JsonUtility.FromJson<EnemyStats>(JsonUtility.ToJson(ctx.baseStats));

        var health = go.AddComponent<EnemyHealth>();
        if (ctx.meleeHealth != null)
        {
            health.deathEffectPrefab = ctx.meleeHealth.deathEffectPrefab;
            health.deathEffectDuration = ctx.meleeHealth.deathEffectDuration;
            health.deathEffectFadeDuration = ctx.meleeHealth.deathEffectFadeDuration;
        }
        return go;
    }

    static EnemyStats Stats(GameObject go) => go.GetComponent<EnemyStatsHolder>().stats;

    static void FlyHeight(EnemyStats s)
    {
        // 仕様：画面の上部7〜9割の高さ
        s.flightRatioMin = 0.7f;
        s.flightRatioMax = 0.9f;
    }

    static void SetCommon(Ctx ctx, EnemyBase e)
    {
        e.audioSource = e.GetComponent<AudioSource>();
        if (ctx.melee != null)
        {
            e.attackSE = ctx.melee.attackSE;
            e.deathSE = ctx.melee.deathSE;
        }
    }

    static GameObject Save(GameObject go)
    {
        string path = $"{PrefabDir}/{go.name}.prefab";
        var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);
        return prefab;
    }

    static Sprite LoadSprite(string name)
        => AssetDatabase.LoadAssetAtPath<Sprite>($"{SpriteDir}/{name}.png");

    // 仮イラストを Sprite として読み込む設定にする
    static void ImportSprites()
    {
        if (!AssetDatabase.IsValidFolder(SpriteDir)) return;

        foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { SpriteDir }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti == null) continue;

            string file = Path.GetFileNameWithoutExtension(path);
            float ppu = file == "E08_Crawler" ? 160f : 100f;

            bool changed = ti.textureType != TextureImporterType.Sprite
                           || ti.spriteImportMode != SpriteImportMode.Single
                           || !Mathf.Approximately(ti.spritePixelsPerUnit, ppu)
                           || !ti.alphaIsTransparency
                           || ti.mipmapEnabled;
            if (!changed) continue;

            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.spritePixelsPerUnit = ppu;
            ti.alphaIsTransparency = true;
            ti.mipmapEnabled = false;
            ti.SaveAndReimport();
        }
    }
}
