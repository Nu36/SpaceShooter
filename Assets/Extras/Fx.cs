using UnityEngine;

public static class Fx
{
    static Material mat;

    public static Material Mat
    {
        get
        {
            if (mat == null)
            {
                Material baseMat = null;
                var sr = Object.FindAnyObjectByType<SpriteRenderer>();
                if (sr != null) baseMat = sr.sharedMaterial;
                if (baseMat == null) baseMat = new Material(Shader.Find("Sprites/Default"));
                mat = new Material(baseMat);
                mat.mainTexture = Art.Dot.texture;
            }
            return mat;
        }
    }

    static ParticleSystem NewSystem(string name, Transform parent, Vector3 pos)
    {
        var go = new GameObject(name);
        if (parent != null) go.transform.SetParent(parent, false);
        go.transform.position = pos;
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        return ps;
    }

    public static void Burst(Vector3 pos, Color color, int count, float speed, float size, float life, int order = 30)
    {
        var ps = NewSystem("FX_Burst", null, pos);

        var main = ps.main;
        main.duration = 1f;
        main.loop = false;
        main.playOnAwake = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.5f, life);
        main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.25f, speed);
        main.startSize = new ParticleSystem.MinMaxCurve(size * 0.5f, size);
        main.startColor = color;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.stopAction = ParticleSystemStopAction.Destroy;
        main.maxParticles = Mathf.Max(count, 10);

        var em = ps.emission;
        em.rateOverTime = 0f;
        em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 0.1f;

        var col = ps.colorOverLifetime;
        col.enabled = true;
        var g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(1f, 0.6f, 0.4f), 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
        col.color = g;

        var sz = ps.sizeOverLifetime;
        sz.enabled = true;
        sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.1f));

        var r = ps.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = Mat;
        r.sortingOrder = order;

        ps.Play();
    }

    public static ParticleSystem Thruster(Transform parent, Vector3 localPos)
    {
        var ps = NewSystem("FX_Thruster", parent, parent.position);
        ps.transform.localPosition = localPos;
        ps.transform.localRotation = Quaternion.identity;
        ps.transform.localScale = Vector3.one;

        var main = ps.main;
        main.loop = true;
        main.startLifetime = 0.35f;
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.18f, 0.3f);
        main.startColor = new Color(1f, 0.85f, 0.4f, 0.9f);
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.scalingMode = ParticleSystemScalingMode.Local;
        main.maxParticles = 80;

        var em = ps.emission;
        em.rateOverTime = 60f;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 0.06f;

        var vel = ps.velocityOverLifetime;
        vel.enabled = true;
        vel.space = ParticleSystemSimulationSpace.World;
        vel.x = 0f;
        vel.y = -3.5f;
        vel.z = 0f;

        var col = ps.colorOverLifetime;
        col.enabled = true;
        var g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(new Color(1f, 0.95f, 0.5f), 0f), new GradientColorKey(new Color(1f, 0.25f, 0.1f), 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
        col.color = g;

        var sz = ps.sizeOverLifetime;
        sz.enabled = true;
        sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));

        var r = ps.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = Mat;
        r.sortingOrder = -1;

        ps.Play();
        return ps;
    }

    public static Transform CreateStarfield(Transform parent)
    {
        var root = new GameObject("Starfield").transform;
        root.SetParent(parent, false);
        StarLayer(root, 1.2f, 0.04f, 0.08f, 0.35f, 14f, -202);
        StarLayer(root, 3.0f, 0.07f, 0.12f, 0.6f, 24f, -201);
        StarLayer(root, 6.5f, 0.10f, 0.18f, 0.85f, 14f, -200);
        return root;
    }

    static void StarLayer(Transform root, float speed, float sizeMin, float sizeMax, float alpha, float rate, int order)
    {
        var ps = NewSystem("Stars", root, root.position);

        var main = ps.main;
        main.loop = true;
        main.prewarm = true;
        main.useUnscaledTime = true;
        main.duration = 5f;
        main.startLifetime = 12f / speed;
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(sizeMin, sizeMax);
        main.startColor = new Color(0.8f, 0.9f, 1f, alpha);
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 600;

        var em = ps.emission;
        em.rateOverTime = rate;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(40f, 0.1f, 0.1f);

        var vel = ps.velocityOverLifetime;
        vel.enabled = true;
        vel.space = ParticleSystemSimulationSpace.World;
        vel.x = 0f;
        vel.y = -speed;
        vel.z = 0f;

        var r = ps.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = Mat;
        r.sortingOrder = order;

        ps.Play();
    }
}