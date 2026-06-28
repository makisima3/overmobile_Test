using UnityEngine;

/// Центральный диспетчер визуальных и звуковых эффектов playable.
/// Висит на объекте "Fx" в сцене, вызывается из геймплейных скриптов через Fx.I.
/// VFX — префабы со SpriteFlipbookFX; звуки — одиночные клипы, музыка/шаги — зацикленные.
public class Fx : MonoBehaviour
{
    public static Fx I;

    [Header("VFX префабы (SpriteFlipbookFX)")]
    public GameObject hitExplosionPrefab;   // взрыв-попадание по мобу
    public GameObject chargePrefab;         // электрический заряд на рыцаре при открытии сундука
    public GameObject pickupExplosionPrefab;// вспышка, маскирующая появление меча в руке рыцаря
    public float vfxScale = 1f;
    public Vector3 vfxOffset = new Vector3(0f, 1f, -0.5f);  // приподнять и придвинуть к камере

    [Header("Меч из сундука")]
    public Sprite swordBlur;                // спрайт летящего меча (sword_blur)
    public float swordSpriteScale = 0.075f; // масштаб спрайта меча в полёте

    [Header("SFX клипы")]
    public AudioClip attack;        // взмах/удар рыцаря
    public AudioClip hit;           // взрыв-попадание
    public AudioClip mobDeath;      // смерть моба
    public AudioClip chestOpen;     // открытие сундука / заряд
    public AudioClip levelUp;       // апгрейд уровня (бейдж долетел)
    public AudioClip playerHurt;    // рыцаря бьют
    public AudioClip playerDeath;   // смерть рыцаря
    public AudioClip victory;       // победа
    public AudioClip click;         // клик по цели
    public AudioClip footstep;      // шаги (loop)

    [Header("Музыка")]
    public AudioClip music;
    [Range(0f, 1f)] public float musicVolume = 0.4f;
    [Range(0f, 1f)] public float sfxVolume = 1f;

    AudioSource sfxSrc;
    AudioSource musicSrc;
    AudioSource stepSrc;

    void Awake()
    {
        I = this;
        sfxSrc = AddSource(loop: false);
        musicSrc = AddSource(loop: true);
        musicSrc.volume = musicVolume;
        stepSrc = AddSource(loop: true);
    }

    /// Создаёт 2D-источник звука (без 3D-панорамы, не играет на старте) на этом объекте.
    AudioSource AddSource(bool loop)
    {
        var src = gameObject.AddComponent<AudioSource>();
        src.playOnAwake = false;
        src.spatialBlend = 0f;
        src.loop = loop;
        return src;
    }

    void Start()
    {
        if (music) { musicSrc.clip = music; musicSrc.Play(); }
    }

    /// Разовый звук поверх (один из клипов выше).
    public void Sound(AudioClip c, float vol = 1f)
    {
        if (c) sfxSrc.PlayOneShot(c, sfxVolume * vol);
    }

    /// Зацикленные шаги во время ходьбы.
    public void Footsteps(bool on)
    {
        if (!footstep) return;
        if (on) { if (!stepSrc.isPlaying) { stepSrc.clip = footstep; stepSrc.Play(); } }
        else stepSrc.Stop();
    }

    GameObject SpawnFX(GameObject prefab, Vector3 pos)
    {
        if (!prefab) return null;
        var go = Instantiate(prefab, pos + vfxOffset, prefab.transform.rotation);
        go.transform.localScale = prefab.transform.localScale * vfxScale;
        return go;
    }

    /// Взрыв-попадание на позиции (моб/рыцарь) + звук удара.
    public void HitExplosion(Vector3 pos) { SpawnFX(hitExplosionPrefab, pos); Sound(hit); }

    /// Электрический заряд на позиции (рыцарь при открытии сундука).
    public void Charge(Vector3 pos) { SpawnFX(chargePrefab, pos); }

    /// Вспышка, маскирующая появление меча в руке рыцаря (+ звук удара).
    public void PickupBurst(Vector3 pos) { SpawnFX(pickupExplosionPrefab, pos); Sound(hit); }

    /// Спавнит спрайт летящего меча (sword_blur) в указанной точке. Возвращает объект для твина.
    public GameObject SpawnSwordSprite(Vector3 pos)
    {
        if (!swordBlur) return null;
        var go = new GameObject("SwordPickup");
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = swordBlur;
        sr.sortingOrder = 50;
        go.transform.position = pos;
        go.transform.localScale = Vector3.one * swordSpriteScale;
        return go;
    }
}
