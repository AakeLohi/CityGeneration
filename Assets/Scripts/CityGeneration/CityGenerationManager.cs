using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public class CityGenerationManager : MonoBehaviour
{
    public int seed = 12345;
    public int chunkSize = 128;
    public int loadRadiusInChunks = 2;

    public GameObject buildingPrefab;
    public int buildingsPerSide = 8;

    public float minBuildingHeight = 4f;
    public float maxBuildingHeight = 40f;
    public float minBuildingWidth = 4f;
    public float maxBuildingWidth = 5f;

    // Voronoi controls for large-area heights
    public float voronoiCellSize = 256f;

    public Transform player;

    Dictionary<Vector2Int, Chunk> chunks = new Dictionary<Vector2Int, Chunk>();

    void Start()
    {
        if (player == null)
        {
            var p = GameObject.FindWithTag("Player");
            if (p != null) player = p.transform;
        }
        UpdateChunks();
    }

    void Update() => UpdateChunks();

    void UpdateChunks()
    {
        if (player == null || buildingPrefab == null) return;

        Vector3 pos = player.position;
        Vector2Int pc = new Vector2Int(Mathf.FloorToInt(pos.x / chunkSize), Mathf.FloorToInt(pos.z / chunkSize));
        var needed = new HashSet<Vector2Int>();

        for (int x = pc.x - loadRadiusInChunks; x <= pc.x + loadRadiusInChunks; x++)
        for (int z = pc.y - loadRadiusInChunks; z <= pc.y + loadRadiusInChunks; z++)
        {
            var c = new Vector2Int(x, z);
            needed.Add(c);
            if (!chunks.ContainsKey(c)) CreateChunk(c);
        }

        var toRemove = new List<Vector2Int>();
        foreach (var kv in chunks) if (!needed.Contains(kv.Key)) toRemove.Add(kv.Key);
        foreach (var k in toRemove) { chunks[k].DestroyChunkImmediate(); chunks.Remove(k); }
    }

    void CreateChunk(Vector2Int chunkCoord)
    {
        var go = new GameObject($"Chunk_{chunkCoord.x}_{chunkCoord.y}");
        go.transform.parent = transform;
        // place chunk at its center so local positions are centered
        go.transform.position = new Vector3(chunkCoord.x * chunkSize + chunkSize * 0.5f, 0f, chunkCoord.y * chunkSize + chunkSize * 0.5f);

        var chunk = go.AddComponent<Chunk>();
        chunk.Initialize(
            chunkCoord, chunkSize, seed, buildingPrefab,
            buildingsPerSide,
            minBuildingHeight, maxBuildingHeight,
            minBuildingWidth, maxBuildingWidth,
            voronoiCellSize
        );

        chunks.Add(chunkCoord, chunk);
    }
}
