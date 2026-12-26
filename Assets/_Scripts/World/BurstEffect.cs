using UnityEngine;

// small bursts of particles
[RequireComponent(typeof(ParticleSystem))]
public class BurstEffect : MonoBehaviour
{
    private const string PrefabPath = "Effects/Burst"; // inside a Resources folder

    [SerializeField] private int maxParticles = 800;

    private static ParticleSystem particles;

    public static void Spawn(Vector3 position, Color color, int count, float size)
    {
        if (particles == null)
        {
            BurstEffect effect = Instantiate(Resources.Load<BurstEffect>(PrefabPath));
            particles = effect.GetComponent<ParticleSystem>();
            ParticleSystem.MainModule settings = particles.main;
            settings.maxParticles = effect.maxParticles;
        }

        particles.transform.position = position;
        ParticleSystem.MainModule main = particles.main;
        Color darker = color * 0.7f;
        darker.a = 1f;
        main.startColor = new ParticleSystem.MinMaxGradient(color, darker);
        main.startSize = new ParticleSystem.MinMaxCurve(size * 0.5f, size);
        particles.Emit(count);
    }
}
