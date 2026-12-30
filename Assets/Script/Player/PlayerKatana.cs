using System.Collections;
using UnityEngine;

/// <summary>
/// 主角近战「武士刀」刀光：按空格在人物朝向前方显示扇形刀光，短暂停留后消失；
/// 显示期间由同物体上的 Attack（2D 触发器）负责命中与扣血，不需要攻击动画。
/// 扇形碰撞体与刀光网格都由这里的参数在运行时生成，调半径 / 张角即可同时改判定与表现。
/// </summary>
[RequireComponent(typeof(Attack))]
[RequireComponent(typeof(PolygonCollider2D))]
public class PlayerKatana : MonoBehaviour
{
    [Header("输入")]
    [SerializeField] private KeyCode attackKey = KeyCode.Space;

    [Header("扇形刀光")]
    [Tooltip("扇形半径")]
    [SerializeField] private float radius = 2.2f;
    [Tooltip("刀刃内侧半径占半径的比例，越小刀刃越宽")]
    [Range(0f, 0.95f)] [SerializeField] private float innerRadiusRatio = 0.35f;
    [Tooltip("扇形总张角（度），以角色朝向为中心左右各一半")]
    [Range(10f, 180f)] [SerializeField] private float angle = 110f;
    [Range(4, 64)] [SerializeField] private int arcSegments = 16;

    [Header("表现")]
    [Tooltip("刀光从出现到消失的时间")]
    [SerializeField] private float visualDuration = 0.2f;
    [Tooltip("刀刃内缘颜色（淡、透）")]
    [SerializeField] private Color innerColor = new Color(0.55f, 0.85f, 1f, 0.15f);
    [Tooltip("刀刃外缘颜色（亮、实）")]
    [SerializeField] private Color outerColor = Color.white;
    [Tooltip("挥刀时刀光额外摆动的角度（度）")]
    [SerializeField] private float sweepAngle = 30f;
    [SerializeField] private float startScale = 0.85f;
    [SerializeField] private float endScale = 1.08f;
    [SerializeField] private string sortingLayerName = "player";
    [SerializeField] private int sortingOrder = 10;

    private Attack attack;
    private PolygonCollider2D polygon;
    private PlayerMove player;
    private Transform visual;
    private MeshRenderer visualRenderer;
    private Material visualMaterial;
    private Coroutine visualCoroutine;

    private void Awake()
    {
        attack = GetComponent<Attack>();
        polygon = GetComponent<PolygonCollider2D>();
        player = GetComponentInParent<PlayerMove>();

        BuildCollider();
        BuildVisual();
    }

    private void OnDestroy()
    {
        if (visualMaterial != null) Destroy(visualMaterial);
        if (visual != null)
        {
            MeshFilter filter = visual.GetComponent<MeshFilter>();
            if (filter != null && filter.sharedMesh != null) Destroy(filter.sharedMesh);
        }
    }

    private void Update()
    {
        if (Input.GetKeyDown(attackKey)) TryAttack();
    }

    /// <summary>朝人物最后朝向挥出一刀：旋转判定框并播放扇形刀光。</summary>
    public void TryAttack()
    {
        if (player != null && (player.IsDead || player.IsBagOpen || player.IsHurt)) return;

        Vector2 dir = player != null ? player.GetLastMoveDirection() : Vector2.down;
        if (dir.sqrMagnitude < 0.000001f) dir = Vector2.down;

        transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);

        if (!attack.StartAttack()) return;

