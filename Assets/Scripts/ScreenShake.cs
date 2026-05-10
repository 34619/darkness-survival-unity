// ============================================================
// ScreenShake — Camera shake effect on damage
// Attach to Main Camera
// ============================================================
using UnityEngine;

public class ScreenShake : MonoBehaviour
{
    public static ScreenShake Instance;

    float shakeDuration = 0f;
    float shakeIntensity = 0f;
    Vector3 originalPos;

    void Awake()
    {
        Instance = this;
    }

    public static void Shake(float duration = 0.15f, float intensity = 0.3f)
    {
        if (Instance == null) return;
        Instance.shakeDuration = duration;
        Instance.shakeIntensity = intensity;
    }

    void LateUpdate()
    {
        if (shakeDuration > 0)
        {
            shakeDuration -= Time.deltaTime;
            float offsetX = Random.Range(-1f, 1f) * shakeIntensity;
            float offsetY = Random.Range(-1f, 1f) * shakeIntensity;
            transform.position += new Vector3(offsetX, offsetY, 0);
            shakeIntensity *= 0.9f; // decay
        }
    }
}
