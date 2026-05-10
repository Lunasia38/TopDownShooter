using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "ItemDatabaseSO", menuName = "Game/ItemDatabaseSO")]
public class ItemDatabaseSO : ScriptableObject
{
    public List<ItemDefinition> items = new List<ItemDefinition>();

    private Dictionary<string, ItemDefinition> itemLookup;

    public void BuildLookup()
    {
        itemLookup = new Dictionary<string, ItemDefinition>();

        for (int i = 0; i < items.Count; i++)
        {
            ItemDefinition item = items[i];
            if (item == null || string.IsNullOrEmpty(item.itemID))
                continue;

            itemLookup[item.itemID] = item;
        }
    }

    public ItemDefinition GetItem(string id)
    {
        EnsureLookup();
        itemLookup.TryGetValue(id, out ItemDefinition definition);
        return definition;
    }

    public bool ContainsItem(string id)
    {
        EnsureLookup();
        return itemLookup.ContainsKey(id);
    }

    private void EnsureLookup()
    {
        if (itemLookup == null || itemLookup.Count == 0)
            BuildLookup();
    }
}
