using UnityEngine;

// Procedural hospital props built from Kit.Box and Kit.Tube, centred on (0, 0) standing on height 0.
public static class Props
{
    public static Transform Build(PropKind kind, Transform parent, Material main, Material accent, Material light, Material ink)
    {
        var root = new GameObject(kind.ToString()).transform;
        root.SetParent(parent, false);
        switch (kind)
        {
            case PropKind.Bed: Bed(root, main, accent, light, ink); break;
            case PropKind.Screen: Screen(root, main, accent); break;
            case PropKind.Cabinet: Cabinet(root, main, light, ink); break;
            case PropKind.DripStand: DripStand(root, accent, light, ink); break;
        }
        return root;
    }

    static void Bed(Transform root, Material main, Material accent, Material light, Material ink)
    {
        // Corner posts double as legs and headboard (-x, taller) / footboard (+x, lower) frames.
        for (int sx = -1; sx <= 1; sx += 2)
        {
            float x = sx * 1.01f, postTop = sx < 0 ? 0.93f : 0.70f;
            for (int sy = -1; sy <= 1; sy += 2)
            {
                float y = sy * 0.44f;
                Kit.Tube(root, ink, new Vector3(x, y, 0), new Vector3(x, y, 0.08f), 0.045f);
                Kit.Tube(root, main, new Vector3(x, y, 0.08f), new Vector3(x, y, postTop), 0.035f);
            }
            Kit.Tube(root, main, new Vector3(x, -0.44f, postTop - 0.01f), new Vector3(x, 0.44f, postTop - 0.01f), 0.035f);
            Kit.Box(root, main, new Vector3(x, 0, 0.26f), new Vector3(0.04f, 0.84f, postTop - 0.30f));
        }

        Kit.Box(root, main, new Vector3(0, 0, 0.22f), new Vector3(2.02f, 0.86f, 0.06f));
        for (int sy = -1; sy <= 1; sy += 2)
            Kit.Box(root, main, new Vector3(0, sy * 0.455f, 0.24f), new Vector3(1.96f, 0.04f, 0.16f));

        Kit.Box(root, light, new Vector3(0, 0, 0.28f), new Vector3(1.94f, 0.85f, 0.27f));
        Kit.Box(root, accent, new Vector3(0.325f, 0, 0.41f), new Vector3(1.31f, 0.90f, 0.17f));
        Kit.Box(root, accent, new Vector3(-0.68f, 0, 0.55f), new Vector3(0.38f, 0.64f, 0.11f));
    }

    static void Screen(Transform root, Material main, Material accent)
    {
        const int panels = 4;
        const float span = 2.4f, zig = 0.14f, top = 1.25f, r = 0.03f;
        Vector2 Joint(int i) => new Vector2(-span / 2 + i * span / panels, (i % 2 == 0 ? -1 : 1) * zig);

        for (int i = 0; i <= panels; i++)
        {
            Vector2 p = Joint(i);
            Kit.Tube(root, main, new Vector3(p.x, p.y, 0.10f), new Vector3(p.x, p.y, top), r);
            for (int s = -1; s <= 1; s += 2)
                Kit.Tube(root, main, new Vector3(p.x, p.y + s * 0.14f, 0.02f), new Vector3(p.x, p.y, 0.12f), 0.025f);
        }

        for (int i = 0; i < panels; i++)
        {
            Vector2 a = Joint(i), b = Joint(i + 1), mid = (a + b) / 2;
            Kit.Tube(root, main, new Vector3(a.x, a.y, 0.16f), new Vector3(b.x, b.y, 0.16f), r);
            Kit.Tube(root, main, new Vector3(a.x, a.y, top), new Vector3(b.x, b.y, top), r);
            var cloth = Kit.Box(root, accent, new Vector3(mid.x, mid.y, 0.18f), new Vector3(Vector2.Distance(a, b) - r, 0.025f, top - 0.20f));
            cloth.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg);
        }
    }

    static void Cabinet(Transform root, Material main, Material light, Material ink)
    {
        for (int sx = -1; sx <= 1; sx += 2)
            for (int sy = -1; sy <= 1; sy += 2)
                Kit.Tube(root, ink, new Vector3(sx * 0.22f, sy * 0.22f, 0), new Vector3(sx * 0.22f, sy * 0.22f, 0.12f), 0.045f);

        Kit.Box(root, main, new Vector3(0, 0, 0.12f), new Vector3(0.6f, 0.6f, 0.58f));

        // Drawer lines sit on +x and -y, the two sides facing the isometric camera.
        for (int i = 0; i < 3; i++)
        {
            float h = 0.25f + i * 0.16f;
            Kit.Box(root, light, new Vector3(0.305f, 0, h), new Vector3(0.015f, 0.48f, 0.025f));
            Kit.Box(root, light, new Vector3(0, -0.305f, h), new Vector3(0.48f, 0.015f, 0.025f));
        }

        Kit.Tube(root, ink, new Vector3(0, 0, 0.70f), new Vector3(0, 0, 0.85f), 0.095f);
        Kit.Tube(root, ink, new Vector3(0, 0, 0.84f), new Vector3(0, 0, 0.92f), 0.055f);
        var tips = new[] { new Vector3(0.11f, 0.08f, 1.15f), new Vector3(-0.10f, -0.07f, 1.10f), new Vector3(-0.02f, 0.10f, 1.04f) };
        foreach (var tip in tips)
        {
            Kit.Tube(root, light, new Vector3(0, 0, 0.90f), tip, 0.012f);
            Kit.Tube(root, light, tip + new Vector3(0, 0, -0.025f), tip + new Vector3(0, 0, 0.035f), 0.045f);
        }
    }

    static void DripStand(Transform root, Material accent, Material light, Material ink)
    {
        for (int i = 0; i < 4; i++)
        {
            float angle = i * Mathf.PI / 2, x = Mathf.Cos(angle) * 0.22f, y = Mathf.Sin(angle) * 0.22f;
            Kit.Tube(root, ink, new Vector3(0, 0, 0.07f), new Vector3(x, y, 0.06f), 0.022f);
            Kit.Tube(root, ink, new Vector3(x, y, 0), new Vector3(x, y, 0.06f), 0.032f);
        }

        Kit.Tube(root, light, new Vector3(0, 0, 0.06f), new Vector3(0, 0, 1.60f), 0.022f);
        Kit.Tube(root, light, new Vector3(-0.18f, 0, 1.58f), new Vector3(0.18f, 0, 1.58f), 0.016f);
        for (int sx = -1; sx <= 1; sx += 2)
            Kit.Tube(root, light, new Vector3(sx * 0.18f, 0, 1.58f), new Vector3(sx * 0.18f, 0, 1.63f), 0.014f);

        Kit.Tube(root, light, new Vector3(0.14f, 0, 1.48f), new Vector3(0.14f, 0, 1.58f), 0.01f);
        Kit.Box(root, light, new Vector3(0.14f, 0, 1.24f), new Vector3(0.12f, 0.06f, 0.24f));
        Kit.Tube(root, accent, new Vector3(0.14f, 0, 0.90f), new Vector3(0.14f, 0, 1.24f), 0.01f);
        Kit.Tube(root, accent, new Vector3(0.04f, 0, 0.78f), new Vector3(0.14f, 0, 0.90f), 0.01f);
    }
}
