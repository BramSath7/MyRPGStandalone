using UnityEngine;
using UnityEngine.Tilemaps;

[CreateAssetMenu(menuName = "Tiles/Phenomenon Tile")]
public class PhenomenonTile : Tile
{
    public PhenomenonType phenomenonType = PhenomenonType.MineralVein;
    public string resourceID = "IronOre";
    public float yieldMultiplier = 1.0f;
    public int defaultAmount = -1;
}
