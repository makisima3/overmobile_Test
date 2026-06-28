using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using DG.Tweening;

/// Игрок-рыцарь: уровень, перемещение по вейпоинтам и боевые действия.
/// Сцена разложена в плоскости XY (ортокамера смотрит вдоль +Z), поэтому
/// перемещение идёт в XY, а Z сохраняется.
[RequireComponent(typeof(Animator))]
public class KnightController : MonoBehaviour
{
    public int level = 2;
    public float moveSpeed = 8.33f;
    public float rotSpeed = 12f;
    [Tooltip("Путевые точки-«дорога». Рыцарь проходит те из них, что лежат между ним и целью (по X).")]
    public Transform[] waypoints;

    [Header("Меч")]
    [Tooltip("Стартует ли рыцарь с мечом. По сценарию — нет: меч добывается из сундука.")]
    public bool startWithSword = false;
    [Tooltip("Имя кости меча в скелете (к ней прискинена геометрия клинка).")]
    public string swordBoneName = "Sword";
    [Tooltip("Длительность полёта меча из сундука в руку.")]
    public float swordFlyDuration = 0.8f;

    [HideInInspector] public bool busy;
    [HideInInspector] public bool dead;
    public bool HasSword { get; private set; }

    Animator anim;
    TextMeshProUGUI badge;
    Transform swordBone;
    float swordVisible;   // текущий масштаб кости меча (0 — спрятан, 1 — показан)
    float swordTarget;    // целевой масштаб (анимируем reveal через LateUpdate)

    void Awake()
    {
        anim = GetComponent<Animator>();
        badge = GetComponentInChildren<TextMeshProUGUI>(true);
        RefreshBadge();

        swordBone = FindDeep(transform, swordBoneName);
        HasSword = startWithSword;
        swordVisible = swordTarget = startWithSword ? 1f : 0f;
        if (swordBone) swordBone.localScale = Vector3.one * swordVisible;
    }

    /// Принудительно держим масштаб кости меча (после аниматора), чтобы клинок
    /// был спрятан/показан независимо от того, что пишет в кость анимация.
    void LateUpdate()
    {
        if (!swordBone) return;
        swordVisible = Mathf.MoveTowards(swordVisible, swordTarget, Time.deltaTime * 10f);
        swordBone.localScale = Vector3.one * swordVisible;
    }

    /// Рекурсивный поиск трансформа по имени (для кости меча в скелете).
    static Transform FindDeep(Transform root, string name)
    {
        if (root.name == name) return root;
        for (int i = 0; i < root.childCount; i++)
        {
            var r = FindDeep(root.GetChild(i), name);
            if (r) return r;
        }
        return null;
    }

    public void RefreshBadge() { if (badge) badge.text = level.ToString(); }

    /// Корень бейджа (Canvas) — к нему «прилетает» уровень побеждённой цели.
    public Transform BadgeRoot => badge ? badge.GetComponentInParent<Canvas>()?.transform : null;

    /// Прибавить уровень с «подскоком» цифры (вызывается, когда бейдж цели долетел).
    public void AddLevel(int amount)
    {
        level += amount;
        RefreshBadge();
        if (badge) badge.transform.DOPunchScale(badge.transform.localScale * 0.5f, 0.3f, 6, 0.8f);
    }

    public void EngageTarget(Targetable t, GameController gc)
    {
        if (busy || dead) return;
        StartCoroutine(EngageRoutine(t, gc));
    }

    IEnumerator EngageRoutine(Targetable t, GameController gc)
    {
        busy = true;

        Vector3 dest = t.ApproachPoint(transform.position);
        // Идём по дороге: проходим вейпоинты между рыцарем и точкой подхода, потом к ней.
        if (Fx.I) Fx.I.Footsteps(true);
        foreach (var p in BuildPath(transform.position, dest))
            yield return MoveTo(p);
        if (Fx.I) Fx.I.Footsteps(false);

        yield return FaceTowards(t.transform.position, 0.2f);

        if (t.kind == TargetKind.Chest)
        {
            yield return Strike();            // та же атака, что и по гоблину
            t.Defeat();                       // сундук открывается и подпрыгивает
            if (Fx.I) { Fx.I.Charge(transform.position); Fx.I.Sound(Fx.I.chestOpen); } // электро-заряд на рыцаре
            gc.OnLevelGained(this, t, 3);     // бейдж «3» летит к игроку, число растёт
            yield return FlySwordRoutine(t.transform.position); // меч выпрыгивает из сундука и прилетает в руку
            busy = false;
        }
        else // моб
        {
            if (level >= t.level)
            {
                yield return Strike();        // игрок сильнее — добиваем рано
                t.Defeat();
                if (Fx.I) { Fx.I.HitExplosion(t.transform.position); Fx.I.Sound(Fx.I.mobDeath); } // взрыв по мобу
                gc.OnLevelGained(this, t, t.level);
                yield return new WaitForSeconds(0.7f);
                busy = false;
            }
            else
            {
                if (t.animator) t.animator.SetTrigger("Attack");
                if (Fx.I) { Fx.I.HitExplosion(transform.position); Fx.I.Sound(Fx.I.playerHurt); } // удар по рыцарю
                yield return new WaitForSeconds(0.4f);
                anim.SetTrigger("Death");
                if (Fx.I) Fx.I.Sound(Fx.I.playerDeath);
                dead = true;
                gc.OnPlayerDied(this, t);
            }
        }
    }

