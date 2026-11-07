using UnityEngine;

// Llama hecha de cubitos: cada voxel sube, se encoge y parpadea (para los braseros).
public class LlamaVoxel : MonoBehaviour
{
    private Transform[] voxels;
    private Vector3[] basePos;
    private Vector3[] baseEsc;
    private float[] semilla;

    void Start()
    {
        int n = transform.childCount;
        voxels = new Transform[n];
        basePos = new Vector3[n];
        baseEsc = new Vector3[n];
        semilla = new float[n];
        for (int i = 0; i < n; i++)
        {
            voxels[i] = transform.GetChild(i);
            basePos[i] = voxels[i].localPosition;
            baseEsc[i] = voxels[i].localScale;
            semilla[i] = Random.value * 10f;
        }
    }

    void Update()
    {
        if (voxels == null) return;
        float t = Time.time;
        for (int i = 0; i < voxels.Length; i++)
        {
            float ciclo = Mathf.Repeat(t * 1.4f + semilla[i], 1f);
            float k = Mathf.PerlinNoise(semilla[i], t * 3f);
            voxels[i].localPosition = basePos[i] + new Vector3((k - 0.5f) * 0.05f, ciclo * 0.16f, (k - 0.5f) * 0.04f);
            voxels[i].localScale = baseEsc[i] * Mathf.Lerp(1.1f, 0.35f, ciclo);
        }
    }
}
