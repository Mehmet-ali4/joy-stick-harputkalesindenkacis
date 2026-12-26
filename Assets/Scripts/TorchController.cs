using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Light))]
public sealed class TorchController : MonoBehaviour
{
    [SerializeField] Transform flame;
    Light torch;
    float intensity;
    public bool IsTorchOn => torch != null && torch.isActiveAndEnabled;

    void Awake()
    {
        torch = GetComponent<Light>();
        torch.type = LightType.Point;
        intensity = torch.intensity;
        SetLit(torch.enabled);
    }

    public void SetLit(bool lit)
    {
        torch.enabled = lit;
        if (flame) flame.gameObject.SetActive(lit);
    }

    void Update()
    {
        if (!IsTorchOn) return;
        float flicker = 0.86f + 0.28f * Mathf.PerlinNoise(Time.time * 9f, 1.3f);
        torch.intensity = intensity * flicker;
        if (flame) flame.localScale = new Vector3(.56f, .56f * flicker, .56f);
    }
}