    /// Один удар рыцаря: триггер атаки + звук взмаха и пауза до момента «попадания».
    IEnumerator Strike()
    {
        anim.SetTrigger("Attack");
        if (Fx.I) Fx.I.Sound(Fx.I.attack);
        yield return new WaitForSeconds(0.3f);
    }

    /// Меч выпрыгивает из открытого сундука (спрайт sword_blur), летит по дуге к руке
    /// рыцаря, на прилёте вспышка (Hit 013) маскирует появление клинка в руке.
    IEnumerator FlySwordRoutine(Vector3 chestPos)
    {
        Vector3 hand = (swordBone ? swordBone.position : transform.position + Vector3.up);
        Vector3 fromZ = new Vector3(chestPos.x, chestPos.y + 0.4f, -1f);  // ближе к камере, чтобы спрайт был поверх
        Vector3 toZ = new Vector3(hand.x, hand.y, -1f);

        GameObject spr = Fx.I ? Fx.I.SpawnSwordSprite(fromZ) : null;
        if (spr)
        {
            spr.transform.DOJump(toZ, 1.5f, 1, swordFlyDuration).SetEase(Ease.InOutQuad);        // дуга от сундука к руке
            spr.transform.DORotate(new Vector3(0f, 0f, -540f), swordFlyDuration, RotateMode.FastBeyond360); // «вращение в полёте»
        }

        yield return new WaitForSeconds(swordFlyDuration);

        if (Fx.I) Fx.I.PickupBurst(hand + new Vector3(-0.3f, -0.3f, 0f)); // вспышка чуть влево-вниз, под ней меч появляется в руке
        GiveSword();
        if (spr) Destroy(spr);
        yield return new WaitForSeconds(0.2f);
    }

    /// Показать меч в руке рыцаря (плавно через LateUpdate).
    public void GiveSword() { HasSword = true; swordTarget = 1f; }

    /// Путь к цели: вейпоинты, лежащие по X между рыцарём и точкой подхода,
    /// отсортированные по ходу движения, и в конце сама точка подхода.
    List<Vector3> BuildPath(Vector3 from, Vector3 dest)
    {
        var path = new List<Vector3>();
        float dir = Mathf.Sign(dest.x - from.x);
        if (dir == 0f) dir = 1f;

        if (waypoints != null)
        {
            var mids = new List<Transform>();
            foreach (var w in waypoints)
            {
                if (!w) continue;
                bool ahead = (w.position.x - from.x) * dir > 0.05f;   // дальше старта по ходу
                bool before = (dest.x - w.position.x) * dir > 0.05f;  // ещё не доходя цели
                if (ahead && before) mids.Add(w);
            }
            mids.Sort((a, b) => a.position.x.CompareTo(b.position.x) * (dir > 0f ? 1 : -1));
            foreach (var w in mids) path.Add(w.position);
        }

        path.Add(dest);
        return path;
    }

    IEnumerator MoveTo(Vector3 dest)
    {
        anim.SetBool("Moving", true);
        while (true)
        {
            Vector3 p = transform.position;
            Vector3 flat = dest - p; flat.z = 0f;   // движемся в плоскости экрана XY
            if (flat.magnitude < 0.05f) break;

            FaceHorizontal(dest.x - p.x);
            transform.position = Vector3.MoveTowards(p, new Vector3(dest.x, dest.y, p.z), moveSpeed * Time.deltaTime);
            yield return null;
        }
        anim.SetBool("Moving", false);
    }

    /// Разворот рыцаря по горизонтали движения (рывок влево/вправо вокруг оси Y).
    void FaceHorizontal(float dx)
    {
        if (Mathf.Abs(dx) < 0.001f) return;
        Quaternion look = Quaternion.Euler(0f, dx > 0f ? 90f : -90f, 0f);
        transform.rotation = Quaternion.Slerp(transform.rotation, look, Time.deltaTime * rotSpeed);
    }

    IEnumerator FaceTowards(Vector3 target, float dur)
    {
        float dx = target.x - transform.position.x;
        if (Mathf.Abs(dx) < 0.001f) yield break;
        Quaternion look = Quaternion.Euler(0f, dx > 0f ? 90f : -90f, 0f);
        Quaternion start = transform.rotation;
        float t = 0f;
        while (t < dur)
        {
            t += Time.deltaTime;
            transform.rotation = Quaternion.Slerp(start, look, t / dur);
            yield return null;
        }
    }
}
