using System.Collections.Generic;
using UnityEngine;

public class Chunk : MonoBehaviour
{
    List<GameObject> spawned = new List<GameObject>();

    // coord,size,seed,prefab,buildingsPerSide,minH,maxH,minW,maxW,vorCellSize
    public void Initialize(Vector2Int coord, int size, int seed, GameObject prefab,
        int buildingsPerSide,
        float minH, float maxH,
        float minW, float maxW,
        float vorCellSize)
    {
        if (prefab == null) return;

        float spacing = size / (float)buildingsPerSide;
        float baseX = coord.x * size + size * 0.5f; // world center x
        float baseZ = coord.y * size + size * 0.5f; // world center z

        // spawn buildings on a simple grid (local coords centered on chunk)
        for (int ix = 0; ix < buildingsPerSide; ix++)
        for (int iz = 0; iz < buildingsPerSide; iz++)
        {
            float lx = ix * spacing + spacing * 0.5f - size * 0.5f; // local x
            float lz = iz * spacing + spacing * 0.5f - size * 0.5f; // local z
            float wx = baseX + lx; // world x
            float wz = baseZ + lz; // world z

            // skip building if it's on a Voronoi edge (we'll paint those as roads)
            if (IsOnVoronoiEdge(wx, wz, vorCellSize, seed, spacing*1.5f)) continue;

            float v = VoronoiCellValue(wx, wz, vorCellSize, seed); // 0..1 per nearest-seed cell
            v = Mathf.Round(v * 30f) / 30f; // optional stepping
            float height = Mathf.Lerp(minH, maxH, v);
            float width = spacing;

            var go = Instantiate(prefab, transform);
            go.transform.localPosition = new Vector3(lx, height * 0.5f, lz);
            go.transform.localScale = new Vector3(width, height, width);
            go.name = $"B_{ix}_{iz}";
            spawned.Add(go);
        }


    }

    bool IsOnVoronoiEdge(float x, float z, float cellSize, int seed, float edgeWidth)
    {
        int cx = Mathf.FloorToInt(x / cellSize);
        int cz = Mathf.FloorToInt(z / cellSize);

        float nearest = float.MaxValue;
        float second = float.MaxValue;

        for (int ox = -1; ox <= 1; ox++)
        for (int oz = -1; oz <= 1; oz++)
        {
            int nx = cx + ox, nz = cz + oz;
            uint h = Hash((uint)nx, (uint)nz, (uint)seed);
            float sx = nx * cellSize + ((h & 0xFFFFu) / 65535f) * cellSize;
            float sz = nz * cellSize + (((h >> 16) & 0xFFFFu) / 65535f) * cellSize;
            float d = Vector2.Distance(new Vector2(x, z), new Vector2(sx, sz));

            if (d < nearest) { second = nearest; nearest = d; }
            else if (d < second) second = d;
        }

        return (second - nearest) < edgeWidth;
    }

    float VoronoiCellValue(float x, float z, float cellSize, int seed)
    {
        int cx = Mathf.FloorToInt(x / cellSize);
        int cz = Mathf.FloorToInt(z / cellSize);

        float bestD = float.MaxValue;
        uint bestH = 0;

        for (int ox = -1; ox <= 1; ox++)
        for (int oz = -1; oz <= 1; oz++)
        {
            int ix = cx + ox;
            int iz = cz + oz;
            uint h = Hash((uint)ix, (uint)iz, (uint)seed);

            float sx = ix * cellSize + ((h & 0xFFFFu) / 65535f) * cellSize;
            float sz = iz * cellSize + (((h >> 16) & 0xFFFFu) / 65535f) * cellSize;

            float dx = x - sx;
            float dz = z - sz;
            float d = dx * dx + dz * dz;

            if (d < bestD) { bestD = d; bestH = h; }
        }

        return bestH / (float)uint.MaxValue; // 0..1 based on the nearest seed
    }


    static uint Hash(uint x, uint y, uint seed)
    {
        uint h = x * 374761393u + y * 668265263u + seed * 982451653u;
        h = (h ^ (h >> 13)) * 1274126177u;
        return h ^ (h >> 16);
    }

    public void DestroyChunkImmediate()
    {
        foreach (var g in spawned) if (g) DestroyImmediate(g);
        spawned.Clear();
        DestroyImmediate(gameObject);
    }
}
