using UnityEngine;

// Ráfagas de partículas "voxel" (cuadraditos que se encogen) para dar vida a cada acción.
public static class EfectosJuego
{
    static Material mat;

    static Material ObtenerMaterial()
    {
        if (mat != null) return mat;
        Shader sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (sh == null) sh = Shader.Find("Sprites/Default");
        mat = new Material(sh);
        mat.name = "FX_Voxel_Runtime";
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
        return mat;
    }

    public static void Rafaga(Vector3 pos, Color color, int cantidad = 16, float velocidad = 2.6f,
                              float tam = 0.13f, float vida = 0.7f, float gravedad = 1.4f)
    {
        GameObject go = new GameObject("FX_Rafaga");
        go.transform.position = pos;
        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        ParticleSystem.MainModule main = ps.main;
        main.loop = false;
        main.playOnAwake = false;
        main.duration = 1f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(vida * 0.6f, vida);
        main.startSpeed = new ParticleSystem.MinMaxCurve(velocidad * 0.4f, velocidad);
        main.startSize = new ParticleSystem.MinMaxCurve(tam * 0.5f, tam);
        main.startColor = color;
        main.gravityModifier = gravedad;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = Mathf.Max(8, cantidad * 2);

        ParticleSystem.EmissionModule em = ps.emission;
        em.rateOverTime = 0f;
        em.SetBursts(new ParticleSystem.Burst[] { new ParticleSystem.Burst(0f, (short)cantidad) });

        ParticleSystem.ShapeModule sh = ps.shape;
        sh.shapeType = ParticleSystemShapeType.Sphere;
        sh.radius = 0.12f;

        ParticleSystem.SizeOverLifetimeModule sz = ps.sizeOverLifetime;
        sz.enabled = true;
        sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));

        ParticleSystemRenderer rend = go.GetComponent<ParticleSystemRenderer>();
        rend.sharedMaterial = ObtenerMaterial();

        ps.Play();
        Object.Destroy(go, vida + 1.5f);
    }

    public static void Polvo(Vector3 pos)
    {
        Rafaga(pos, new Color(0.55f, 0.65f, 0.7f, 1f), 5, 0.9f, 0.09f, 0.45f, -0.05f);
    }

    public static void Confeti(Vector3 pos)
    {
        Rafaga(pos, new Color(0.4f, 1.6f, 1.8f, 1f), 14, 3.2f, 0.14f, 0.9f, 1.8f);
        Rafaga(pos, new Color(2.0f, 1.1f, 0.3f, 1f), 10, 2.6f, 0.12f, 0.8f, 1.8f);
    }

    public static void Chispas(Vector3 pos, Color color)
    {
        Rafaga(pos, color, 18, 3.6f, 0.1f, 0.6f, 2.2f);
    }
}
