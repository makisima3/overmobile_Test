using UnityEngine;

/// Держит объект (бейдж уровня) развёрнутым к камере.
[DisallowMultipleComponent]
public class Billboard : MonoBehaviour
{
    Camera cam;

    void Awake() { cam = Camera.main; }

    void LateUpdate()
    {
        if (cam == null) cam = Camera.main;
        if (cam == null) return;
        transform.rotation = cam.transform.rotation;
    }
}