        if (visualCoroutine != null) StopCoroutine(visualCoroutine);
        visualCoroutine = StartCoroutine(PlayVisual());
    }

    #region 触发框与刀光形状

    /// <summary>生成扇形（顶点在自身原点、朝本地 +X 方向展开）的 2D 多边形碰撞体。</summary>
    private void BuildCollider()
    {
        int count = arcSegments + 2;
        Vector2[] points = new Vector2[count];
        float half = angle * 0.5f * Mathf.Deg2Rad;

        points[0] = Vector2.zero;
        for (int i = 0; i <= arcSegments; i++)
        {
            float a = Mathf.Lerp(-half, half, i / (float)arcSegments);
            points[i + 1] = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius;
        }

        polygon.pathCount = 1;
        polygon.SetPath(0, points);
    }

    private void BuildVisual()
    {
        GameObject visualObject = new GameObject("KatanaBladeVisual");
        visual = visualObject.transform;
        visual.SetParent(transform, false);

        MeshFilter filter = visualObject.AddComponent<MeshFilter>();
        visualRenderer = visualObject.AddComponent<MeshRenderer>();
        filter.sharedMesh = BuildMesh();

        Shader shader = Shader.Find("Sprites/Default");
        if (shader == null) shader = Shader.Find("UI/Default");
        if (shader != null)
        {
            visualMaterial = new Material(shader) { name = "RuntimeKatanaBlade" };
            visualRenderer.sharedMaterial = visualMaterial;
        }

        visualRenderer.sortingLayerName = sortingLayerName;
        visualRenderer.sortingOrder = sortingOrder;
        visualRenderer.enabled = false;
    }

    /// <summary>
    /// 月牙形刀刃网格：沿扇形张角铺开，两端收尖、中间最宽；内缘用 innerColor、外缘用 outerColor。
    /// </summary>
    private Mesh BuildMesh()
    {
        int segs = Mathf.Max(2, arcSegments);
        Vector3[] vertices = new Vector3[(segs + 1) * 2];
        Color[] colors = new Color[(segs + 1) * 2];
        Vector2[] uvs = new Vector2[(segs + 1) * 2];
        int[] triangles = new int[segs * 6];

        float half = angle * 0.5f * Mathf.Deg2Rad;
        float innerMin = radius * innerRadiusRatio;

        for (int i = 0; i <= segs; i++)
        {
            float t = i / (float)segs;
            float u = t * 2f - 1f;                      // -1 → 1
            float a = Mathf.Lerp(-half, half, t);
            Vector2 dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));

            // 两端收尖：|u| = 1 时内缘与外缘重合，中间 u = 0 时内缘半径最小
            float taper = Mathf.Pow(Mathf.Abs(u), 2f);
            float innerR = Mathf.Lerp(innerMin, radius, taper);

            int vi = i * 2;
            vertices[vi] = dir * innerR;
            vertices[vi + 1] = dir * radius;
            colors[vi] = innerColor;
            colors[vi + 1] = outerColor;
            uvs[vi] = new Vector2(t, 0f);
            uvs[vi + 1] = new Vector2(t, 1f);
        }

        for (int i = 0; i < segs; i++)
        {
            int vi = i * 2;
            int ti = i * 6;
            triangles[ti] = vi;
            triangles[ti + 1] = vi + 1;
            triangles[ti + 2] = vi + 2;
            triangles[ti + 3] = vi + 1;
            triangles[ti + 4] = vi + 3;
            triangles[ti + 5] = vi + 2;
        }

        Mesh mesh = new Mesh { name = "KatanaBlade" };
        mesh.vertices = vertices;
        mesh.colors = colors;
        mesh.uv = uvs;
        mesh.triangles = triangles;
        mesh.RecalculateBounds();
        return mesh;
    }

    #endregion

    #region 刀光播放

    private IEnumerator PlayVisual()
    {
        if (visual == null || visualRenderer == null)
        {
            visualCoroutine = null;
            yield break;
        }

        visualRenderer.enabled = true;
        float elapsed = 0f;

        while (elapsed < visualDuration)
        {
            elapsed += Time.deltaTime;
            float p = Mathf.Clamp01(elapsed / visualDuration);
            float ease = 1f - Mathf.Pow(1f - p, 3f);    // 先快后慢

            // 刀刃从一侧扫到另一侧，同时略微放大，后半段淡出
            visual.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(sweepAngle * 0.5f, -sweepAngle * 0.5f, ease));
            float scale = Mathf.Lerp(startScale, endScale, ease);
            visual.localScale = new Vector3(scale, scale, 1f);

            float fade = p < 0.35f ? 1f : 1f - Mathf.InverseLerp(0.35f, 1f, p);
            if (visualMaterial != null)
                visualMaterial.SetColor("_Color", new Color(1f, 1f, 1f, fade));

            yield return null;
        }

        visualRenderer.enabled = false;
        visualCoroutine = null;
    }

    #endregion
}
