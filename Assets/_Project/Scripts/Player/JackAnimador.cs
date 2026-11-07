using System.Collections;
using UnityEngine;

// Anima a Jack (hecho con voxels): respira, camina, empuja cajas, parpadea al recibir daño,
// salta de alegría al ganar y se desploma al perder. Busca sus partes por nombre,
// así que funciona con el modelo que arma el constructor de escena.
public class JackAnimador : MonoBehaviour
{
    private PlayerMovement3D mov;
    private Transform visual, cuerpo, cabeza, brazoI, brazoD, piernaI, piernaD, coleta;
    private Renderer[] renderers;
    private Vector3 cuerpoBase, cabezaBase;
    private float fase;
    private float intensidad;
    private float squash;
    private float alcance;
    private bool victoria, derrota;
    private float tiempoFin;
    private float parpadeoHasta;

    private static Transform Hallar(Transform raiz, string nombre)
    {
        Transform[] todos = raiz.GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < todos.Length; i++)
            if (todos[i].name == nombre) return todos[i];
        return null;
    }

    void Start()
    {
        mov = GetComponent<PlayerMovement3D>();
        visual = Hallar(transform, "dec_JackVoxel");
        if (visual == null) { enabled = false; return; }

        cuerpo = Hallar(visual, "Cuerpo");
        cabeza = Hallar(visual, "Cabeza");
        brazoI = Hallar(visual, "Brazo_I");
        brazoD = Hallar(visual, "Brazo_D");
        piernaI = Hallar(visual, "Pierna_I");
        piernaD = Hallar(visual, "Pierna_D");
        coleta = Hallar(visual, "Coleta");
        renderers = visual.GetComponentsInChildren<Renderer>(true);

        if (cuerpo != null) cuerpoBase = cuerpo.localPosition;
        if (cabeza != null) cabezaBase = cabeza.localPosition;

        if (mov != null) mov.OnPasoIniciado += AlIniciarPaso;
        if (GameManager.Instance != null) GameManager.Instance.OnFinDeNivel += AlTerminar;
    }

    void OnDestroy()
    {
        if (mov != null) mov.OnPasoIniciado -= AlIniciarPaso;
        if (GameManager.Instance != null) GameManager.Instance.OnFinDeNivel -= AlTerminar;
    }

    private void AlIniciarPaso(Vector3 dir, bool empuja)
    {
        squash = empuja ? -1f : 1f; // estirar al empujar, comprimir al caminar
    }

    private void AlTerminar(bool gano, string motivo)
    {
        victoria = gano;
        derrota = !gano;
        tiempoFin = Time.time;
    }

    public void Parpadear(float segundos)
    {
        parpadeoHasta = Time.time + segundos;
    }

    void Update()
    {
        if (visual == null) return;

        // El cuerpo gira con suavidad hacia donde mira (el objeto padre gira de golpe)
        if (!victoria)
            visual.rotation = Quaternion.Slerp(visual.rotation, transform.rotation, 1f - Mathf.Exp(-Time.deltaTime * 20f));

        bool caminando = mov != null && mov.EstaMoviendose && !victoria && !derrota;
        bool empujando = caminando && mov.EstaEmpujando;

        intensidad = Mathf.MoveTowards(intensidad, caminando ? 1f : 0f, Time.deltaTime * 8f);
        fase += Time.deltaTime * (empujando ? 11f : 16f) * Mathf.Max(0.2f, intensidad);
        squash = Mathf.MoveTowards(squash, 0f, Time.deltaTime * 6f);

        float balanceo = Mathf.Sin(fase) * intensidad;
        float respiracion = Mathf.Sin(Time.time * 2.2f) * (1f - intensidad);

        // Piernas
        if (piernaI != null) piernaI.localRotation = Quaternion.Euler(balanceo * 42f, 0f, 0f);
        if (piernaD != null) piernaD.localRotation = Quaternion.Euler(-balanceo * 42f, 0f, 0f);

        // Brazos
        float brazoAdelante = empujando ? -90f : 0f;
        if (brazoI != null) brazoI.localRotation = Quaternion.Euler(Mathf.Lerp(-balanceo * 38f, brazoAdelante, empujando ? 1f : 0f) + respiracion * 3f, 0f, 4f);
        if (brazoD != null) brazoD.localRotation = Quaternion.Euler(Mathf.Lerp(balanceo * 38f, brazoAdelante, empujando ? 1f : 0f) + respiracion * 3f, 0f, -4f);

        // Al empujar, los brazos se estiran hasta tocar el bloque
        alcance = Mathf.MoveTowards(alcance, empujando ? 1f : 0f, Time.deltaTime * 10f);
        float largo = Mathf.Lerp(1f, 1.7f, alcance);
        if (brazoI != null) brazoI.localScale = new Vector3(1f, largo, 1f);
        if (brazoD != null) brazoD.localScale = new Vector3(1f, largo, 1f);

        // Cuerpo: rebote al caminar, inclinación al empujar, respiración en reposo
        if (cuerpo != null)
        {
            float rebote = Mathf.Abs(Mathf.Sin(fase)) * 0.045f * intensidad;
            cuerpo.localPosition = cuerpoBase + new Vector3(0f, rebote + respiracion * 0.006f, 0f);
            float inclina = empujando ? 14f : intensidad * 5f;
            Vector3 esc = new Vector3(1f - squash * 0.05f, 1f + squash * 0.07f + respiracion * 0.012f, 1f - squash * 0.05f);
            cuerpo.localRotation = Quaternion.Euler(inclina, 0f, 0f);
            cuerpo.localScale = esc;
        }

        if (cabeza != null)
            cabeza.localRotation = Quaternion.Euler(-Mathf.Abs(Mathf.Sin(fase)) * 3f * intensidad + respiracion * 1.5f, Mathf.Sin(Time.time * 0.7f) * 4f * (1f - intensidad), 0f);

        if (coleta != null)
            coleta.localRotation = Quaternion.Euler(Mathf.Sin(fase * 0.5f) * 14f * intensidad - 8f * intensidad, Mathf.Sin(Time.time * 1.6f) * 6f, Mathf.Sin(fase) * 9f * intensidad);

        // Final del nivel
        if (victoria)
        {
            float t = Time.time - tiempoFin;
            float salto = Mathf.Abs(Mathf.Sin(t * 7f)) * 0.22f;
            visual.localPosition = new Vector3(0f, -0.5f + salto, 0f);
            if (brazoI != null) brazoI.localRotation = Quaternion.Euler(-150f, 0f, 14f);
            if (brazoD != null) brazoD.localRotation = Quaternion.Euler(-150f, 0f, -14f);
            visual.Rotate(0f, 160f * Time.deltaTime, 0f, Space.World);
        }
        else if (derrota && cuerpo != null)
        {
            float t = Mathf.Clamp01((Time.time - tiempoFin) * 2f);
            cuerpo.localRotation = Quaternion.Euler(Mathf.Lerp(0f, 70f, t), 0f, 0f);
            if (cabeza != null) cabeza.localRotation = Quaternion.Euler(Mathf.Lerp(0f, 25f, t), 0f, 0f);
        }

        // Parpadeo de invulnerabilidad
        if (renderers != null)
        {
            bool visible = true;
            if (Time.time < parpadeoHasta) visible = ((int)(Time.time * 14f) % 2) == 0;
            for (int i = 0; i < renderers.Length; i++)
                if (renderers[i] != null) renderers[i].enabled = visible;
        }
    }
}
