using UnityEngine;
using TMPro;
using DG.Tweening;

public enum TargetKind { Mob, Chest }

/// Кликабельная цель (моб или сундук): уровень, бейдж, подсветка при наведении,
/// баунс по клику и реакция на поражение.
public class Targetable : MonoBehaviour
{
    public TargetKind kind = TargetKind.Mob;
    public int level = 3;
    [Tooltip("Гейт: пока эта цель не побеждена, остальные цели нельзя наводить/кликать.")]
    public bool blocker;
    [Tooltip("На каком расстоянии рыцарь останавливается перед целью (если точка подхода не задана)")]
    public float approachDistance = 1.2f;

    [Header("Refs")]
    [Tooltip("Явная точка, к которой подходит рыцарь (ChestPoint / GoblinPoint). Если задана — используется она.")]
    public Transform approachPoint;
    public Animator animator;     // для моба (смерть/атака)
    public Transform chestLid;    // BoneTop у сундука
    public SpriteRenderer glow;   // эллипс-подсветка под целью

    [HideInInspector] public bool defeated;

    TextMeshProUGUI badge;
    Vector3 baseScale;
    Tween hoverTween;

    void Awake()
    {
        baseScale = transform.localScale;
        badge = GetComponentInChildren<TextMeshProUGUI>(true);
        RefreshBadge();
        if (glow) glow.enabled = false;
    }

    public void RefreshBadge() { if (badge) badge.text = level.ToString(); }

    /// Корень бейджа (Canvas) — «улетает» к игроку при поражении.
    public Transform BadgeRoot => badge ? badge.GetComponentInParent<Canvas>()?.transform : null;

    public void SetHover(bool on, bool beatable)
    {
        if (defeated) return;
        hoverTween?.Kill();
        hoverTween = transform.DOScale(baseScale * (on ? 1.12f : 1f), 0.15f).SetEase(Ease.OutBack);
        if (glow)
        {
            glow.enabled = on;
            glow.color = beatable ? new Color(0.35f, 1f, 0.45f, 0.9f)
                                  : new Color(1f, 0.28f, 0.22f, 0.9f);
        }
    }

    public void ClickBounce()
    {
        transform.DOKill();
        transform.localScale = baseScale;
        transform.DOPunchScale(baseScale * 0.18f, 0.3f, 6, 0.8f);
    }

    /// Точка, куда подойти рыцарю. Если задан approachPoint — берём его,
    /// иначе вычисляем со стороны, откуда идёт рыцарь (в плоскости XY экрана).
    public Vector3 ApproachPoint(Vector3 from)
    {
        if (approachPoint) return approachPoint.position;
        Vector3 t = transform.position;
        Vector3 dir = from - t; dir.z = 0f;
        if (dir.sqrMagnitude < 0.0001f) dir = Vector3.left;
        Vector3 p = t + dir.normalized * approachDistance;
        p.z = from.z;
        return p;
    }

    public void Defeat()
    {
        if (defeated) return;
        defeated = true;
        if (glow) glow.enabled = false;
        if (kind == TargetKind.Chest) OpenChest();
        else DieMob();
    }

    void OpenChest()
    {
        // подскок сундука при открытии + откидывание крышки
        transform.DOKill();
        transform.localScale = baseScale;
        Vector3 basePos = transform.position;
        transform.DOJump(basePos, 0.6f, 1, 0.45f).SetEase(Ease.OutQuad);
        transform.DOPunchScale(baseScale * 0.22f, 0.45f, 8, 0.7f);
        if (chestLid)
            chestLid.DOLocalRotate(new Vector3(-110f, 0f, 0f), 0.4f, RotateMode.LocalAxisAdd)
                    .SetEase(Ease.OutBack);
    }

    void DieMob()
    {
        if (animator) animator.SetTrigger("Death");
    }
}
