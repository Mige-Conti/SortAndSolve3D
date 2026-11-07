using System.IO;
using UnityEditor;
using UnityEngine;

// Genera por código las texturas, sprites y materiales que usan el diorama y la interfaz.
public static class GeneradorRecursos
{
    public const string CarpetaSprites = "Assets/_Project/Sprites/UI_Generated";
    public const string CarpetaTexturas = "Assets/_Project/Textures/Generated";
    public const string CarpetaMateriales = "Assets/_Project/Materials/Diorama";

    // ---------------------------------------------------------------- utilidades
    private static string RutaCompleta(string rutaAsset)
    {
        string raiz = Directory.GetParent(Application.dataPath).FullName;
        return Path.Combine(raiz, rutaAsset);
    }

    private static void AsegurarCarpeta(string rutaAsset)
    {
        Directory.CreateDirectory(RutaCompleta(rutaAsset));
    }

    private static string GuardarPng(Texture2D tex, string rutaAsset, bool esSprite, Vector4 borde)
    {
        AsegurarCarpeta(Path.GetDirectoryName(rutaAsset).Replace("\\", "/"));
        File.WriteAllBytes(RutaCompleta(rutaAsset), tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(rutaAsset, ImportAssetOptions.ForceUpdate);

        TextureImporter imp = AssetImporter.GetAtPath(rutaAsset) as TextureImporter;
        if (imp != null)
        {
            imp.textureType = esSprite ? TextureImporterType.Sprite : TextureImporterType.Default;
            if (esSprite)
            {
                imp.spriteImportMode = SpriteImportMode.Single;
                imp.spriteBorder = borde;
                imp.spritePixelsPerUnit = 100f;
                imp.alphaIsTransparency = true;
                imp.mipmapEnabled = false;
            }
            imp.filterMode = FilterMode.Bilinear;
            imp.wrapMode = esSprite ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.SaveAndReimport();
        }
        return rutaAsset;
    }

    public static Sprite CargarSprite(string nombre)
    {
        return AssetDatabase.LoadAssetAtPath<Sprite>(CarpetaSprites + "/" + nombre + ".png");
    }

    public static Texture2D CargarTextura(string nombre)
    {
        return AssetDatabase.LoadAssetAtPath<Texture2D>(CarpetaTexturas + "/" + nombre + ".png");
    }

    private static Texture2D NuevaTextura(int w, int h)
    {
        Texture2D t = new Texture2D(w, h, TextureFormat.RGBA32, false);
        t.filterMode = FilterMode.Bilinear;
        return t;
    }

    // ---------------------------------------------------------------- sprites de interfaz
    public static void GenerarSprites()
    {
        GuardarPng(RectRedondeado(128, 30f, 0f, 0f), CarpetaSprites + "/UI_Panel.png", true, new Vector4(40, 40, 40, 40));
        GuardarPng(RectRedondeado(128, 30f, 4f, 0f), CarpetaSprites + "/UI_Borde.png", true, new Vector4(40, 40, 40, 40));
        GuardarPng(Resplandor(128, 22f), CarpetaSprites + "/UI_Resplandor.png", true, new Vector4(52, 52, 52, 52));
        GuardarPng(RectRedondeado(64, 12f, 0f, 0f), CarpetaSprites + "/UI_Barra.png", true, new Vector4(16, 16, 16, 16));
        GuardarPng(Corazon(new Color(0.2f, 0.9f, 1f), new Color(0.85f, 1f, 1f)), CarpetaSprites + "/UI_CorazonLleno.png", true, Vector4.zero);
        GuardarPng(Corazon(new Color(0.12f, 0.17f, 0.22f), new Color(0.35f, 0.45f, 0.52f)), CarpetaSprites + "/UI_CorazonVacio.png", true, Vector4.zero);
        GuardarPng(Estrella(new Color(1f, 0.82f, 0.2f), new Color(1f, 0.95f, 0.6f)), CarpetaSprites + "/UI_EstrellaLlena.png", true, Vector4.zero);
        GuardarPng(Estrella(new Color(0.15f, 0.2f, 0.26f), new Color(0.35f, 0.42f, 0.5f)), CarpetaSprites + "/UI_EstrellaVacia.png", true, Vector4.zero);
        GuardarPng(VinetaRadial(256), CarpetaSprites + "/UI_Vineta.png", true, Vector4.zero);
        GuardarPng(Lineas(128), CarpetaSprites + "/UI_Lineas.png", true, Vector4.zero);
        AssetDatabase.Refresh();
    }

    // Rectángulo redondeado: relleno (borde = 0) o solo contorno
    private static Texture2D RectRedondeado(int size, float radio, float borde, float inutil)
    {
        Texture2D tex = NuevaTextura(size, size);
        Color[] px = new Color[size * size];
        float mitad = size * 0.5f - 1f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float d = DistanciaCaja(x + 0.5f - size * 0.5f, y + 0.5f - size * 0.5f, mitad, radio);
                float a;
                if (borde <= 0f) a = Mathf.Clamp01(0.5f - d);
                else a = Mathf.Clamp01(0.5f - (Mathf.Abs(d + borde * 0.5f) - borde * 0.5f));
                px[y * size + x] = new Color(1f, 1f, 1f, a);
            }
        }
        tex.SetPixels(px);
        tex.Apply();
        return tex;
    }

    private static float DistanciaCaja(float px, float py, float mitad, float radio)
    {
        float qx = Mathf.Abs(px) - (mitad - radio);
        float qy = Mathf.Abs(py) - (mitad - radio);
        float fuera = new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude;
        float dentro = Mathf.Min(Mathf.Max(qx, qy), 0f);
        return fuera + dentro - radio;
    }

    // Halo difuso para dar efecto neón detrás de los paneles
    private static Texture2D Resplandor(int size, float inset)
    {
        Texture2D tex = NuevaTextura(size, size);
        Color[] px = new Color[size * size];
        float mitad = size * 0.5f - inset;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float d = DistanciaCaja(x + 0.5f - size * 0.5f, y + 0.5f - size * 0.5f, mitad, 16f);
                float a = d <= 0f ? 1f : Mathf.Exp(-d / 6.5f);
                px[y * size + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(a));
            }
        }
        tex.SetPixels(px);
        tex.Apply();
        return tex;
    }

    private static Texture2D Corazon(Color relleno, Color contorno)
    {
        int size = 128;
        Texture2D tex = NuevaTextura(size, size);
        Color[] px = new Color[size * size];
        const int ss = 4;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float acum = 0f;
                Color col = Color.clear;
                for (int sy = 0; sy < ss; sy++)
                {
                    for (int sx = 0; sx < ss; sx++)
                    {
                        float u = (x + (sx + 0.5f) / ss) / size * 2f - 1f;
                        float v = (y + (sy + 0.5f) / ss) / size * 2f - 1f;
                        float nx = u * 1.25f;
                        float ny = v * 1.25f + 0.12f;
                        float f = Mathf.Pow(nx * nx + ny * ny - 1f, 3f) - nx * nx * ny * ny * ny;
                        if (f <= 0f)
                        {
                            acum += 1f;
                            Color c = f > -0.08f ? contorno : Color.Lerp(relleno, Color.Lerp(relleno, Color.white, 0.35f), Mathf.Clamp01(v * 0.5f + 0.4f));
                            col += c;
                        }
                    }
                }
                float cobertura = acum / (ss * ss);
                if (acum > 0f)
                {
                    col /= acum;
                    px[y * size + x] = new Color(col.r, col.g, col.b, cobertura);
                }
                else px[y * size + x] = Color.clear;
            }
        }
        tex.SetPixels(px);
        tex.Apply();
        return tex;
    }

    private static Texture2D Estrella(Color relleno, Color contorno)
    {
        int size = 128;
        Texture2D tex = NuevaTextura(size, size);
        Color[] px = new Color[size * size];
        Vector2[] pts = new Vector2[10];
        for (int i = 0; i < 10; i++)
        {
            float ang = Mathf.PI / 2f + i * Mathf.PI / 5f;
            float r = (i % 2 == 0) ? 0.92f : 0.4f;
            pts[i] = new Vector2(Mathf.Cos(ang) * r, Mathf.Sin(ang) * r - 0.04f);
        }
        const int ss = 4;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                int dentro = 0;
                for (int sy = 0; sy < ss; sy++)
                    for (int sx = 0; sx < ss; sx++)
                    {
                        Vector2 p = new Vector2((x + (sx + 0.5f) / ss) / size * 2f - 1f, (y + (sy + 0.5f) / ss) / size * 2f - 1f);
                        if (PuntoEnPoligono(p, pts)) dentro++;
                    }
                if (dentro == 0) { px[y * size + x] = Color.clear; continue; }
                float v = (float)y / size;
                Color c = Color.Lerp(relleno, contorno, Mathf.Clamp01(v * 0.8f));
                px[y * size + x] = new Color(c.r, c.g, c.b, (float)dentro / (ss * ss));
            }
        }
        tex.SetPixels(px);
        tex.Apply();
        return tex;
    }

    private static bool PuntoEnPoligono(Vector2 p, Vector2[] poli)
    {
        bool dentro = false;
        for (int i = 0, j = poli.Length - 1; i < poli.Length; j = i++)
        {
            if (((poli[i].y > p.y) != (poli[j].y > p.y)) &&
                (p.x < (poli[j].x - poli[i].x) * (p.y - poli[i].y) / (poli[j].y - poli[i].y) + poli[i].x))
                dentro = !dentro;
        }
        return dentro;
    }

    private static Texture2D VinetaRadial(int size)
    {
        Texture2D tex = NuevaTextura(size, size);
        Color[] px = new Color[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x + 0.5f) / size * 2f - 1f;
                float dy = (y + 0.5f) / size * 2f - 1f;
                float r = Mathf.Sqrt(dx * dx + dy * dy) / 1.2f;
                float a = Mathf.SmoothStep(0.35f, 1f, r);
                px[y * size + x] = new Color(1f, 1f, 1f, a);
            }
        }
        tex.SetPixels(px);
        tex.Apply();
        return tex;
    }

    // Líneas de escaneo para el marco holográfico de Leydi
    private static Texture2D Lineas(int size)
    {
        Texture2D tex = NuevaTextura(size, size);
        Color[] px = new Color[size * size];
        for (int y = 0; y < size; y++)
        {
            float a = (y % 4 < 1) ? 0.22f : 0f;
            for (int x = 0; x < size; x++) px[y * size + x] = new Color(1f, 1f, 1f, a);
        }
        tex.SetPixels(px);
        tex.Apply();
        return tex;
    }

    // ---------------------------------------------------------------- texturas del diorama
    public static void GenerarTexturas()
    {
        GuardarPng(TexLadrillo(256), CarpetaTexturas + "/Ladrillo.png", false, Vector4.zero);
        GuardarPng(TexBaldosa(256), CarpetaTexturas + "/Baldosa.png", false, Vector4.zero);
        GuardarPng(TexRoca(128), CarpetaTexturas + "/Roca.png", false, Vector4.zero);
        GuardarPng(TexPunto(64), CarpetaTexturas + "/Particula.png", false, Vector4.zero);

        // Estilo voxel / pixel-art (filtro Point para que se vean los píxeles)
        GuardarPixel(TexVoxPiso(32, 11, 0), CarpetaTexturas + "/VoxPisoA.png");
        GuardarPixel(TexVoxPiso(32, 29, 1), CarpetaTexturas + "/VoxPisoB.png");
        GuardarPixel(TexVoxPiso(32, 53, 2), CarpetaTexturas + "/VoxPisoBorde.png");
        GuardarPixel(TexVoxPanel(32), CarpetaTexturas + "/VoxPanel.png");
        GuardarPixel(TexVoxCaja(32), CarpetaTexturas + "/VoxCaja.png");
        GuardarPixel(TexVoxLadrillo(32), CarpetaTexturas + "/VoxLadrillo.png");
        GuardarPixel(TexVoxRoca(32), CarpetaTexturas + "/VoxRoca.png");
        AssetDatabase.Refresh();
    }

    private static Texture2D TexLadrillo(int size)
    {
        Texture2D tex = NuevaTextura(size, size);
        Color[] px = new Color[size * size];
        Random.State previo = Random.state;
        Random.InitState(1234);

        int filas = 8;
        int altoFila = size / filas;
        int anchoLadrillo = size / 4;
        Color mortero = new Color(0.16f, 0.14f, 0.14f, 1f);
        Color[,] colores = new Color[filas, 6];
        for (int f = 0; f < filas; f++)
            for (int c = 0; c < 6; c++)
            {
                float v = Random.Range(-0.06f, 0.06f);
                colores[f, c] = new Color(0.46f + v, 0.21f + v * 0.5f, 0.16f + v * 0.4f, 1f);
            }

        for (int y = 0; y < size; y++)
        {
            int fila = y / altoFila;
            int desfase = (fila % 2 == 0) ? 0 : anchoLadrillo / 2;
            for (int x = 0; x < size; x++)
            {
                int xx = (x + desfase) % size;
                int col = xx / anchoLadrillo;
                int dx = xx % anchoLadrillo;
                int dy = y % altoFila;
                Color c;
                if (dy < 3 || dx < 3) c = mortero;
                else
                {
                    c = colores[fila, col];
                    float sombra = (dy > altoFila - 6) ? 0.9f : 1f;
                    float ruido = Random.Range(-0.03f, 0.03f);
                    c = new Color((c.r + ruido) * sombra, (c.g + ruido) * sombra, (c.b + ruido) * sombra, 1f);
                }
                px[y * size + x] = c;
            }
        }
        Random.state = previo;
        tex.SetPixels(px);
        tex.Apply();
        return tex;
    }

    private static Texture2D TexBaldosa(int size)
    {
        Texture2D tex = NuevaTextura(size, size);
        Color[] px = new Color[size * size];
        Random.State previo = Random.state;
        Random.InitState(777);
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float base_ = 0.62f + (Mathf.PerlinNoise(x * 0.06f, y * 0.06f) - 0.5f) * 0.28f + Random.Range(-0.025f, 0.025f);
                Color c = new Color(base_ * 0.9f, base_ * 0.96f, base_, 1f);
                int borde = Mathf.Min(Mathf.Min(x, y), Mathf.Min(size - 1 - x, size - 1 - y));
                if (borde < 4) c = Color.Lerp(c, new Color(0.08f, 0.1f, 0.13f), 0.85f);
                else if (borde < 7) c = Color.Lerp(c, Color.white, 0.12f);
                px[y * size + x] = c;
            }
        }
        // Rayones y grietas
        for (int i = 0; i < 9; i++)
        {
            Vector2 p = new Vector2(Random.Range(20, size - 20), Random.Range(20, size - 20));
            Vector2 dir = Random.insideUnitCircle.normalized;
            int largo = Random.Range(14, 46);
            for (int k = 0; k < largo; k++)
            {
                p += dir + new Vector2(Random.Range(-0.6f, 0.6f), Random.Range(-0.6f, 0.6f));
                int ix = Mathf.Clamp((int)p.x, 0, size - 1);
                int iy = Mathf.Clamp((int)p.y, 0, size - 1);
                px[iy * size + ix] = new Color(0.07f, 0.08f, 0.1f, 1f);
            }
        }
        Random.state = previo;
        tex.SetPixels(px);
        tex.Apply();
        return tex;
    }

    private static Texture2D TexRoca(int size)
    {
        Texture2D tex = NuevaTextura(size, size);
        Color[] px = new Color[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float n = Mathf.PerlinNoise(x * 0.09f, y * 0.09f) * 0.6f + Mathf.PerlinNoise(x * 0.3f, y * 0.3f) * 0.4f;
                float v = 0.25f + n * 0.4f;
                px[y * size + x] = new Color(v * 0.95f, v * 0.9f, v * 0.88f, 1f);
            }
        tex.SetPixels(px);
        tex.Apply();
        return tex;
    }

    private static Texture2D TexPunto(int size)
    {
        Texture2D tex = NuevaTextura(size, size);
        Color[] px = new Color[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = (x + 0.5f) / size * 2f - 1f;
                float dy = (y + 0.5f) / size * 2f - 1f;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Pow(Mathf.Clamp01(1f - r), 2f);
                px[y * size + x] = new Color(1f, 1f, 1f, a);
            }
        tex.SetPixels(px);
        tex.Apply();
        return tex;
    }


    // ---------------------------------------------------------------- pixel-art voxel
    private static string GuardarPixel(Texture2D tex, string rutaAsset)
    {
        AsegurarCarpeta(Path.GetDirectoryName(rutaAsset).Replace("\\", "/"));
        File.WriteAllBytes(RutaCompleta(rutaAsset), tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(rutaAsset, ImportAssetOptions.ForceUpdate);

        TextureImporter imp = AssetImporter.GetAtPath(rutaAsset) as TextureImporter;
        if (imp != null)
        {
            imp.textureType = TextureImporterType.Default;
            imp.filterMode = FilterMode.Point;
            imp.wrapMode = TextureWrapMode.Repeat;
            imp.mipmapEnabled = false;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.SaveAndReimport();
        }
        return rutaAsset;
    }

    private static float Ruido(int x, int y, int semilla)
    {
        unchecked
        {
            int h = x * 374761393 + y * 668265263 + semilla * 1274126177;
            h = (h ^ (h >> 13)) * 1274126177;
            h ^= h >> 16;
            return (h & 0xFFFF) / 65535f;
        }
    }

    private static Color Mul(Color c, float k)
    {
        return new Color(Mathf.Clamp01(c.r * k), Mathf.Clamp01(c.g * k), Mathf.Clamp01(c.b * k), 1f);
    }

    // Placa de metal oscuro con remaches y circuitos teal (como el suelo de la referencia)
    private static Texture2D TexVoxPiso(int n, int semilla, int variante)
    {
        Texture2D tex = NuevaTextura(n, n);
        Color[] px = new Color[n * n];
        Color baseC = new Color(0.14f, 0.16f, 0.19f);
        Color teal = new Color(0.08f, 0.55f, 0.6f);
        Color tealBrillo = new Color(0.35f, 0.95f, 1f);
        Color naranja = new Color(0.85f, 0.42f, 0.15f);

        for (int y = 0; y < n; y++)
        {
            for (int x = 0; x < n; x++)
            {
                Color c = Mul(baseC, 0.88f + Ruido(x, y, semilla) * 0.24f);
                if (x >= 3 && x <= n - 4 && y >= 3 && y <= n - 4) c = Mul(c, 1.14f);
                if (x == 3 || x == n - 4 || y == 3 || y == n - 4) c = new Color(0.07f, 0.08f, 0.1f);
                if (x == 0 || y == n - 1) c = new Color(0.27f, 0.31f, 0.35f);
                if (x == n - 1 || y == 0) c = new Color(0.05f, 0.06f, 0.08f);
                if (Ruido(x, y, semilla + 7) > 0.985f) c = naranja;
                else if (Ruido(x, y, semilla + 3) > 0.97f) c = Mul(c, 1.6f);
                px[y * n + x] = c;
            }
        }

        // Remaches
        int[] rv = { 6, n - 7 };
        for (int a = 0; a < 2; a++)
            for (int b = 0; b < 2; b++)
            {
                px[rv[b] * n + rv[a]] = new Color(0.55f, 0.6f, 0.65f);
                px[(rv[b] - 1) * n + rv[a]] = new Color(0.04f, 0.05f, 0.06f);
            }

        // Circuito (cambia según la variante)
        int y0 = 12 + variante * 3;
        for (int x = 8; x <= 22; x++) px[y0 * n + x] = teal;
        for (int y = y0; y <= y0 + 7 + variante; y++) px[y * n + 22] = teal;
        px[(y0 + 7 + variante) * n + 22] = tealBrillo;
        px[y0 * n + 8] = tealBrillo;
        if (variante == 1) for (int x = 10; x <= 16; x++) px[(y0 - 4) * n + x] = teal;

        tex.SetPixels(px);
        tex.Apply();
        return tex;
    }

    // Bloque de metal gris con panel hundido y tornillos (como los bloques de la referencia)
    private static Texture2D TexVoxPanel(int n)
    {
        Texture2D tex = NuevaTextura(n, n);
        Color[] px = new Color[n * n];
        for (int y = 0; y < n; y++)
        {
            for (int x = 0; x < n; x++)
            {
                Color c = Mul(new Color(0.52f, 0.54f, 0.58f), 0.93f + Ruido(x, y, 5) * 0.14f);
                bool interior = x >= 5 && x <= n - 6 && y >= 5 && y <= n - 6;
                if (interior) c = Mul(new Color(0.4f, 0.42f, 0.46f), 0.94f + Ruido(x, y, 9) * 0.12f);
                // Biseles
                if (x == 0 || y == n - 1) c = new Color(0.72f, 0.74f, 0.78f);
                if (x == n - 1 || y == 0) c = new Color(0.27f, 0.28f, 0.32f);
                if (interior && (x == 5 || y == n - 6)) c = new Color(0.22f, 0.24f, 0.28f);
                if (interior && (x == n - 6 || y == 5)) c = new Color(0.62f, 0.64f, 0.68f);
                // Arañazos verticales
                if (interior && Ruido(x, 0, 21) > 0.9f && y > 9 && y < 22) c = Mul(c, 0.8f);
                px[y * n + x] = c;
            }
        }
        int[] t = { 2, n - 3 };
        for (int a = 0; a < 2; a++)
            for (int b = 0; b < 2; b++)
            {
                px[t[b] * n + t[a]] = new Color(0.16f, 0.17f, 0.2f);
                px[(t[b] + 1) * n + t[a]] = new Color(0.8f, 0.82f, 0.85f);
            }
        tex.SetPixels(px);
        tex.Apply();
        return tex;
    }

    // Caja de madera naranja con marco y tirantes en X (como la caja de la referencia)
    private static Texture2D TexVoxCaja(int n)
    {
        Texture2D tex = NuevaTextura(n, n);
        Color[] px = new Color[n * n];
        Color madera = new Color(0.8f, 0.47f, 0.22f);
        Color marco = new Color(0.4f, 0.21f, 0.1f);
        Color tirante = new Color(0.58f, 0.31f, 0.15f);
        for (int y = 0; y < n; y++)
        {
            for (int x = 0; x < n; x++)
            {
                Color c = Mul(madera, 0.9f + Ruido(x, y, 3) * 0.2f);
                if (y % 8 == 0) c = Mul(c, 0.7f);                       // juntas de tablas
                bool borde = x < 3 || y < 3 || x >= n - 3 || y >= n - 3;
                bool diag = Mathf.Abs(x - y) <= 1 || Mathf.Abs(x - (n - 1 - y)) <= 1;
                if (!borde && diag) c = Mul(tirante, 0.95f + Ruido(x, y, 8) * 0.1f);
                if (!borde && (Mathf.Abs(x - y) == 2 || Mathf.Abs(x - (n - 1 - y)) == 2)) c = Mul(c, 0.7f);
                if (borde) c = Mul(marco, 0.92f + Ruido(x, y, 4) * 0.16f);
                if (x == 0 || y == n - 1) c = Mul(marco, 1.5f);          // luz
                if (x == n - 1 || y == 0) c = Mul(marco, 0.55f);         // sombra
                px[y * n + x] = c;
            }
        }
        int[] cl = { 1, n - 2 };
        for (int a = 0; a < 2; a++)
            for (int b = 0; b < 2; b++) px[cl[b] * n + cl[a]] = new Color(0.85f, 0.85f, 0.78f);
        tex.SetPixels(px);
        tex.Apply();
        return tex;
    }

    // Ladrillo cálido con tizne y musgo teal
    private static Texture2D TexVoxLadrillo(int n)
    {
        Texture2D tex = NuevaTextura(n, n);
        Color[] px = new Color[n * n];
        Color[] paleta =
        {
            new Color(0.55f, 0.25f, 0.15f), new Color(0.63f, 0.31f, 0.17f),
            new Color(0.43f, 0.2f, 0.13f), new Color(0.34f, 0.29f, 0.27f)
        };
        Color mortero = new Color(0.1f, 0.075f, 0.075f);
        int anchoL = n / 2, altoL = n / 4;
        for (int y = 0; y < n; y++)
        {
            int fila = y / altoL;
            int desfase = (fila % 2 == 1) ? anchoL / 2 : 0;
            for (int x = 0; x < n; x++)
            {
                int xx = (x + desfase) % n;
                int col = xx / anchoL;
                int dx = xx % anchoL, dy = y % altoL;
                Color c;
                if (dx == 0 || dy == 0) c = mortero;
                else
                {
                    int idx = (int)(Ruido(col, fila, 17) * paleta.Length) % paleta.Length;
                    c = Mul(paleta[idx], 0.92f + Ruido(x, y, 6) * 0.16f);
                    if (dy == altoL - 1) c = Mul(c, 1.25f);
                    if (dx == anchoL - 1) c = Mul(c, 0.8f);
                    if (Ruido(x, y, 31) > 0.985f) c = new Color(0.15f, 0.5f, 0.5f);
                }
                px[y * n + x] = c;
            }
        }
        tex.SetPixels(px);
        tex.Apply();
        return tex;
    }

    // Roca de bloques marrones y teal con vetas naranjas
    private static Texture2D TexVoxRoca(int n)
    {
        Texture2D tex = NuevaTextura(n, n);
        Color[] px = new Color[n * n];
        Color[] paleta =
        {
            new Color(0.2f, 0.12f, 0.1f), new Color(0.3f, 0.18f, 0.12f), new Color(0.12f, 0.3f, 0.32f),
            new Color(0.07f, 0.18f, 0.21f), new Color(0.24f, 0.2f, 0.2f), new Color(0.68f, 0.34f, 0.14f)
        };
        for (int y = 0; y < n; y++)
        {
            for (int x = 0; x < n; x++)
            {
                float r = Ruido(x / 4, y / 4, 13);
                int idx = r < 0.22f ? 0 : r < 0.45f ? 1 : r < 0.65f ? 2 : r < 0.85f ? 3 : r < 0.96f ? 4 : 5;
                Color c = Mul(paleta[idx], 0.9f + Ruido(x, y, 2) * 0.2f);
                if (x % 4 == 0 || y % 4 == 0) c = Mul(c, 0.78f);
                if (Ruido(x, y, 41) > 0.99f) c = new Color(0.35f, 0.9f, 0.9f);
                px[y * n + x] = c;
            }
        }
        tex.SetPixels(px);
        tex.Apply();
        return tex;
    }

    // ---------------------------------------------------------------- materiales
    public static Material CrearMaterial(string nombre, Color color, float suavidad = 0.25f, float metal = 0f,
                                    Texture textura = null, Vector2? tiling = null, Color? emision = null)
    {
        AsegurarCarpeta(CarpetaMateriales);
        string ruta = CarpetaMateriales + "/" + nombre + ".mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        if (m == null)
        {
            Shader sh = Shader.Find("Universal Render Pipeline/Lit");
            m = new Material(sh);
            AssetDatabase.CreateAsset(m, ruta);
        }

        m.SetColor("_BaseColor", color);
        m.SetFloat("_Smoothness", suavidad);
        m.SetFloat("_Metallic", metal);
        if (textura != null)
        {
            m.SetTexture("_BaseMap", textura);
            if (tiling.HasValue) m.SetTextureScale("_BaseMap", tiling.Value);
        }
        if (emision.HasValue)
        {
            m.EnableKeyword("_EMISSION");
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
            m.SetColor("_EmissionColor", emision.Value);
        }
        EditorUtility.SetDirty(m);
        return m;
    }

    // Material aditivo para partículas (brillos, burbujas, polvo)
    public static Material CrearMaterialParticula(string nombre, Color color)
    {
        AsegurarCarpeta(CarpetaMateriales);
        string ruta = CarpetaMateriales + "/" + nombre + ".mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        if (m == null)
        {
            Shader sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            m = new Material(sh);
            AssetDatabase.CreateAsset(m, ruta);
        }
        m.SetFloat("_Surface", 1f);
        m.SetFloat("_Blend", 2f);
        m.SetFloat("_SrcBlend", 5f);
        m.SetFloat("_DstBlend", 1f);
        m.SetFloat("_ZWrite", 0f);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.SetOverrideTag("RenderType", "Transparent");
        m.renderQueue = 3000;
        m.SetColor("_BaseColor", color);
        Texture2D punto = CargarTextura("Particula");
        if (punto != null) m.SetTexture("_BaseMap", punto);
        EditorUtility.SetDirty(m);
        return m;
    }
}
