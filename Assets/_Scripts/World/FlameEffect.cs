using UnityEngine;

// flames and embers of a fire
public class FlameEffect : MonoBehaviour
{
    [SerializeField] private ParticleSystem flames;
    [SerializeField] private ParticleSystem embers;
    [SerializeField] private float flameRate = 34f;
    [SerializeField] private float emberRate = 6f;

    // strength 0 is out, 1 is full
    public void Show(float strength, float size)
    {
        ParticleSystem.EmissionModule flameEmission = flames.emission;
        flameEmission.rateOverTimeMultiplier = flameRate * strength;
        ParticleSystem.EmissionModule emberEmission = embers.emission;
        emberEmission.rateOverTimeMultiplier = emberRate * strength;
        transform.localScale = Vector3.one * (size * Mathf.Lerp(0.55f, 1f, strength));
    }
}
