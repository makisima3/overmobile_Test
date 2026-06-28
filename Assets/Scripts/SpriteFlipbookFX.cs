using UnityEngine;

/// Проигрывает спрайтовую секвенцию (flipbook) на SpriteRenderer с заданным fps,
/// затем (если не loop) уничтожает объект. Используется для VFX-секвенций из Materials/FX.
[RequireComponent(typeof(SpriteRenderer))]
public class SpriteFlipbookFX : MonoBehaviour
{
    public Sprite[] frames;
    public float fps = 15f;        // секвенции в проекте — 15 кадров/сек
    public bool loop = false;

    SpriteRenderer sr;
    float t;
    int idx = -1;

    void Awake() { sr = GetComponent<SpriteRenderer>(); }

    void OnEnable()
    {
        t = 0f; idx = -1;
        if (frames != null && frames.Length > 0) { sr.sprite = frames[0]; idx = 0; }
    }

    void Update()
    {
        if (frames == null || frames.Length == 0) return;
        t += Time.deltaTime;
        int i = Mathf.FloorToInt(t * fps);
        if (i >= frames.Length)
        {
            if (loop) { t = 0f; i = 0; }
            else { Destroy(gameObject); return; }
        }
        if (i != idx) { idx = i; sr.sprite = frames[i]; }
    }
}
