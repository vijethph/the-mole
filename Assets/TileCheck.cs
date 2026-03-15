using UnityEngine;
using UnityEngine.Tilemaps;

public class TileCheck : MonoBehaviour
{
    void Start()
    {
        Tilemap t = GetComponent<Tilemap>();
        Debug.Log("Tile count: " + t.GetUsedTilesCount());
    }
}
