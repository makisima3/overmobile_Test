using UnityEngine;
using DG.Tweening;

/// Ввод (наведение/клик по целям) и оркестрация сценария.
public class GameController : MonoBehaviour
{
    public KnightController knight;
    public Targetable[] targets;
    public LayerMask clickMask = ~0;

    Camera cam;
    Targetable hovered;

    void Start() { cam = Camera.main; }

    void Update()
    {
        if (cam == null) cam = Camera.main;
        if (knight == null || knight.dead) { ClearHover(); return; }

        Targetable hit = (knight.busy) ? null : Raycast();
        if (IsLocked(hit)) hit = null;   // пока жив гейт-моб — остальные цели недоступны

        if (hit != hovered)
        {
            if (hovered) hovered.SetHover(false, false);
            hovered = hit;
            if (hovered && !hovered.defeated)
                hovered.SetHover(true, Beatable(hovered));
        }

        if (Input.GetMouseButtonDown(0) && hovered != null && !hovered.defeated && !knight.busy)
        {
            hovered.ClickBounce();
            if (Fx.I) Fx.I.Sound(Fx.I.click);
            knight.EngageTarget(hovered, this);
            hovered.SetHover(false, false);
            hovered = null;
        }
    }

    void ClearHover()
    {
        if (hovered) hovered.SetHover(false, false);
        hovered = null;
    }

    bool Beatable(Targetable t) => t.kind == TargetKind.Chest || knight.level >= t.level;

    /// Цель заблокирована, если существует ещё не побеждённый гейт-моб (blocker),
    /// и это не сам этот гейт. Сам гейт всегда доступен.
    bool IsLocked(Targetable t)
    {
        if (t == null || t.blocker || targets == null) return false;
        foreach (var b in targets)
            if (b && b.blocker && !b.defeated) return true;
        return false;
    }

    Targetable Raycast()
    {
        if (cam == null) return null;
        Ray r = cam.ScreenPointToRay(Input.mousePosition);
        RaycastHit h;
        if (Physics.Raycast(r, out h, 100f, clickMask))
            return h.collider.GetComponentInParent<Targetable>();
        return null;
    }

    /// Бейдж побеждённой цели «прилетает» в бейдж игрока и исчезает,
    /// а число игрока подрастает в момент прилёта.
    public void OnLevelGained(KnightController k, Targetable t, int gain)
    {
        Transform from = t ? t.BadgeRoot : null;
        Transform to = k ? k.BadgeRoot : null;
        if (from == null || to == null) { if (k) k.AddLevel(gain); return; }

        Vector3 baseScale = from.localScale;
        from.SetParent(null, true);            // отвязываем, чтобы летел в мире
        from.DORotate(Vector3.zero, 0.5f);     // держим лицом к камере во время полёта
        from.DOScale(baseScale * 0.25f, 0.5f).SetEase(Ease.InBack);
        from.DOMove(to.position, 0.5f).SetEase(Ease.InBack)
            .OnComplete(() =>
            {
                k.AddLevel(gain);              // число растёт в момент прилёта
                Destroy(from.gameObject);
                if (Fx.I) Fx.I.Sound(Fx.I.levelUp);
                if (Fx.I && !k.dead && AllDefeated()) Fx.I.Sound(Fx.I.victory);  // все цели побеждены
            });
    }

    /// Все ли цели сценария побеждены (для финального победного звука).
    bool AllDefeated()
    {
        if (targets == null) return false;
        foreach (var t in targets)
            if (t && !t.defeated) return false;
        return true;
    }

    /// Хук на гибель игрока (вызывается из KnightController). Зарезервирован под
    /// экран поражения / рестарт — пока без логики.
    public void OnPlayerDied(KnightController k, Targetable t) { }
}
