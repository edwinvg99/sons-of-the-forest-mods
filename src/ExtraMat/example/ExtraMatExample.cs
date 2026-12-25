// Example for modders: free to copy. Two items that get their own spot on the extra mat.
using RedLoader; using Sons.Items.Core; using SonsSdk; using UnityEngine;
namespace ExtraMatExample;
public class ExtraMatExampleMod : SonsMod
{
    private const int Pouch = 21801, Rod = 21802;    // pick ids that no other mod uses

    // Items are added every time a world opens, before the save loads, so saved amounts are not lost.
    protected override void OnSonsSceneInitialized(ESonsScene scene)
    {
        if (scene != ESonsScene.Game) return;
        Add(Pouch, "Seed pouch", 10, new Vector3(.09f, .04f, .09f), new Color(.45f, .55f, .25f));
        Add(Rod, "Measuring rod", 1, new Vector3(.5f, .02f, .03f), new Color(.75f, .6f, .3f));

        // This is all Extra Mat needs: item id, your mod id, width and depth in meters.
        ExtraMat.Mat.Reserve(Pouch, "ExtraMatExample", .10f, .10f);
        ExtraMat.Mat.Reserve(Rod, "ExtraMatExample", .50f, .10f);
    }

    private static void Add(int id, string name, int max, Vector3 size, Color color)
    {
        var item = ItemTools.IsItemRegistered(id) ? ItemDatabaseManager.ItemById(id) : ItemTools.CreateAndRegisterItem(id, name, max);
        var prefab = GameObject.CreatePrimitive(PrimitiveType.Cube); prefab.name = name;
        var mesh = prefab.transform; mesh.localScale = size;
        var material = new Material(Shader.Find("Sons/HDRPLit")); material.SetColor("_BaseColor", color); prefab.GetComponent<Renderer>().sharedMaterial = material;
        new ItemTools.ItemBuilder(prefab, item).AddInventoryItem();
        Object.Destroy(prefab);
    }
}
